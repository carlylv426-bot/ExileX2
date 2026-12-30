namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// Diamora (SirenBoss) dives and comes up beside the player: her room places her in the middle of a pool closed to walking, 42 cells from the ring of ground
/// around it, and her attacks reach 12.
/// <para>From the client: her stance3 is the one under water (Idle hide_underwater_01, ChangeToStance1 emerge_01); the way into it has a clip from the stance
/// she is created in (dance_exit_01) and none from stance1; CTS1BossFightStart is her skill that leaves it. From guides: she fights beside the player on the ring,
/// dives and comes up where the player is, and goes to the middle for the petrifying gaze. OURS, as no client file found says how the game does it: when she
/// dives (from ground closed to walking always, else when the player is farther than <see cref="SirenFar"/> cells, at most every <see cref="SirenDivesEvery"/> s),
/// how long she stays under water, and that she comes up about <see cref="SirenBeside"/> cells from the player. Not made: the geysers that a dive leaves.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    public const string Siren = "Metadata/Monsters/SirenMonster/SirenBoss", SirenEmerges = "CTS1BossFightStart";
    internal const double SirenFar = 45, SirenDivesEvery = 12;
    internal const int SirenBeside = 10;
    const string UnderWater = "ChangeToStance3";
    const double UnderWaterSeconds = 0.5, SirenEmergeSeconds = 1.066, UnderBeforeSheMoves = 0.4;

    sealed class SirenDives { public double Next; }

    static BossMovePoe2 ComesAshore => BossMovePoe2.Custom(SirenEmerges, (b, cast) =>
    {
        double under = cast.Start + Math.Max(UnderWaterSeconds, b.KeySeconds(b.Index, UnderWater) ?? 0), emerges = b.KeySeconds(b.Index, "ChangeToStance1") ?? SirenEmergeSeconds;
        b.Keeps<SirenDives>().Next = under + SirenDivesEvery;
        var sent = b.BasicAction(b.Index, UnderWater, cast.Start, 0).ToList();
        b.Busy(under + emerges);
        b.Schedule(under, t =>
        {
            if (!b.MonsterAlive(b.Index)) return [];
            var place = AshoreBeside(b, t) ?? b.Cell(t);
            return [.. b.StandAt(place, t), .. b.Action(SirenEmerges, place, t, emerges)];
        });
        return sent;
    }, weight: 1000) with
    {
        Aim = BossAim.Self, StartsHere = true, OwnClock = true, Harmless = true, Unsent = true, ActionSeconds = UnderWaterSeconds + SirenEmergeSeconds,
        When = (b, now) => b.SkillData(SirenEmerges) is not null && b.Cell(now) is var at
            && (!b.Walkable(at.X, at.Y) || now >= b.Keeps<SirenDives>().Next && CellsApart(at, b.PlayerCell(now)) > SirenFar)
            && AshoreBeside(b, now) is not null,
    };

    static double CellsApart((int X, int Y) a, (int X, int Y) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    // Free ground with room for her beside the player, straight from the player's own cell; of the places as far off, the one nearest to her.
    static (int X, int Y)? AshoreBeside(BossContextPoe2 b, double now)
    {
        var (from, player) = (b.Cell(now), b.PlayerCell(now));
        foreach (int cells in (int[])[SirenBeside, SirenBeside - 2, SirenBeside + 2, SirenBeside - 4])
        {
            (int X, int Y)? best = null;
            for (int n = 0; n < 24; n++)
            {
                double angle = 2 * Math.PI * n / 24;
                (int X, int Y) c = (player.X + (int)Math.Round(cells * Math.Cos(angle)), player.Y + (int)Math.Round(cells * Math.Sin(angle)));
                if (!b.Walkable(c.X, c.Y) || !b.Walkable(c.X + 3, c.Y) || !b.Walkable(c.X - 3, c.Y) || !b.Walkable(c.X, c.Y + 3) || !b.Walkable(c.X, c.Y - 3)
                    || !b.StraightWay(player, c)) continue;
                if (best is not { } known || CellsApart(c, from) < CellsApart(known, from)) best = c;
            }
            if (best is not null) return best;
        }
        return null;
    }

    // Her script: the dive in every phase, and for a phase that begins under water (the gaze) she is in the middle again.
    static BossScriptPoe2 WithShore(BossScriptPoe2 script) => script with
    {
        Phases = [.. script.Phases.Select(p => p with
        {
            Moves = [ComesAshore, .. p.Moves],
            OnEnter = p is { UntargetableSeconds: > 0, OnEnter: { } parts } ? (b, now) =>
            {
                b.Schedule(now + UnderBeforeSheMoves, t => b.MonsterAlive(b.Index) ? b.StandAt(b.Spawn, t).ToList() : []);
                return parts(b, now);
            } : p.OnEnter,
        })],
    };
}
