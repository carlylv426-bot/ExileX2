using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>Jamanra, the Abomination takes the fight to the Dreadnought's second arena: the order of what the client is told, that nobody is hurt meanwhile,
/// and that the player is locked in or out by no death, way back or portal.</summary>
public class SecondArenaPoe2Tests
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static readonly byte[] Resurrect = Convert.FromHexString("006C0000");
    static readonly Poe2Monsters.LevelStats Level = new(31, 20, 10, 10, 0, 0, 0);
    const string Jamanra = Poe2SecondArena.Boss, Friend = "Metadata/Monsters/PerennialKingStage2/PerennialKingCorpseFriend1";
    const uint BossId = 0x1001;
    const int Life = 100_000;
    static readonly (int X, int Y) Home = (1139, 3647), First = (1138, 3576), Second = (276, 2729);
    static readonly Dictionary<int, (int X, int Y)> Pads = new() { [1] = First, [2] = Second };
    static readonly string[] States = ["boss_life_bar", "disable_life_bar", "first_aggro", "dead", "first_arena_complete"];

    static readonly Poe2Bosses Table = Poe2Bosses.Parse("""
        {"bosses": [
         {"id":"Metadata/Monsters/PerennialKingStage2/PerennialKing","row":1704,"name":"Jamanra, the Abomination","areas":[{"area":"G2_12","level":31}],
          "killFlag":"G2_12_2PerennialKingBossKilled","bar":true,
          "skills":[
           {"effect":1198,"id":"MeleeAtAnimationSpeedUnique","active":"melee","castMs":1000,"levels":[[1,500,600]]},
           {"effect":5972,"id":"EASAbsoluteCartnage","active":"empty_action_spell","castMs":1000,"levels":[[1,520,620]],"animation":"Frenzy"}
          ]}
        ]}
        """);

    static Poe2Monster Monster(string id, ushort row, string[]? states, uint life, bool dormant = false)
    {
        var v = new Poe2Monsters.Variety(id, row, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"], SharedStates: states,
            AttackSpeed: 1500, MaximumAttackDistance: 6, MovementSpeed: 30, ObjectSize: 3, MaxAgroRange: 135, AttackEffect: 1, AttackLevels: [[31, 500, 600]]);
        var attack = Poe2Monsters.AttackOf(v, Level);
        IReadOnlyList<GrantedSkillPoe2> skills = Table.Find(id) is { } boss ? Poe2Bosses.SkillsFor(boss, 31, attack) : [Poe2Monsters.Skill(attack!)];
        return new Poe2Monster(id, row, 31, new MonsterObjectPoe2(Home.X, Home.Y, life, v.Components, SharedStates: states, Skills: skills), v, Level, attack) { Dormant = dormant };
    }

    sealed class Fight
    {
        public readonly InstanceSessionPoe2 Session;
        // As quest-objects.json has them.
        static ServerObjectPoe2 Half(string type, int y, params string[] states) => new(type, 1138, y, ["Positioned", "BaseEvents", "Animated", "Functions", "StateMachine"])
            { StateDefaults = [.. states.Select(s => (s, 0))], SharedStates = [.. states.Select(_ => 0)] };
        public readonly List<(double At, byte[] Message)> Sent = [];
        public double Now;

        public Fight(bool telepads = true, (int X, int Y)? walls = null)
        {
            Session = new(new PlayerObjectPoe2(First.X, First.Y, Life: 50_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
                monsters: [Monster(Jamanra, 1704, States, Life), Monster(Friend, 1705, null, 50, dormant: true)], random: new Random(3), area: new Poe2Areas.Area("G2_12", 0x1234, 31, []),
                walkable: (x, y) => (x, y) != walls,
                serverObjects: [Half(Poe2SecondArena.Deck, 3556, "has_exploded", "stop_all_dreadnought_movement"), Half(Poe2SecondArena.DeckFront, 3733, "has_exploded")])
            { BossTapers = false, BossTable = Table, PortalInstance = 7, LaterActsTravel = true, Telepads = telepads ? Pads : [] };
            Session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        }

        public void Run(double seconds)
        {
            for (double to = Now + seconds; Now < to; Now += 1 / 30.0) foreach (var m in Session.Tick(Now)) Sent.Add((Now, m));
        }

        public void Hit(double share) { foreach (var _ in Session.DamageMonsterQuietly(0, (int)(Life * share), Now)) { } }

        /// <summary>To his change: brought to 66 % and past what he was doing.</summary>
        public double Change()
        {
            Run(1);
            Hit(0.5);
            Assert.Equal(Life * 0.66, Session.MonsterLife(0), 1.0);
            Sent.Clear();
            for (double to = Now + 15; Now < to && !Session.BossUnhurt(0, Now);) Run(0.03);
            Assert.True(Session.BossUnhurt(0, Now));
            return Now;
        }

        public double? Called(string function) => Of(m => m.AsSpan().SequenceEqual(InstanceGealPoe2.CallFunction(BossId, function)));
        public double? Of(Func<byte[], bool> which) => Sent.Where(s => which(s.Message)).Select(s => (double?)s.At).FirstOrDefault();
        public (int X, int Y) Player => Session.Walk.Cell(Now);
        public (int X, int Y) Boss => Session.MonsterCell(0, Now);
    }

    static int Id(byte[] m) => m[0] << 8 | m[1];
    static bool Teleports(byte[] m, uint id) => Id(m) == InstanceMovementPoe2.TeleportId && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id;
    static double Far((int X, int Y) a, (int X, int Y) b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    [Fact]
    public void He_cuts_the_deck_and_the_fight_goes_on_in_the_sand()
    {
        var f = new Fight();
        double from = f.Change();
        int life = f.Session.PlayerLife;
        f.Run(14);
        Assert.Equal(5.69, f.Called("destroy_cart_core")!.Value - from, 0.1);
        Assert.Equal(7.757, f.Called("fade_out")!.Value - from, 0.1);
        double moved = f.Of(m => Teleports(m, BossId))!.Value;
        Assert.InRange(moved - f.Called("fade_out")!.Value, 0.9, 1.2);   // while the picture is black
        Assert.True(f.Session.InSecondArena(0));
        Assert.Equal(1, f.Session.CurrentObject(0).State("first_arena_complete"));
        Assert.InRange(Far(f.Player, Second), 0, 3);
        Assert.InRange(Far(f.Boss, Second), 0, 60);
        Assert.False(f.Session.BossUnhurt(0, f.Now));
        f.Sent.Clear();
        f.Run(8);
        Assert.True(f.Session.PlayerLife < life || f.Sent.Any(s => Id(s.Message) == InstanceSkillsPoe2.ActionStartedId), "he fights on");
    }

    [Fact]
    public void The_deck_is_whole_until_he_cuts_it()
    {
        var f = new Fight();
        double from = f.Change();
        int[] States() => [f.Session.ServerObject(0).State("has_exploded")!.Value, f.Session.ServerObject(0).State("stop_all_dreadnought_movement")!.Value,
            f.Session.ServerObject(1).State("has_exploded")!.Value];
        f.Run(5);
        Assert.Equal([0, 0, 0], States());
        f.Run(1.5);
        Assert.Equal([1, 1, 1], States());
        double cut = f.Called("destroy_cart_core")!.Value;
        foreach (int i in (int[])[0, 1])     // told in place: created again, the client would run none of its on_state_* events
        {
            uint id = f.Session.ServerObjectId(i);
            Assert.Equal(cut, f.Of(m => Id(m) == 0x2f9 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id)!.Value, 0.001);
            Assert.Null(f.Of(m => Id(m) == 0x2f7 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id));
        }
    }

    [Fact]
    public void Nobody_is_hurt_while_the_arena_changes()
    {
        var f = new Fight();
        f.Change();
        int life = f.Session.PlayerLife;
        foreach (double at in (double[])[0, 4, 4.5])
        {
            f.Run(at);
            f.Hit(0.1);
            Assert.Equal(Life * 0.66, f.Session.MonsterLife(0), 1.0);
            Assert.Empty(f.Session.GroundDamagePlayer(500, f.Now));
            Assert.Equal(life, f.Session.PlayerLife);
        }
        // Recorded at both of Count Geonor's moves to his next arena (29 Dec 2026, 1.0.1): nothing hurts her there until she acts, once for 25 s.
        f.Run(6);
        Assert.Empty(f.Session.GroundDamagePlayer(500, f.Now));
        MoveProtectionPoe2Tests.Acts(f.Session);
        f.Run(0.1);
        Assert.NotEmpty(f.Session.GroundDamagePlayer(500, f.Now));
    }

    [Fact]
    public void His_death_there_counts()
    {
        var f = new Fight();
        f.Change();
        f.Run(16);
        f.Hit(0.66);     // held at the last step's threshold or dead
        f.Run(3);
        f.Hit(0.66);
        f.Run(1);
        Assert.Equal(0, f.Session.MonsterLife(0));
        Assert.InRange(Far(f.Boss, Second), 0, 90);
        Assert.Contains("PerennialKingFinalDefeated", f.Session.QuestFlags);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_death_or_a_respawn_loads_the_area_again_with_his_fight_at_its_start(bool dies)
    {
        var f = new Fight();
        f.Change();
        f.Run(16);
        MoveProtectionPoe2Tests.Acts(f.Session);
        f.Run(0.1);
        if (dies) foreach (var _ in f.Session.GroundDamagePlayer(10_000_000, f.Now, pastShield: true)) { }
        else f.Session.Handle(Pause, f.Now);
        var answer = f.Session.Handle(Resurrect, f.Now);
        Assert.Contains(answer, m => Id(m) == InstanceProtocolPoe2.ChangeAreaId);
        Assert.Equal(7UL, f.Session.LeavingByPortal!.Instance);
        Assert.InRange(Far(f.Session.LeavingByPortal.ArriveAt!.Value, First), 0, 5);
        Assert.False(f.Session.InSecondArena(0));
        Assert.Equal((Home, Life), (f.Boss, f.Session.MonsterLife(0)));
        Assert.True(f.Session.CurrentObject(0).State("first_arena_complete") is null or 0);
    }

    static readonly byte[] Pause = [InstanceProtocolPoe2.PauseRequestId >> 8, InstanceProtocolPoe2.PauseRequestId & 0xff, 0, 1];

    [Fact]
    public void A_way_back_to_the_first_arena_starts_him_over_there()
    {
        var f = new Fight();
        f.Change();
        f.Run(16);
        f.Session.Walk.Place(First.X, First.Y, f.Now);
        f.Run(12);
        Assert.False(f.Session.InSecondArena(0));
        Assert.InRange(Far(f.Boss, First), 0, 120);
    }

    [Fact]
    public void Without_the_telepad_or_switched_off_he_stays_where_he_is()
    {
        var f = new Fight(telepads: false);
        f.Run(1);
        f.Hit(0.5);
        f.Run(16);
        Assert.False(f.Session.InSecondArena(0));
        Assert.Null(f.Called("destroy_cart_core"));
        Assert.InRange(Far(f.Boss, First), 0, 120);
    }

    [Fact]
    public void A_portal_opened_in_the_second_arena_leads_before_the_first_while_he_lives()
    {
        var boss = Monster(Jamanra, 1704, States, Life);
        Assert.Equal(First, Poe2SecondArena.Entry("G2_12", (300, 2800), Pads, [boss]));
        Assert.Equal((300, 2800), Poe2SecondArena.Entry("G2_12", (300, 2800), Pads, [boss with { Killed = true }]));
        Assert.Equal((1150, 3600), Poe2SecondArena.Entry("G2_12", (1150, 3600), Pads, [boss]));
        Assert.Equal((300, 2800), Poe2SecondArena.Entry("G2_1", (300, 2800), Pads, [boss]));
    }
}
