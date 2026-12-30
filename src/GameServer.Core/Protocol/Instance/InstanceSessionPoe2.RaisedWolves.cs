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

    /// <summary>Whether a wolf she raises rises in its creation (env <c>Game_POE2_BEIRA_WOLVES_RISE</c>, on unless "0": created buried, then told its state and ordered to rise).</summary>
    public static bool WolvesRiseInCreation { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_BEIRA_WOLVES_RISE") != "0";

    /// <summary>Whether the k-th monster, one of her wolves, comes so.</summary>
    internal bool WolfRises(int k) => WolvesRiseInCreation && BossBasicActions && _monsters[k].VarietyId == Act1BossScripts.BeiraWolf
        && BossBasicActionsPoe2.Declares(_monsters[k].VarietyId, "ChangeToStance4") && BossBasicActionsPoe2.SkillId("ChangeToStance4") is not null;

    // What it is created with, at a cell: its beam, and its rise as it begins. (The client finds the clip itself.)
    internal ActingPoe2 WolfRising(int k, (int X, int Y) cell)
    {
        SetMonsterState(k, "raising", 1);
        return new(BossBasicActionsPoe2.SkillId("ChangeToStance4")!.Value, NextActionSequence(MonsterId(k)), MonsterId(k), cell.X, cell.Y, ActingPoe2.BeginsFlags, 0) { Begins = true };
    }

    // It has come so: busy until it has risen, then in stance 4.
    internal void WolfRisesFor(BossContextPoe2 b, int k, double now, double seconds)
    {
        BossBusy(k, now + seconds);
        NoteStance(k, "ChangeToStance4");
        b.Schedule(now + seconds, _ => MonsterAliveInWorld(k) ? TellStance(k, 4) : []);
    }
}
