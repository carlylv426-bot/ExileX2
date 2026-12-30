using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The parts of the Rust King's attacks that the client draws only when the server names them, as the official server sent them (recorded, 28 Dec, 1.0.1:
/// two cascades, two armies, his death). The client plays the clip alone without them. Not here: the combo's ground rows (RustKingComboGT..., 2.65 s into its
/// clip) and what the hurricane lets go, which no recording reaches.
/// </summary>
public static class RustKingEffectsPoe2
{
    /// <summary>Env <c>Game_POE2_RUST_KING_EFFECTS</c>, on unless "0": his clips only, as before.</summary>
    public static bool Enabled { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_RUST_KING_EFFECTS") != "0";

    /// <summary>Where the beams to his soldiers begin, on him (model space, world units): 7.3 cells off his own in both armies, 141 degrees round to one side from
    /// where he had last been turned. From two whole cells, so a cell more or less.</summary>
    internal static readonly StrikePlace BeamStart = new(-50, 61);

    /// <summary>The beam to a soldier came with the next tick after the soldier (27 to 36 ms in 31 of 31).</summary>
    internal const double BeamAfter = 0.03;

    // The cascade's two rows and its blow, each with the event of the clip that sets it off, told at his own cell.
    static readonly (string Row, string Event, ClipEventPoe2 Told)[] Rows =
    [
        ("RustKingClawCascadeGTMedium", "gttrigger1", new(2, 0.35263f, 0xe354)),
        ("RustKingClawCascadeGTFar", "gttrigger2", new(2, 0.44912f, 0xe357)),
    ];
    static readonly ClipEventPoe2 Blow = new(2, 1.60526f, 0x9d2b, (-1.0585f, -225.246f, 0));

    /// <summary>
    /// The Claw Cascade: each of its two rows is told at its event, and its seven claws follow, one each 71 ms, on a strip 30 cells long before him (from 45 and from
    /// 70 cells on, 35 and 45 wide), then the blow at the clip's own event. The recorded cells are the rows' own with a stat scale of 1 (GeometryTrigger rows 359
    /// and 360 ask for a scale of the caster's stats, which is not decoded; he has none by these 28 cells). The hit stays the move's own.
    /// </summary>
    internal static void Cascade(BossContextPoe2 b, BossMoveCastPoe2 cast)
    {
        if (!Enabled) return;
        const string move = "RustKingClawCascadeEAA";
        double speed = b.Session.MonsterActionSpeed(b.Index, cast.Start) * b.Session.MonsterAttackSpeed(b.Index, effect: move), rate = speed > 0 ? speed : 1;
        var goesOn = b.Session.StillActs(b.Index, cast.Start);
        // The claws' cells have draws of their own: what is only drawn does not change what he does next.
        var cells = new Random(unchecked((int)Math.Round(cast.Start * 1000) * 397) ^ b.Index);
        foreach (var (row, name, told) in Rows)
        {
            if (b.SkillData(row)?.Trigger is not { HasPart: true } scaled || b.SkillData(scaled.Effect) is not { } claw || b.SkillEventSeconds(move, name) is not [var at, ..]) continue;
            var trigger = scaled with { StatScaled = false };
            if (!trigger.Supported) continue;
            b.Schedule(cast.Start + at / rate, t =>
            {
                if (!goesOn(t)) return [];
                var from = b.Cell(t);
                var to = cast.FacesNow ?? cast.At;
                var run = new GeometryTriggerRun(trigger, from, to, (to.X - from.X, to.Y - from.Y), cells);
                var sent = new List<byte[]> { b.PartAtEvent(row, told, from) };
                for (int w = 0; w < trigger.Waves; w++)
                {
                    var points = run.Wave(w, q => b.StraightWay(run.Origin, q));
                    if (w == 0) sent.AddRange(points.Select(p => b.RecordedPart(claw.Id, p)));
                    else b.Schedule(t + trigger.WaveSeconds(w), later => b.MonsterAlive(b.Index) ? [.. points.Select(p => b.RecordedPart(claw.Id, p))] : []);
                }
                return sent;
            });
        }
        if (b.SkillData("RustKingClawCascadeGA") is not null && b.SkillEventSeconds(move, "geotrigger") is [var falls, ..])
            b.Schedule(cast.Start + falls / rate, t => goesOn(t) ? [b.PartAtEvent("RustKingClawCascadeGA", Blow, b.Cell(t))] : []);
    }

    /// <summary>One soldier of his army: the summoning part at its point, the soldier, and a tick later his beam to it (none to a point that raised nobody, as recorded).</summary>
    internal static IEnumerable<byte[]> Raise(BossContextPoe2 b, BossMoveCastPoe2 cast, string part, string variety, (int X, int Y) point, double now, Func<IEnumerable<byte[]>> summon)
    {
        if (!Enabled || part != "RustKingBossSummonSkeleton" || b.SkillData("TBRustKingBeam") is null) return summon();
        var kept = b.Session.DormantOf(variety).ToHashSet();
        List<byte[]> sent = [b.RecordedPart(part, point), .. summon()];
        kept.ExceptWith(b.Session.DormantOf(variety));
        foreach (int soldier in kept)
            b.Schedule(now + BeamAfter, t =>
            {
                if (!b.MonsterAlive(b.Index) || !b.MonsterAlive(soldier)) return [];
                var from = b.Cell(t);
                var start = Poe2GeometryAttack.ContactCell(from, (cast.At.X - from.X, cast.At.Y - from.Y), (BeamStart.X, BeamStart.Y));
                return [b.RecordedPart("TBRustKingBeam", b.MonsterCell(soldier, t), b.Session.MonsterId(soldier), start)];
            });
        return sent;
    }
}
