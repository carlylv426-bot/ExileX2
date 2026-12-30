using System.Buffers.Binary;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Xunit;

namespace GameServer.Core.Tests;

/// <summary>What the client must not get, after its crashes in a walk without a goal (1.0.1, 0x14220c533): a walk that ends in the call that began it (Game_POE2_UNBEGUN_WALKS), and an
/// object that is created walking.</summary>
[Collection(SharedState.Name)]
public sealed class UnbegunWalksPoe2Tests : IDisposable
{
    readonly bool _on = InstanceSessionPoe2.UnbegunWalksLeftOut;
    public UnbegunWalksPoe2Tests() => InstanceSessionPoe2.UnbegunWalksLeftOut = true;
    public void Dispose() => InstanceSessionPoe2.UnbegunWalksLeftOut = _on;

    const uint Her = 0x1000, A = 0x1102, B = 0x1103;
    static byte[] Walk(uint who, int dx = -76, int dy = -76) => InstanceMovementPoe2.DirectionMoveEcho(who, dx, dy, 976, 2768);
    static byte[] Stop(uint who) => InstanceMovementPoe2.DirectionMoveEcho(who, 0, 0, 976, 2768);
    static byte[] GetsUp(uint who) => BossBasicActionsPoe2.Message(who, (976, 2768), "ChangeToStance1")!;

    // A session that stands in the world and sends `made` in its next tick.
    static List<byte[]> Leaves(params byte[][] made)
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 1000, GridY: 1000, Life: 58), random: new Random(1));
        s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        s.Tick(1);
        s.Schedule(1.01, _ => made);
        List<byte[]> sent = [];
        for (double t = 1.02; t < 1.2; t += 0.02) sent.AddRange(s.Tick(t).Where(m => made.Contains(m)));
        return sent;
    }

    // The crash frame of 29 Dec 2026, 23:33:12.996: 0x1102 and 0x1103 walk, then each stops and gets up.
    [Fact]
    public void A_walk_that_ends_in_the_tick_that_began_it_is_not_told()
    {
        byte[] wa = Walk(A), wb = Walk(B, 55, 85), sa = Stop(A), ua = GetsUp(A), sb = Stop(B), ub = GetsUp(B);
        Assert.Equal([sa, ua, sb, ub], Leaves(wa, wb, sa, ua, sb, ub));
        InstanceSessionPoe2.UnbegunWalksLeftOut = false;
        Assert.Equal([wa, wb, sa, ua, sb, ub], Leaves(wa, wb, sa, ua, sb, ub));
    }

    [Fact]
    public void Every_other_walk_is_told()
    {
        byte[] first = Walk(A), stop = Stop(A), next = Walk(A, 10, 0), other = Walk(B), hers = Walk(Her), herStop = Stop(Her);
        Assert.Equal([stop, next], Leaves(stop, next));                         // it stops and goes on
        Assert.Equal([stop, next], Leaves(first, stop, next));                  // only what the stop ended is left out
        Assert.Equal([other, stop], Leaves(other, stop));                       // another's stop ends no walk
        Assert.Equal([hers, herStop], Leaves(hers, herStop));                   // the player's own
    }

    // The third flag byte of the Actor's creation data: 0x02 says that the object walks, and a goal would have to follow (1.0.1: 0x1425455a2). No creation says so.
    [Fact]
    public void No_object_is_created_walking()
    {
        var plain = new MonsterObjectPoe2(10, 10, 100, MonsterObjectPoe2.BaseComponents);
        uint rise = BossBasicActionsPoe2.SkillId("Emerge")!.Value;
        var under = new ActingPoe2(rise, 1, A, 10, 10, ActingPoe2.RiseFlags, ActingPoe2.EmergeRow, EmergeDelay: 0);
        foreach (byte stance in new byte[] { 0, 2 })
        {
            byte[] none = (plain with { Stance = stance }).Blob();
            byte[] runs = (plain with { Stance = stance, Acting = under }).Blob(), begins = (plain with { Stance = stance, Acting = under with { Begins = true } }).Blob();
            int at = Enumerable.Range(0, none.Length).First(k => none[k] != runs[k]);       // the byte that says it acts
            Assert.Equal((0, 0x10, 0x08), (none[at], runs[at], begins[at]));
        }
    }
}
