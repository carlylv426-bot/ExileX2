namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// After a move inside an area (0x1dd: an exit, a checkpoint, a portal) the player cannot be damaged until her first act. Recorded on the official server (29 Dec 2026, 1.0.1)
/// at 15 of 16 such moves: behind the 0x1dd the buff grace_period (BuffDefinitions 6, without a picture) and fourteen stats at 1; about 0.05 s after her first movement key, click
/// to walk or skill the buff goes and they are 0 again. The seconds the buff names (mostly 10, to the caravan 5) do not end it: one of 5 s stayed for 27.8 s, until she moved.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether she is protected (env <c>Game_POE2_MOVE_PROTECTION</c>, on unless "0").</summary>
    public static bool ProtectsTheMoved { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_MOVE_PROTECTION") != "0";

    private const ushort GracePeriodRow = 6;
    private const uint MovedCause = 0xfffffffe;

    // in_grace_period is 7579; as recorded, in the message's order.
    internal static readonly uint[] GraceStats = [136, 869, 1188, 1292, 1667, 1668, 2859, 5959, 6351, 6352, 7579, 10011, 17417, 17885];

    private ushort? _graceBuff;
    private bool _actedInGrace;

    /// <summary>Whether a move inside the area still protects her.</summary>
    internal bool ProtectedByMove => _graceBuff is not null;

    /// <summary>Protects her until her first act; the messages go directly behind the move's 0x1dd. <paramref name="seconds"/>: what the buff says.</summary>
    internal IEnumerable<byte[]> ProtectMoved(double now, float seconds = 10)
    {
        if (!ProtectsTheMoved) return [];
        var sent = new List<byte[]>();
        if (_graceBuff is { } old) sent.Add(InFrame(InstanceBuffsPoe2.RemoveBuff(PlayerId, old), MovedCause, 0));
        ushort instance = NextBuffInstance(PlayerId);
        (_graceBuff, _actedInGrace) = (instance, false);
        sent.Add(InFrame(InstanceBuffsPoe2.AddBuff(PlayerId, instance, GracePeriodRow, seconds: seconds), MovedCause, 0));
        sent.Add(InFrame(GraceStatsAre(1), MovedCause, 0));
        return sent;
    }

    private byte[] GraceStatsAre(int value) => InstanceCombatPoe2.StatsUpdate(PlayerId, [.. GraceStats.Select(s => (s, value))]);

    private IEnumerable<byte[]> MoveProtectionTick()
    {
        if (_graceBuff is not { } instance || !(_actedInGrace || Walk.Walking)) return [];
        _graceBuff = null;
        return [InstanceBuffsPoe2.RemoveBuff(PlayerId, instance), GraceStatsAre(0)];
    }
}
