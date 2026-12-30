using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>Beira's wolf summon message by message, as three summons on the official server show it (28 and 29 Dec 2026, 1.0.1).</summary>
[Collection(SharedState.Name)]
public class BeiraRaisedWolvesPoe2Tests : SharedState
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static readonly Poe2Monsters.LevelStats Level2 = new(2, 20, 10, 10, 0, 0, 0);
    const string Beira = Act1BossScripts.Beira, Wolf = Act1BossScripts.BeiraWolf, Summon = "GTCarrionCroneWolfSummon";
    const uint BossId = 0x1001;

    static readonly Poe2Bosses Table = Poe2Bosses.Parse("""
        {"bosses": [
         {"id":"Metadata/Monsters/Hags/UrchinHagBoss","row":237,"name":"Beira of the Rotten Pack","areas":[{"area":"G1_2","level":2}],
          "killFlag":"G1_2UrchinHagBossKilled","bar":true,
          "skills":[
           {"effect":1198,"id":"MeleeAtAnimationSpeedUnique","active":"melee","castMs":1000,"levels":[[1,500,600]]},
           {"effect":7420,"id":"GTCarrionCroneWolfSummon","active":"geometry_trigger","castMs":1000,"levels":[[1,503,603]],"animation":"RaiseSpectre",
            "cooldownMs":25000,"skillId":1166,
            "trigger":{"row":510,"effect":2317,"effectId":"SSMCarrionCroneRaiseWolves","waves":5,"durationMs":0,"shape":4,"origin":2,"outer":80,
             "inner":30,"arc":0,"direction":4,"turn":0,"mode":3,"angle":{"type":1,"mirror":false,"count":1,"growth":0.0,"step":0},
             "distance":{"type":2,"mirror":false,"count":1,"growth":0.0,"step":0},"exponent":0.0,"delayMs":0,"addOuter":false,"jitter":0,
             "statScaled":false,"noReachCheck":false,"retry":true,"offset":[0,0],"randomOffset":0,"followsSpeed":false,"ahead":0}},
           {"effect":2317,"id":"SSMCarrionCroneRaiseWolves","active":"summon_specific_monsters_on_target","castMs":1000,"levels":[[1,504,604]],
            "animation":"RaiseSpectre","stats":{"alternate_minion":1051,"number_of_monsters_to_summon":1}},
           {"effect":7016,"id":"EGCarrionCroneRevive","active":"execute_geal","castMs":1000,"levels":[[1,505,605]],"skillId":1108}
          ]}
        ]}
        """);

    // Her raise_freeze_01 and her wolves' raise_01 and revive_01, with their events.
    static readonly Poe2AnimationClips Clips = new(
        new Dictionary<string, Poe2AnimationClips.Variety>
        {
            [Beira] = new(["Metadata/Monsters/Hags/Carrion_Crone.ao"], false, true,
                new Dictionary<string, Poe2AnimationClips.Key> { ["RaiseSpectre"] = new([new Poe2AnimationClips.Entry("raise_freeze_01")]) }, Stance: "stance2"),
            [Wolf] = new(["Metadata/Monsters/Wolves/WolfZombie.ao"], false, true,
                new Dictionary<string, Poe2AnimationClips.Key> { ["ChangeToStance4"] = new([new Poe2AnimationClips.Entry("raise_01")]) }, Stance: "stance5"),
        },
        new Dictionary<string, Poe2AnimationClips.Rig>
        {
            ["Metadata/Monsters/Hags/Carrion_Crone.ao"] = new("Art/Models/MONSTERS/Hags/rig.amd", new()
            {
                ["raise_freeze_01"] = new(4200, new()
                {
                    ["contact"] = [400, 500, 600, 700, 800], ["stop_tracking"] = [828], ["stop_beams"] = [2424], ["revive_wave"] = [3634],
                }),
            }),
            ["Metadata/Monsters/Wolves/WolfZombie.ao"] = new(null, new() { ["raise_01"] = new(2500), ["revive_01"] = new(3000) }),
        },
        []);

    static Poe2Monster Monster(string id, ushort row, string[] states, uint life, bool dormant = false)
    {
        var v = new Poe2Monsters.Variety(id, row, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"], SharedStates: states,
            AttackSpeed: 1500, MaximumAttackDistance: 6, MovementSpeed: 30, ObjectSize: 3, MaxAgroRange: 60, AttackEffect: 1, AttackLevels: [[1, 500, 600]]);
        var attack = Poe2Monsters.AttackOf(v, Level2);
        IReadOnlyList<GrantedSkillPoe2> skills = Table.Find(id) is { } boss ? Poe2Bosses.SkillsFor(boss, 2, attack) : [Poe2Monsters.Skill(attack!)];
        return new Poe2Monster(id, row, 2, new MonsterObjectPoe2(215, 200, life, v.Components, SharedStates: states, Skills: skills), v, Level2, attack) { Dormant = dormant };
    }

    // One summon of hers from its 0x1c8 to the end of the wolves' revival: the messages by their time after it.
    static (InstanceSessionPoe2 Session, List<(double T, byte[] M)> Sent, List<uint> Wolves) OneSummon()
    {
        var monsters = new List<Poe2Monster> { Monster(Beira, 237, ["boss_life_bar", "disable_life_bar", "first_aggro", "dead", "intro", "raising_wolves"], 1000) };
        for (int n = 0; n < 5; n++) monsters.Add(Monster(Wolf, 386, ["raising"], 50, dormant: true));
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 50000,
            Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))), monsters: monsters, random: new Random(1)) { BossTable = Table, AnimationClips = Clips };
        var move = Act1BossScripts.BeiraByGuides.Phases[1].Moves.First(m => m.Effect == Summon);
        session.OverrideBoss(Beira, new BossScriptPoe2 { Phases = [new BossPhasePoe2("one") { Moves = [move] }] });
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        var sent = new List<(double T, byte[] M)>();
        for (int n = 0; n <= 1200; n++) foreach (var m in session.Tick(n * 0.01)) sent.Add((n * 0.01, m));
        double start = sent.First(x => Is(x.M, InstanceSkillsPoe2.ActionStartedId) && ObjectOf(x.M) == BossId && SkillOf(x.M) == Table.Find(Beira)!.SkillId(Summon)).T;
        sent = [.. sent.Where(x => x.T >= start && x.T < start + 7.2).Select(x => (Math.Round(x.T - start, 3), x.M))];
        return (session, sent, [.. sent.Where(x => Is(x.M, InstanceProtocolPoe2.CreateObjectId) && ObjectOf(x.M) > BossId && ObjectOf(x.M) <= BossId + 5).Select(x => ObjectOf(x.M))]);
    }

    static bool Is(byte[] m, ushort id) => BinaryPrimitives.ReadUInt16BigEndian(m) == id;
    static uint ObjectOf(byte[] m) => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
    static uint SkillOf(byte[] m) => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(m.Length - 7));
    static byte[] Creation(List<(double T, byte[] M)> sent, uint id) => sent.Single(x => Is(x.M, InstanceProtocolPoe2.CreateObjectId) && ObjectOf(x.M) == id).M;
    static byte[] Little(uint v) => BitConverter.GetBytes(v);

    // The base data of a recorded wolf: two entries, owner = her, target = itself, the second with a 1 before its value
    // (with a 0 the client writes "Attempted to add to a locked variable" into its log).
    static byte[] Names(uint wolf) => [0x02, 0x02, 0x9c, 0xfc, 0xf0, 0x40, 0, 1, 1, .. Little(BossId), 0x3a, 0xac, 0x50, 0xb3, 1, 1, 1, .. Little(wolf)];

    [Fact]
    public void Each_wolf_names_her_as_its_owner_and_itself_as_its_target()
    {
        var (_, sent, wolves) = OneSummon();
        Assert.Equal(5, wolves.Count);
        Assert.All(wolves, w => Assert.True(Creation(sent, w).AsSpan().IndexOf(Names(w)) > 0));

        InstanceSessionPoe2.WolvesNameHer = false;
        try
        {
            (_, sent, wolves) = OneSummon();
            Assert.All(wolves, w => Assert.True(Creation(sent, w).AsSpan().IndexOf(Little(MonsterObjectPoe2.OwnerKey)) < 0));
        }
        finally { InstanceSessionPoe2.WolvesNameHer = true; }
    }

    [Fact]
    public void A_wolfs_body_names_neither()
    {
        var wolf = new MonsterObjectPoe2(215, 200, 50, MonsterObjectPoe2.BaseComponents) { Owner = BossId, Target = BossId + 1 };
        Assert.Equal(2, wolf.Blob()[1]);
        Assert.Equal(0, (wolf with { Dead = true }).Blob()[1]);
    }

    [Fact]
    public void The_ribbons_are_sent_to_her_hand_in_every_frame_until_the_fifth_wolf_is_there()
    {
        var (_, sent, wolves) = OneSummon();
        var calls = sent.Where(x => Is(x.M, InstanceGealPoe2.CallFunctionId)).ToList();
        // As recorded, 3 of 3: 13, 10, 7, 4 and 1.
        Assert.Equal([13, 10, 7, 4, 1], wolves.Select(w => calls.Count(x => x.M.AsSpan().SequenceEqual(InstanceGealPoe2.CallFunction(w, "update_beam_position")))));
        Assert.Equal(35, calls.Count);
        Assert.All(calls, x => Assert.InRange(x.T, 0.4, 0.83));
    }

    [Fact]
    public void Each_wolf_rises_in_its_creation_and_stands_in_stance_4_when_it_has_risen()
    {
        var (_, sent, wolves) = OneSummon();
        uint rise = BossBasicActionsPoe2.SkillId("ChangeToStance4")!.Value;
        foreach (uint w in wolves)
        {
            var born = sent.Single(x => Is(x.M, InstanceProtocolPoe2.CreateObjectId) && ObjectOf(x.M) == w);
            // Begins ChangeToStance4 aimed at itself: skill, number, the unset stamp, the target; and at the end raising 1 and no task.
            int at = born.M.AsSpan().IndexOf(Little(rise));
            Assert.True(at > 0);
            Assert.Equal(w, BinaryPrimitives.ReadUInt32LittleEndian(born.M.AsSpan(at + 10)));
            Assert.Equal(0x0800, BinaryPrimitives.ReadUInt16LittleEndian(born.M.AsSpan(at + 22)));
            Assert.Equal([1, 0, 1, 0, 0], born.M[^5..]);   // the state's flag is 0, as recorded
            // Nothing orders it again, and nothing but the end of the beam tells its state.
            Assert.DoesNotContain(sent, x => Is(x.M, InstanceSkillsPoe2.ActionStartedId) && ObjectOf(x.M) == w && SkillOf(x.M) == rise);
            var off = Assert.Single(sent, x => Is(x.M, 0x2f9) && ObjectOf(x.M) == w);
            Assert.InRange(off.T, 2.42, 2.44);
            Assert.Equal([1, 0, 0, 0], off.M[^4..]);
            var stance = sent.First(x => Is(x.M, InstanceSkillsPoe2.SetStanceId) && ObjectOf(x.M) == w);
            Assert.Equal(3, stance.M[^1]);
            Assert.InRange(stance.T - born.T, 2.49, 2.52);
        }
    }

    [Fact]
    public void Her_revive_wave_names_its_event_and_has_an_object_of_its_own()
    {
        var (_, sent, wolves) = OneSummon();
        var part = Assert.Single(sent, x => Is(x.M, InstanceSkillsPoe2.TriggeredAtEventId) && ObjectOf(x.M) == BossId);
        Assert.InRange(part.T, 3.634, 3.65);
        Assert.Equal(Table.Find(Beira)!.SkillId(Act1BossScripts.BeiraReviveEffect), BinaryPrimitives.ReadUInt32BigEndian(part.M.AsSpan(13)));
        // As recorded: flags 0x2a1, herself as the target, then clip 0x1d at 3.634 s and the event's name.
        Assert.Equal(0x2a1, BinaryPrimitives.ReadUInt16BigEndian(part.M.AsSpan(19)));
        Assert.Equal(BossId, BinaryPrimitives.ReadUInt32BigEndian(part.M.AsSpan(25)));
        Assert.Equal(Convert.FromHexString("0000001D40689739BAAD"), part.M[29..39]);

        var wave = Assert.Single(sent, x => Is(x.M, InstanceProtocolPoe2.CreateObjectId) && !wolves.Contains(ObjectOf(x.M)));
        Assert.Equal(part.T, wave.T);
        Assert.True(wave.M.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes("CarrionCrone/magic_wave.ao")) > 0);
        Assert.InRange(sent.Single(x => Is(x.M, InstanceProtocolPoe2.RemoveObjectId) && ObjectOf(x.M) == ObjectOf(wave.M)).T - wave.T, 1.99, 2.02);
        Assert.DoesNotContain(sent, x => Is(x.M, InstanceSkillsPoe2.TriggeredActionId) && ObjectOf(x.M) == BossId);
    }

    [Fact]
    public void Her_wolves_revive_as_her_wave_reaches_them()
    {
        var (session, sent, wolves) = OneSummon();
        double wave = sent.Single(x => Is(x.M, InstanceSkillsPoe2.TriggeredAtEventId) && ObjectOf(x.M) == BossId).T;
        uint revive = BossBasicActionsPoe2.SkillId("ChangeToStance2")!.Value;
        // Recorded for the wolves 30, 40, 50, 60 and 70 cells from her, the earliest and the latest of three summons; a frame either way.
        (double From, double To)[] recorded = [(0.037, 0.063), (0.060, 0.065), (0.096, 0.104), (0.130, 0.136), (0.164, 0.168)];
        for (int n = 0; n < 5; n++)
        {
            uint w = wolves[n];
            var order = sent.Single(x => Is(x.M, InstanceSkillsPoe2.ActionStartedId) && ObjectOf(x.M) == w && SkillOf(x.M) == revive);
            Assert.InRange(order.T - wave, recorded[n].From - 0.034, recorded[n].To + 0.034);
            Assert.Equal(0x0880, BinaryPrimitives.ReadUInt16BigEndian(order.M.AsSpan(13)));
            Assert.Equal(w, BinaryPrimitives.ReadUInt32BigEndian(order.M.AsSpan(15)));
            Assert.Contains(sent, x => x.T == order.T && Is(x.M, InstanceSkillsPoe2.ActionBeginsId) && ObjectOf(x.M) == w);
            Assert.Equal(1, sent.Last(x => Is(x.M, InstanceSkillsPoe2.SetStanceId) && ObjectOf(x.M) == w).M[^1]);
        }
        var orders = wolves.Select(w => sent.Single(x => Is(x.M, InstanceSkillsPoe2.ActionStartedId) && ObjectOf(x.M) == w && SkillOf(x.M) == revive).T).ToList();
        Assert.Equal(orders.Order(), orders);
        Assert.True(orders[4] - orders[0] > 0.1);
    }
}
