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
}
