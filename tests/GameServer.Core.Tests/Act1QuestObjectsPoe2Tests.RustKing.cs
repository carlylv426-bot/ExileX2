using System.Buffers.Binary;
using System.Reflection;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

// The Rust King's entrance as recorded on the official server, 28 Dec, 1.0.1 (InstanceSessionPoe2.RustKingEntrance.cs). Each needs Game_POE2_RUST_KING_ENTRANCE, on by default.
public partial class Act1QuestObjectsPoe2Tests
{
    const double Frame = 0.033;

    static readonly string[] KingStates = ["boss_life_bar", "first_aggro", "disable_life_bar", "pre_emerge_hidden", "roaming", "audio_param", "dead"];

    sealed class Emerging
    {
        public readonly InstanceSessionPoe2 Session;
        public readonly List<(double At, byte[] M)> Sent = [];
        public readonly List<byte[]> Entered;
        public double Now;

        public Emerging(params string[] flags)
        {
            var level = new Poe2Monsters.LevelStats(5, 158, 29.93, 100, 0, 0, 0);
            var v = new Poe2Monsters.Variety(Poe2QuestObjects.RustKing, 278, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"], SharedStates: KingStates,
                AttackSpeed: 1650, MaximumAttackDistance: 6, MovementSpeed: 30, ObjectSize: 3, MaxAgroRange: 60, AttackEffect: 7, AttackLevels: [[1, 700, 800]]);
            var attack = Poe2Monsters.AttackOf(v, level);
            Poe2Monster King(int y) => new(v.Id, 278, 5, new MonsterObjectPoe2(230, y, 1000, v.Components, SharedStates: v.SharedStates,
                Skills: Poe2Bosses.SkillsFor(RustKingTable.Find(v.Id)!, 5, attack)), v, level, attack) { Dormant = true };
            var heaps = Poe2QuestObjects.RustHeaps([.. new[] { 200, 204, 208 }.Select(y => new Poe2Areas.PlacedObject(Poe2QuestObjects.RustKingSpot, "a model", "a room", 230, y, 1.5f))]);
            var objects = new[] { 200, 204, 208 }.Select(y => Poe2ServerObjects.Of(ObeliskType, 210, y))
                .Concat(Poe2ServerObjects.InArea([.. heaps], Poe2QuestObjects.WithRustHeap(new Dictionary<string, Poe2ServerObjects.ObjectType>()), []));
            Session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 50000, Mana: 30, ClassRow: 6), walkSpeed: 100, itemTypes: Types,
                serverObjects: [.. objects], questFlags: flags, quests: Quests, area: Poe2Areas.ById("G1_5"), monsters: [King(200), King(204), King(208)], random: new Random(3))
            { BossTable = RustKingTable, Buffs = new Poe2Buffs([new("hidden_monster", 152, true, 0, 0, false, [])]) };
            Entered = [.. Session.Handle(AreaGenerated, 0)];
        }

        public void Run(double seconds)
        {
            for (double end = Now + seconds; Now < end; Now += Frame) Sent.AddRange(Session.Tick(Now).Select(m => (Now, m)));
        }

        // The first two obelisks open, the third calls him. Returns when.
        public double Call()
        {
            foreach (var (obelisk, at) in new[] { (0, 10.0), (1, 20.0), (2, 30.0) })
            {
                Run(at - Now);
                Sent.AddRange(Session.Handle(Click(Session.ServerObjectId(obelisk)), Now).Select(m => (Now, m)));
                Sent.AddRange(Session.Handle(InstanceCombatPoe2Tests.Release, Now).Select(m => (Now, m)));
            }
            for (double end = Now + 5; Now < end && Session.IsDormant(2);) Run(Frame);
            Assert.False(Session.IsDormant(2));
            return Sent.First(s => Is(s.M, InstanceProtocolPoe2.CreateObjectId, King)).At;
        }

        public uint King => Session.MonsterId(2);
        public uint Heap => Session.ServerObjectId(5);

        public static bool Is(byte[] m, ushort id, uint about) => m.Length >= 6 && BinaryPrimitives.ReadUInt16BigEndian(m) == id && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == about;

        public List<(double At, byte[] M)> About(uint id) => [.. Sent.Where(s => s.M.Length >= 6 && BinaryPrimitives.ReadUInt32BigEndian(s.M.AsSpan(2)) == id)];

        public int? KingState(string name) => ((MonsterObjectPoe2)typeof(InstanceSessionPoe2).GetMethod("CurrentObject", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Session, [2])!).State(name);

        public void Hurt(int damage) => Sent.AddRange(((IEnumerable<byte[]>)typeof(InstanceSessionPoe2).GetMethod("DamageMonsterQuietly",
            BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Session, [2, damage, Now])!).ToList().Select(m => (Now, m)));

        public void PlayerLifeIs(int life) => typeof(InstanceSessionPoe2).GetField("_playerLife", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Session, life);
    }

    [Fact]
    public void The_rust_king_comes_out_of_his_heap_when_its_clip_is_over()
    {
        var e = new Emerging();
        for (int k = 3; k < 6; k++)
        {
            // The type as recorded, and 22 bytes: no model, not transitioned (the official record has 11 more, an entry before them that this server leaves out of every object).
            var heap = Assert.Single(e.Entered, m => Emerging.Is(m, InstanceProtocolPoe2.CreateObjectId, e.Session.ServerObjectId(k)));
            Assert.Equal(3839000261u, BinaryPrimitives.ReadUInt32BigEndian(heap.AsSpan(13)));
            Assert.Equal((22, 0, 1, 0), ((int)heap[17], (int)heap[^3], (int)heap[^2], (int)heap[^1]));
        }

        double called = e.Call();
        // One frame: the heap's transition, he himself, the quest's flag.
        var turned = Assert.Single(e.About(e.Heap));
        Assert.Equal(called, turned.At);
        Assert.Equal(Convert.FromHexString("02F9" + e.Heap.ToString("X8") + "00000000000000020302"), turned.M);
        Assert.Contains(Poe2QuestTriggers.RustKingActive, e.Session.QuestFlags);
        Assert.Equal(1, e.KingState("pre_emerge_hidden"));
        Assert.Empty(e.About(e.Session.ServerObjectId(3)));

        // Then nothing about either until the clip is over, and nobody can hurt him.
        int life = e.Session.MonsterLife(2);
        e.Run(called + 5 - e.Now);
        int sent = e.Sent.Count;
        e.Hurt(500);
        e.Sent.RemoveRange(sent, e.Sent.Count - sent);     // (his life is told again, unchanged)
        e.Run(called + 9.95 - e.Now);
        Assert.Equal(life, e.Session.MonsterLife(2));
        Assert.Equal("", string.Join(" ", e.About(e.Heap).Concat(e.About(e.King)).Where(s => s.At > called).Select(s => FormattableString.Invariant($"{s.At - called:0.000}:{Convert.ToHexString(s.M)}"))));

        e.Run(0.5);
        var gone = e.About(e.Heap).Where(s => s.At > called).ToList();
        Assert.Equal([0x1c5, InstanceProtocolPoe2.RemoveObjectId], gone.Select(s => (int)BinaryPrimitives.ReadUInt16BigEndian(s.M)));
        Assert.Equal(Convert.FromHexString("01C5" + e.Heap.ToString("X8") + e.Heap.ToString("X8") + "020001"), gone[0].M);
        double stands = gone[0].At;
        Assert.All(gone, g => Assert.Equal(stands, g.At));
        Assert.InRange(stands - called, 9.98, 10.03);
        Assert.Equal(stands, e.About(e.King).First(s => s.At > called).At);
        Assert.Contains(e.Sent, s => s.At == stands && s.M.SequenceEqual(InstanceBuffsPoe2.RemoveBuff(e.King, 2)));
        Assert.Equal((0, 1, 1, 1), (e.KingState("pre_emerge_hidden"), e.KingState("boss_life_bar"), e.KingState("audio_param"), e.KingState("roaming")));

        // Three frames on his fight begins and with it his first attack.
        double ordered = e.About(e.King).First(s => Emerging.Is(s.M, InstanceSkillsPoe2.ActionStartedId, e.King)).At;
        Assert.InRange(ordered - stands, 0.09, 0.14);
        Assert.Equal(1, e.KingState("first_aggro"));
        e.Hurt(50);
        Assert.True(e.Session.MonsterLife(2) < life);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_who_dies_while_the_rust_king_comes_out_can_still_fight_him(bool revivedBefore)
    {
        var e = new Emerging();
        double called = e.Call();
        e.Run(3);
        e.PlayerLifeIs(0);
        e.Run(revivedBefore ? 2 : 12);
        Assert.Equal(!revivedBefore, e.KingState("pre_emerge_hidden") == 0);
        Assert.Equal(0, e.KingState("first_aggro"));
        e.Sent.AddRange(e.Session.Handle(Convert.FromHexString("006C0000"), e.Now).Select(m => (e.Now, m)));
        e.Run(15);
        Assert.Equal((0, 1), (e.KingState("pre_emerge_hidden"), e.KingState("first_aggro")));
        Assert.Single(e.Sent, s => Emerging.Is(s.M, InstanceProtocolPoe2.RemoveObjectId, e.Heap));
        for (int n = 0; n < 200 && e.Session.MonsterLife(2) > 0; n++) { e.Hurt(5000); e.Run(0.1); }
        Assert.Equal(2, e.Session.ServerObjects[2].TransitionState);
        Assert.Contains(Poe2QuestObjects.RustKingSlain, e.Session.QuestFlags);
        // (Recorded: his music's last phase with his death. Game_POE2_RUST_KING_EFFECTS.)
        Assert.Equal(RustKingEffectsPoe2.Enabled ? 2 : 1, e.KingState("audio_param"));
    }

    // After a lost fight he stands there: the heap is gone, so nothing would show him before she is near again.
    [Fact]
    public void The_rust_king_is_not_hidden_again_by_a_lost_fight()
    {
        var e = new Emerging();
        e.Call();
        e.Run(12);
        Assert.Equal(1, e.KingState("first_aggro"));
        e.PlayerLifeIs(0);
        e.Run(1);
        e.Sent.AddRange(e.Session.Handle(Convert.FromHexString("006C0000"), e.Now).Select(m => (e.Now, m)));
        Assert.Equal(0, e.KingState("pre_emerge_hidden"));
        e.Run(3);
        Assert.Equal((0, 1), (e.KingState("pre_emerge_hidden"), e.KingState("first_aggro")));
    }

    // She left while he came out: another session finds heap, King and obelisk as before the click.
    [Fact]
    public void The_entrance_starts_over_for_one_who_left_during_it_and_there_is_no_heap_after_his_death()
    {
        var first = new Emerging();
        first.Call();
        var again = new Emerging([.. first.Session.QuestFlags]);
        double called = again.Call();
        again.Run(11);
        Assert.Equal((0, 1), (again.KingState("pre_emerge_hidden"), again.KingState("first_aggro")));

        var slain = new Emerging(Poe2QuestObjects.RustKingSlain);
        Assert.DoesNotContain(slain.Entered, m => Enumerable.Range(3, 3).Any(k => Emerging.Is(m, InstanceProtocolPoe2.CreateObjectId, slain.Session.ServerObjectId(k))));
    }
}
