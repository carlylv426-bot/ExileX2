namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// A new character lies on the Riverbank until her first act. Recorded on the official server (28 Dec, 1.0.1, one new character): she is
/// created with the Player's flag (<see cref="PlayerObjectPoe2.WashedUp"/>), on which the client asks "Select a movement type"; its choice
/// comes as an ordinary move (0x1a5 0x20002909), answered within 65 ms by the action WashedUp, 6.2 s long. The quest flags WashedUp and
/// G1_1AudioStandUp (her line) come together 2.0 s into it, an empty Player update at its end.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether a new character lies there (env <c>Game_POE2_WASHED_UP</c>, on unless "0").</summary>
    public static bool WashedUpArrival { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_WASHED_UP") != "0";

    /// <summary>ActionTypes row 541, WashedUp (HASH16 47065; Character.ot's basic_action): the client starts it itself, by this number, when an
    /// act is refused because she lies (0x1420f6c80).</summary>
    public const uint WashedUpSkill = ActorSkillsPoe2.BasicActionFlag | 47065;

    /// <summary>The length of the action, as the official client played it for the Ranger: the clip getup of washed_up_base.atl, which all six character
    /// ACTs name for their stance WashedUp.</summary>
    public const double WashedUpSeconds = 6.2;

    private double? _standsUpAt;            // when she will stand, null when she is not getting up
    private byte[]? _walkAfterStandUp;      // the last direction key sent meanwhile

    // New: no other area entered and nothing learnt yet. A save from before the flag was kept has either.
    private bool LiesWashedUp => WashedUpArrival && _area?.Id == "G1_1" && _standsUpAt is null && _quests.FlagRow(WashedUp) is not null
        && !_questFlags.Contains(WashedUp) && _player.Experience == 0
        && !_questFlags.Any(f => f.StartsWith("Visited-", StringComparison.Ordinal) && f != "Visited-G1_1");

    // Null: the message is not for one who lies or gets up.
    private IReadOnlyList<byte[]>? WashedUpInput(ReadOnlySpan<byte> message, double now)
    {
        bool rises = _standsUpAt is not null;
        if (!rises && !LiesWashedUp) return null;
        var walk = InstanceMovementPoe2.ReadDirectionMove(message, out _);
        if (walk is null && InstanceSkillsPoe2.ReadUseSkill(message, out _) is null) return null;
        if (walk is not null) _walkAfterStandUp = message.ToArray();
        if (rises) return [];
        _standsUpAt = now + WashedUpSeconds;
        DelayFlags([(WashedUp, StandUpSeconds), (StandUpFlag, StandUpSeconds)], now);
        return [InstanceSkillsPoe2.ActionStarted(PlayerId, _player.GridX, _player.GridY, _player.GridX, _player.GridY, WashedUpSkill, 0)];
    }

    private IReadOnlyList<byte[]> StandUpTick(double now)
    {
        if (_standsUpAt is not { } at || _pausedAt is not null || now < at) return [];
        _standsUpAt = null;
        var update = InstanceProgressionPoe2.ComponentUpdate(PlayerId, InstanceProgressionPoe2.PlayerComponent, [0, 0]);
        if (_walkAfterStandUp is not { } walk) return [update];
        _walkAfterStandUp = null;
        return [update, .. HandleInput(walk, now)];
    }
}
