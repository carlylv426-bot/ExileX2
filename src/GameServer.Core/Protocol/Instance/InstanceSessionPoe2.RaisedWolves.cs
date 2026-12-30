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
        _addObjects[k] = CurrentObject(k) with { PlainStates = true };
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

    /// <summary>Whether her revive wave is told with its event and its own object (env <c>Game_POE2_BEIRA_REVIVE_WAVE</c>, on unless "0": the part alone, without its event).</summary>
    public static bool ReviveWaveAsRecorded { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_BEIRA_REVIVE_WAVE") != "0";

    // MiscAnimated CarrionCroneReviveWave, and how long its object stays.
    private const string ReviveWaveArt = "Metadata/Effects/Spells/monsters_effects/Act1_FOUR/CarrionCrone/magic_wave.ao";
    private const double ReviveWaveSeconds = 2;

    // Her raise_freeze_01's event revive_wave, as the message names it.
    private static readonly ClipEventPoe2 ReviveWaveEvent = new(0x1d, 3.6342299f, 0xbaad);

    // The i-th monster is she: the part, set off by the event and aimed at herself, and the wave.
    internal byte[][] ReviveWave(int i, string effect, (int X, int Y) at, double now) =>
    [
        InstanceSkillsPoe2.TriggeredAtEvent(MonsterId(i), BossSkillId(i, effect), NextActionSequence(MonsterId(i)), ReviveWaveEvent, at.X, at.Y, MonsterId(i)),
        ShowEffect(ReviveWaveArt, at, now, ReviveWaveSeconds),
    ];

    /// <summary>Whether her wolves revive as her wave reaches them (env <c>Game_POE2_BEIRA_REVIVE_BY_DISTANCE</c>, on unless "0": all of them with it).</summary>
    public static bool WolvesReviveByDistance { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_BEIRA_REVIVE_BY_DISTANCE") != "0";

    /// <summary>How long after the wave a wolf so many cells from her begins to revive. Recorded for fifteen wolves 30 to 70 cells from her: 0.04 to 0.17 s. Ours: the line through them.</summary>
    public static double ReviveDelay(double cells) => WolvesReviveByDistance ? Math.Max(OfficialFrame, (cells - 20) / 300) : 0;

    // It revives, told as recorded: aimed at itself, with a number of its own, begun in the same frame; stance 2 as it ends.
    internal IEnumerable<byte[]> WolfRevives(BossContextPoe2 b, int k, double now, double seconds)
    {
        if (!WolvesReviveByDistance) return PlayBasicAction(k, "ChangeToStance2", now, seconds);
        if (!BossBasicActions || !BossBasicActionsPoe2.Declares(_monsters[k].VarietyId, "ChangeToStance2") || BossBasicActionsPoe2.SkillId("ChangeToStance2") is not { } skill) return [];
        var at = MonsterCell(k, now);
        BossBusy(k, now + seconds);
        NoteStance(k, "ChangeToStance2");
        b.Schedule(now + seconds, _ => MonsterAliveInWorld(k) ? TellStance(k, 2) : []);
        return ToldAsRecorded(k, at, at, skill, MonsterId(k), NextOrderNumber(MonsterId(k)), ActingPoe2.RiseFlags);
    }
}
