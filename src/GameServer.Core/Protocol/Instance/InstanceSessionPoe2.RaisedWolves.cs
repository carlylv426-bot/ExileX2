namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The wolves Beira raises ("Feed!"), as three summons on the official server show them message by message (28 and 29 Dec 2026, 1.0.1) and two more on film (27 Dec).
/// From each wolf ribbons fly to the wolf's head in her hand. Her wolves' type (WolfSummonedDead.ot) starts them itself with <c>raising</c> 1 and sends them to
/// <c>owner.GetBonePosition( 'wolf_head' )</c>: without an owner they flew away from her.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether a wolf she raises names her as its owner and itself as its target (env <c>Game_POE2_BEIRA_WISPS</c>, on unless "0": neither).</summary>
    public static bool WolvesNameHer { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_BEIRA_WISPS") != "0";

    // Before the k-th monster, one of her wolves, is created.
    internal void NamesHer(int k, uint her)
    {
        if (WolvesNameHer) _addObjects[k] = CurrentObject(k) with { Owner = her, Target = MonsterId(k) };
    }

    /// <summary>The Function of her wolves' type that sends the ribbons to the wolf's head in her hand, where it is now.</summary>
    public const string BeamFunction = "update_beam_position";

    /// <summary>A frame of the official server (seconds).</summary>
    public const double OfficialFrame = 1 / 30.0;

    // It is called for each wolf that is there in every server frame from the first wolf to the fifth, the frame it comes in counted too: 35 calls a summon.
    internal byte[] BeamGoesToHerHand(int k) => InstanceGealPoe2.CallFunction(MonsterId(k), BeamFunction);
}
