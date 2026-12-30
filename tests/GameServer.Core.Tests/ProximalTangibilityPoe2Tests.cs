using System.Buffers.Binary;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>Proximal Tangibility (Game_POE2_PROXIMAL_TANGIBILITY) as nine monsters had it on the official server (recording 20261229-201458).</summary>
[Collection(SharedState.Name)]
public sealed class ProximalTangibilityPoe2Tests : IDisposable
{
    readonly bool _on = Poe2ModHelper.Tangibility, _extras = MonsterObjectPoe2.AllowNoDataExtras;
    public ProximalTangibilityPoe2Tests() => (Poe2ModHelper.Tangibility, MonsterObjectPoe2.AllowNoDataExtras) = (true, true);
    public void Dispose() => (Poe2ModHelper.Tangibility, MonsterObjectPoe2.AllowNoDataExtras) = (_on, _extras);

    const string Zombie = "Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", Helper = "Metadata/Monsters/MonsterMods/ProximalTangibility";
    const int Life = 1000;
    static readonly uint[] Ten = [136, 715, 977, 1175, 5959, 6818, 6819, 10574, 14131, 17885];     // as the recording's 0x1d3 lists them

    static readonly Poe2MonsterRarity.Mod Ethereal = new("MonsterProximalTangibility1", 5160, "Ethereal", true, 16, ["MonsterProximalTangibility"],
        [("ignore_cannot_be_damaged_by_enemies", 0, 0)], [("default", 1)], NeedsMore: true) { Monster = Helper };
    static readonly Dictionary<string, Poe2Monsters.Variety> Varieties = new()
    {
        [Helper] = new(Helper, 591, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"], null) { SharedStates = ["invis_radius"] },
    };

    static IReadOnlyDictionary<string, Poe2Monster> Warners() =>
        Poe2ModHelper.WarnersOf(new Poe2MonsterRarity.Rolled(MonsterRarity.Magic, [], [], new Dictionary<string, int>()) { Affixes = [Ethereal] }, 16, Varieties);

    // She stands at (1000, 1000); it stands still, `x` its cell.
    static (InstanceSessionPoe2 S, List<byte[]> Entry) Enter(int x)
    {
        var variety = new Poe2Monsters.Variety(Zombie, 1736, MonsterObjectPoe2.BaseComponents, null, AttackSpeed: 1000, MaximumAttackDistance: 4, MovementSpeed: 7, MaxAgroRange: 0);
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 1000, GridY: 1000, Life: 58), random: new Random(1),
            monsters: [new Poe2Monster(Zombie, 1736, 16, new MonsterObjectPoe2(x, 1000, Life, MonsterObjectPoe2.BaseComponents), variety) { Warners = Warners() }])
        {
            SightRange = true,
            Buffs = new Poe2Buffs([new("proximal_intangibility", 2535, true, 0, 0, false, []), new("proximal_intangibility_visuals", 2537, true, 2360, 0, false, [])]),
        };
        return (s, [.. s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0)]);
    }

    static ushort Kind(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m);
    static uint Who(byte[] m) => m.Length < 6 ? 0 : BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
    static bool Is(byte[] m, ushort kind, uint who) => Kind(m) == kind && Who(m) == who;
    static uint HelperOf(InstanceSessionPoe2 s, IEnumerable<byte[]> sent) =>
        Who(Assert.Single(sent, m => Kind(m) == InstanceProtocolPoe2.CreateObjectId && Who(m) != s.MonsterId(0) && Who(m) != s.PlayerId));
    static List<byte[]> To(InstanceSessionPoe2 s, double now, int x)
    {
        var (result, sent) = s.Arrange("tp", now, $"{x}", "1000");
        Assert.True(result.Ok);
        return [.. sent, .. s.Tick(now + 0.05), .. s.Tick(now + 0.1)];
    }
    static byte[] Stats(uint bearer, uint helper, int value) => InstanceSessionPoe2.InFrame(InstanceCombatPoe2.StatsUpdate(bearer, [.. Ten.Select(k => (k, value))]), helper, 0x0d);

    [Fact]
    public void It_rolls_and_brings_its_helper_only_with_the_switch()
    {
        Assert.True(Poe2MonsterRarity.CanRoll(Ethereal, full: false));
        Assert.Single(Warners());
        Poe2ModHelper.Tangibility = false;
        Assert.False(Poe2MonsterRarity.CanRoll(Ethereal, full: true));
        Assert.Empty(Warners());
    }

    [Fact]
    public void Far_from_her_nothing_touches_it_and_within_39_cells_everything_does()
    {
        var (s, entry) = Enter(1060);
        uint id = s.MonsterId(0), helper = HelperOf(s, entry);
        Assert.True(s.IsIntangible(0));
        Assert.False(s.MonsterTargetable(0, 0.5));
        _ = s.DamageMonster(0, 100, 0.5).ToList();
        Assert.Equal(Life, s.MonsterLife(0));

        // The helper is put on its cell in every frame.
        var step = s.Tick(1).ToList();
        Assert.Contains(step, m => m.SequenceEqual(InstanceSessionPoe2.InFrame(InstanceMovementPoe2.Teleport(helper, 1060, 1000), helper, 9, 3)));

        Assert.DoesNotContain(To(s, 2, 1020), m => Is(m, InstanceCombatPoe2.StatsUpdateId, id));        // 40 cells
        var near = To(s, 3, 1021);                                                                      // 39
        Assert.Single(near, m => m.SequenceEqual(Stats(id, helper, 0)));
        Assert.Single(near, m => Is(m, InstanceBuffsPoe2.RemoveBuffId, id));
        Assert.False(s.IsIntangible(0));
        _ = s.DamageMonster(0, 100, 3.5).ToList();
        Assert.Equal(Life - 100, s.MonsterLife(0));

        var far = To(s, 4, 1019);
        Assert.Single(far, m => m.SequenceEqual(Stats(id, helper, 1)));
        Assert.Single(far, m => Is(m, InstanceBuffsPoe2.AddBuffId, id) && BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(15)) == 2535 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(17)) == 0);
        _ = s.DamageMonster(0, 100, 4.5).ToList();
        Assert.Equal(Life - 100, s.MonsterLife(0));
    }

    [Fact]
    public void Its_helper_goes_with_it_and_comes_back_with_it()
    {
        var (s, entry) = Enter(1030);
        uint id = s.MonsterId(0), helper = HelperOf(s, entry);
        var gone = To(s, 1, 3000);
        Assert.Contains(gone, m => Is(m, InstanceProtocolPoe2.RemoveObjectId, helper));
        Assert.DoesNotContain(s.Tick(1.5), m => Who(m) == helper);
        uint again = HelperOf(s, To(s, 2, 1000));

        _ = s.DamageMonsterQuietly(0, Life, 3).ToList();
        Assert.Equal(0, s.MonsterLife(0));
        var after = s.Tick(3.1).ToList();
        int leaves = after.FindIndex(m => m.SequenceEqual(InstanceSessionPoe2.LeavesTheWorld(again)));
        Assert.True(leaves >= 0 && Is(after[leaves + 1], InstanceProtocolPoe2.RemoveObjectId, again));
    }

    [Fact]
    public void One_out_of_sight_on_entering_has_no_helper_yet()
    {
        var (s, entry) = Enter(5000);
        Assert.DoesNotContain(entry, m => Kind(m) == InstanceProtocolPoe2.CreateObjectId && Who(m) != s.PlayerId);
        Assert.NotEqual(0u, HelperOf(s, To(s, 1, 4990)));
    }
}
