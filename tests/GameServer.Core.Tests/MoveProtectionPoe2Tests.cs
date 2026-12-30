using System.Reflection;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.Tests;

/// <summary>A move inside an area protects the player until her first act (InstanceSessionPoe2.MoveProtection.cs).</summary>
[Collection(SharedState.Name)]
public class MoveProtectionPoe2Tests : SharedState
{
    // 20261229-201458, 580.85 s in the area: from the buff's row on (row, source, source skill, 0, flags, 5 s, no list).
    const string Buff = "00060000000000000000000240A0000000000000", Header = "FFFFFFFE000000";

    static InstanceSessionPoe2 Entered()
    {
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 1000));
        session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        session.Tick(1);
        return session;
    }

    static ushort Kind(byte[] m) => (ushort)(m[0] << 8 | m[1]);
    static readonly ushort Added = InstanceBuffsPoe2.AddBuffId, Removed = InstanceBuffsPoe2.RemoveBuffId;
    static bool Grace(byte[] m) => m.Length > 16 && Kind(m) == Added && m[15] == 0 && m[16] == 6;

    static byte[] Stats(int value) => InstanceCombatPoe2.StatsUpdate(InstanceSessionPoe2.DefaultPlayerId, [.. InstanceSessionPoe2.GraceStats.Select(s => (s, value))]);

    /// <summary>The messages without the protection that follows a move, and without its end (tests of the move itself).</summary>
    internal static byte[][] Without(IEnumerable<byte[]> sent) => [.. sent.Where(m => !Grace(m) && !(m[0] == 0x01 && m[1] == 0xec)
        && !(m.Length > 13 && (m[13..].SequenceEqual(Stats(1)[13..]) || m[13..].SequenceEqual(Stats(0)[13..]))))];

    /// <summary>The player has acted since her move: the next tick ends the protection (tests in which she is to be hurt afterwards).</summary>
    internal static void Acts(InstanceSessionPoe2 session) => WornStats.Set(session, "_actedInGrace", true);

    [Fact]
    public void The_move_gives_the_recorded_buff_and_stats()
    {
        var session = Entered();
        Assert.False(session.CannotBeDamaged);
        var sent = session.ProtectMoved(2, 5).ToList();
        Assert.Equal(2, sent.Count);
        Assert.Equal(Buff, Convert.ToHexString(sent[0])[30..]);
        Assert.Equal(Header, Convert.ToHexString(sent[0])[12..26]);
        Assert.Equal(Stats(1)[13..], sent[1][13..]);
        Assert.True(session.CannotBeDamaged);
    }

    [Fact]
    public void It_stays_past_its_seconds_and_goes_with_her_first_act()
    {
        var session = Entered();
        byte[] given = session.ProtectMoved(2, 5).First();
        for (double t = 2; t < 30; t += 0.1) Assert.DoesNotContain(session.Tick(t), m => Kind(m) == Removed && m[13..15].SequenceEqual(given[13..15]));
        Assert.True(session.CannotBeDamaged);
        session.Handle(Convert.FromHexString("006300BF4C00000000"), 30);
        var sent = session.Tick(30.033);
        Assert.Contains(sent, m => Kind(m) == Removed && m[13..15].SequenceEqual(given[13..15]));
        Assert.Contains(sent, m => m.SequenceEqual(Stats(0)));
        Assert.False(session.CannotBeDamaged);
    }

    [Fact]
    public void A_way_inside_the_area_gives_it_right_behind_the_move()
    {
        List<byte[]> Taken() => [.. (IReadOnlyList<byte[]>)typeof(InstanceSessionPoe2).GetMethod("TakeInAreaTransition", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Entered(), [(230, 230), 2.0, true])!];
        var sent = Taken();
        int moved = sent.FindIndex(m => Kind(m) == InstanceMovementPoe2.TeleportId);
        Assert.True(moved >= 0 && Grace(sent[moved + 1]));
        InstanceSessionPoe2.ProtectsTheMoved = false;
        try { Assert.DoesNotContain(Taken(), Grace); }
        finally { InstanceSessionPoe2.ProtectsTheMoved = true; }
    }
}
