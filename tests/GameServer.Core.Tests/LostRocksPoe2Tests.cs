using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The Boulder Ant's boulder: it decides the attack and goes with the roll or the death (Game_POE2_ROCKS_BY_THE_ROLL); before, and for one without the roll in its
/// kit, with the first clip that is made for an ant without it (Game_POE2_LOST_ROCKS).</summary>
public class LostRocksPoe2Tests
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static readonly IReadOnlyList<GrantedSkillPoe2> WarriorSkills = Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior));
    static readonly string[] Components = [.. MonsterObjectPoe2.BaseComponents, "StateMachine"];
    const string Ant = "Metadata/Monsters/RockSlider";

    // The ant at (200 + away, 200), the player at (200, 200); it acts from time 0.
    static (InstanceSessionPoe2 Session, byte[] Lost) InWorld(int away, bool shown, params string[] states)
    {
        var variety = new Poe2Monsters.Variety(Ant, 260, Components, states, AttackSpeed: 1000, MaximumAttackDistance: 4, MovementSpeed: 7, MaxAgroRange: 40);
        var ant = new MonsterObjectPoe2(200 + away, 200, 20, Components, SharedStates: states);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 5000, Skills: WarriorSkills),
            monsters: [new Poe2Monster(Ant, 260, 3, ant, variety, null, new Poe2Monsters.Attack(5, 5, 1000, 4, 21391, 26777))], random: new Random(1))
            { LostRocksShown = shown };
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return (session, InstanceProgressionPoe2.ComponentUpdate(session.MonsterId(0), (byte)ant.ComponentIndex("StateMachine"),
            ant.WithState("no_rocks", 1).StateMachineData()));
    }

    static List<byte[]> Stun(InstanceSessionPoe2 s, StunPoe2.Outcome outcome, double now) =>
        [.. (IEnumerable<byte[]>)WornStats.Call(s, "HoldStunned", 0, outcome, now)!];

    [Fact]
    public void A_heavy_stun_takes_the_boulder_once_and_a_light_one_leaves_it()
    {
        var (s, lost) = InWorld(100, true, "no_rocks", "no_collision");

        Assert.DoesNotContain(Stun(s, StunPoe2.Outcome.Light, 1), m => m.SequenceEqual(lost));
        Assert.Single(Stun(s, StunPoe2.Outcome.Heavy, 2), m => m.SequenceEqual(lost));
        Assert.DoesNotContain(Stun(s, StunPoe2.Outcome.Heavy, 9), m => m.SequenceEqual(lost));
    }

    [Fact]
    public void It_is_gone_before_the_first_blow_and_told_once()
    {
        var (s, lost) = InWorld(3, true, "no_rocks", "no_collision");
        var sent = new List<byte[]>();
        for (double t = 0; t < 6; t += 0.05) sent.AddRange(s.Tick(t));

        byte[] start = InstanceSkillsPoe2.ActionStarted(s.MonsterId(0), 0, 0, 0, 0, 21391, InstanceSessionPoe2.MonsterActionFlags)[..6];
        int blow = sent.FindIndex(m => m.Take(6).SequenceEqual(start));
        Assert.True(blow > 0);
        Assert.Equal(blow - 1, sent.FindIndex(m => m.SequenceEqual(lost)));
        Assert.Single(sent, m => m.SequenceEqual(lost));
    }

    // Its kit in monster-skills.json, trimmed, its charge's row (TableCharge 25) and clips of the lengths of its own. It acts from time 0, the player at (200, 200).
    static readonly Poe2MonsterSkills Kits = Poe2MonsterSkills.Parse("""
        {"monsters":[{"id":"Metadata/Monsters/RockSlider","name":"Boulder Ant","tags":["melee"],"skills":[
         {"effect":1586,"id":"MeleeAtAnimationSpeed","active":"melee","castMs":1000,"levels":[[1,34214,42286]],"types":["Attack","Hit","Melee","Strike"],"role":"move"},
         {"effect":8519,"id":"RockSliderShieldCharge","active":"table_charge","castMs":1000,"levels":[[1,40967,48780]],"types":["Attack","Hit","Melee","Strike","Movement","Travel"],
          "animation":"ChargeStart","skillId":25,"role":"move"}]}]}
        """);

    static Poe2AnimationClips Clips(string id)
    {
        const string ao = "Metadata/Monsters/RockSlider/RockSlider.ao";
        var clips = new Dictionary<string, Poe2AnimationClips.Clip> { ["start"] = new(500), ["run"] = new(533), ["end"] = new(1333), ["blow"] = new(1000) };
        var acts = new Dictionary<string, string> { ["ChargeStart"] = "start", ["Charge"] = "run", ["ChargeEnd"] = "end", ["Melee"] = "blow" };
        return new(new Dictionary<string, Poe2AnimationClips.Variety>
            { [id] = new([ao], false, true, acts.ToDictionary(a => a.Key, a => new Poe2AnimationClips.Key([new Poe2AnimationClips.Entry(a.Value)]))) },
            new Dictionary<string, Poe2AnimationClips.Rig> { [ao] = new(null, clips) }, [])
            { TableCharges = new Dictionary<string, Poe2AnimationClips.TableCharge> { ["25"] = new(true, 1298.5, 50, Near: 30, Far: 120, Haste: 152, Through: true, Reach: 6, Length: 870, Takes: 0.67) } };
    }

    static InstanceSessionPoe2 Rolling(int away, bool boulder = true, bool byTheRoll = true, bool clips = true, string id = Ant)
    {
        string[] states = ["no_rocks", "no_collision"];
        Poe2Monsters.LevelStats level = new(10, 100, 10, 10, 10, 10, 10);
        var variety = new Poe2Monsters.Variety(id, 260, Components, states, AttackSpeed: 1000, MaximumAttackDistance: 4, MovementSpeed: 10, MaxAgroRange: 60,
            AttackEffect: 1586, AttackLevels: [[1, 34214, 42286]]);
        var o = new MonsterObjectPoe2(200 + away, 200, 100, Components, SharedStates: states);
        if (!boulder) o = o.WithState("no_rocks", 1);
        var bare = new Poe2Monster(id, 260, 10, o, variety, level, Poe2Monsters.AttackOf(variety, level));
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 50000, Skills: WarriorSkills),
            monsters: [bare with { Kit = Poe2MonsterSkills.Build(Kits.Find(Ant), bare) }], random: new Random(1))
        {
            MonsterSkillsEnabled = true, LostRocksShown = true, RocksByTheRoll = byTheRoll, AnimationClips = clips ? Clips(id) : Poe2AnimationClips.Empty,
            Buffs = new Poe2Buffs([new Poe2Buffs.Buff("rock_slider_resistances_loss", 2324, true, 0, 0, false, [])]),
        };
        s.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return s;
    }

    static byte[] Lost(InstanceSessionPoe2 s)
    {
        var o = s.CurrentObject(0).WithState("no_rocks", 1);
        return InstanceProgressionPoe2.ComponentUpdate(s.MonsterId(0), (byte)o.ComponentIndex("StateMachine"), o.StateMachineData());
    }

    // Row 2324, from itself, without an end.
    static bool IsBoulderBuff(InstanceSessionPoe2 s, byte[] m) =>
        Enumerable.Range(0, 40).Any(n => m.SequenceEqual(InstanceBuffsPoe2.AddBuff(s.MonsterId(0), (ushort)n, 2324, s.MonsterId(0), 0, values: [])));

    static string Kind(InstanceSessionPoe2 s, byte[] m)
    {
        if (m.SequenceEqual(InstanceSkillsPoe2.SetStance(s.MonsterId(0), 3))) return "stance";
        if (IsBoulderBuff(s, m)) return "buff";
        if (m.SequenceEqual(Lost(s))) return "rocks";
        foreach (var move in s.KitMoves(0))
            if (m.Length >= 17 && m.Take(6).SequenceEqual(InstanceSkillsPoe2.ActionStarted(s.MonsterId(0), 0, 0, 0, 0, move.SkillId, 0)[..6])
                && m.AsSpan(m.Length - 7, 4).SequenceEqual((byte[])[(byte)(move.SkillId >> 24), (byte)(move.SkillId >> 16), (byte)(move.SkillId >> 8), (byte)move.SkillId]))
                return move.Kind == MonsterMoveKind.Melee ? "blow" : "roll";
        return "";
    }

    // What it does, by frame, and whether its run ended in that one.
    static List<(double At, string What, bool Ending)> Watch(InstanceSessionPoe2 s, double seconds)
    {
        var seen = new List<(double, string, bool)>();
        for (double t = 0; t < seconds; t += 0.05)
        {
            bool ran = s.ChargeOf(0) is { Began: true, Ending: false };
            foreach (var m in s.Tick(t))
                if (Kind(s, m) is { Length: > 0 } what) seen.Add((t, what, ran && s.ChargeOf(0) is null or (_, true)));
        }
        return seen;
    }

    // Recorded (20261229-201458): the boulder goes as the roll's run ends, in one frame, though the roll hit nobody. From 12 cells too, where its row's least of 30 bars it.
    // Expectation changed: it was gone with the first blow, which no ant with a boulder made.
    [Theory]
    [InlineData(35)]
    [InlineData(12)]
    public void It_rolls_with_its_boulder_loses_it_as_the_run_ends_and_strikes_from_then_on(int away)
    {
        var s = Rolling(away);
        int before = s.MonsterResistance(0, Poe2DamageType.Fire, 0), lightning = s.MonsterResistance(0, Poe2DamageType.Lightning, 0);

        var seen = Watch(s, 14);

        Assert.Equal(["roll", "stance", "buff", "rocks"], seen.Take(4).Select(x => x.What));
        Assert.All(seen.Skip(4), x => Assert.Equal("blow", x.What));
        Assert.True(seen.Count > 5);
        Assert.Single(seen.Skip(1).Take(3).Select(x => x.At).Distinct());
        Assert.True(seen[1].Ending);
        Assert.InRange(seen[1].At - seen[0].At, 0.5, 3);
        Assert.Equal((before - 30, lightning), (s.MonsterResistance(0, Poe2DamageType.Fire, 14), s.MonsterResistance(0, Poe2DamageType.Lightning, 14)));
        Assert.Equal(before - 30, s.MonsterResistance(0, Poe2DamageType.Cold, 14));
    }

    [Fact]
    public void A_roll_whose_clips_are_not_known_takes_it_with_its_action()
    {
        var seen = Watch(Rolling(35, clips: false), 14);
        Assert.Equal(["roll", "stance", "buff", "rocks", "blow"], seen.Take(5).Select(x => x.What));
    }

    // Recorded: the three that came without one only struck.
    [Theory]
    [InlineData(35)]
    [InlineData(4)]
    public void One_that_comes_without_a_boulder_only_strikes(int away)
    {
        var seen = Watch(Rolling(away, boulder: false), 12);
        Assert.NotEmpty(seen);
        Assert.All(seen, x => Assert.Equal("blow", x.What));
    }

    // Recorded: 17 of 17 killed with it, in the frame of the death, without a stance.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Its_death_takes_the_boulder(bool byTheRoll)
    {
        var s = Rolling(100, byTheRoll: byTheRoll);
        byte[] lost = Lost(s);
        var sent = s.DamageMonsterQuietly(0, 100_000, 1).ToList();
        Assert.Equal(byTheRoll ? (string[])["buff", "rocks"] : [], sent.Select(m => m.SequenceEqual(lost) ? "rocks" : Kind(s, m)).Where(k => k != ""));
    }

    [Fact]
    public void The_voltaxic_ones_are_given_no_buff()
    {
        var seen = Watch(Rolling(35, id: Ant + "/RockSliderVoltaxic"), 6);
        Assert.Equal(["roll", "stance", "rocks"], seen.Take(3).Select(x => x.What));
    }

    [Fact]
    public void Without_the_rule_an_ant_with_its_boulder_strikes()
    {
        var seen = Watch(Rolling(12, byTheRoll: false), 6);
        Assert.Equal(["rocks", "blow"], seen.Take(2).Select(x => x.What));
    }

    [Theory]
    [InlineData(false, "no_rocks")]
    [InlineData(true, "burrowed")]
    public void Nothing_is_told_with_the_switch_off_or_of_a_type_without_the_state(bool shown, string state)
    {
        var (s, _) = InWorld(100, shown, state);
        byte[] update = InstanceProgressionPoe2.ComponentUpdate(s.MonsterId(0), 0, [])[..6];
        Assert.DoesNotContain(Stun(s, StunPoe2.Outcome.Heavy, 1), m => m.Take(6).SequenceEqual(update));
    }
}
