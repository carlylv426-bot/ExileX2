using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// What the fights of the Act 5 bosses have beside their data's moves (<see cref="LateScript"/>), for the campaign's boss and its map copy, which
/// has the same skills: Odyg / Raynor, Ursea / Margot, the Vermin Lord / the Rabid King by their own rules, the others by the blows of
/// <see cref="Blows"/>. PORTING-POE2.md, "Act 5, boss by boss", says of
/// each value whether it is read in the client's files, told by a guide (web) or ours.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>The script of a late boss with what its own fight adds; the script itself for every other boss.</summary>
    public static BossScriptPoe2 Act5(Poe2BossesLate.Boss b, BossScriptPoe2 script) => CampaignName(b.Id) switch
    {
        "HarbourGuardBoss" => Odyg(b, script),
        "MidwifeBoss" => Ursea(b, InStance3(b, script)),
        "RatKing" => VerminLord(b, script),
        "LumeriusBoss" => Lumerius(b, WithBlows(b, InStance3(b, script))),
        _ => WithBlows(b, InStance3(b, script)),
    };

    /// <summary>A blow of a move: the clip's event that sets it off and the skill it strikes with. The times, places, shapes and damages are the
    /// client's; that the event belongs to the skill is inferred from the two names (as <see cref="BossPartPoe2"/>).</summary>
    /// <param name="Aim">The event that puts down what the blow comes from (a beam, a slab, smoke); without one it is aimed as it goes off.</param>
    /// <param name="Gap">A thing that sweeps along hits at most once in so many seconds (ours; the client's rule is not known).</param>
    /// <param name="Besides">The move's own hit stays.</param>
    /// <param name="Drawn">The art of the blow is the part's own, not the clip's (<see cref="BossPartPoe2.Drawn"/>).</param>
    internal sealed record ActBlow(string Move, string Event, string Part, string? Stance = null, string? Aim = null, double Gap = 0, bool Besides = false, bool Drawn = false);

    internal static readonly IReadOnlyList<ActBlow> Blows =
    [
        // Caelus: the fire sword comes down twice, the second time wider.
        new("EASImperialGraveyardKnightFireSwordSlam", "fire_slam_01", "GAImperialGraveyardKnightFireSwordSlam1"),
        new("EASImperialGraveyardKnightFireSwordSlam", "fire_slam_02", "GAImperialGraveyardKnightFireSwordSlam2"),
        // The Profane Colossus: five strikes, each harder than the one before.
        new("EAAFountainStatueBossCombo", "combo_hit_1", "GAFountainStatueBossComboHit1"),
        new("EAAFountainStatueBossCombo", "combo_hit_2", "GAFountainStatueBossComboHit2"),
        new("EAAFountainStatueBossCombo", "combo_hit_3", "GAFountainStatueBossComboHit3"),
        new("EAAFountainStatueBossCombo", "combo_hit_4", "GAFountainStatueBossComboHit4"),
        new("EAAFountainStatueBossCombo", "combo_hit_5", "GAFountainStatueBossComboHit5"),
        // Phanos: one claw, then the other; the slab he raises before him bursts three seconds later.
        new("EAAFallenGodLacerate", "right", "GAFallenGodLacerateRight"), new("EAAFallenGodLacerate", "left", "GAFallenGodLacerateLeft"),
        new("EDSFallenGodBossGigaSlam", "slam_explode", "GSFallenGodBossBeamSlam", Aim: "spawn_slam"),
        // Paulius lands and strikes once more.
        new("EASPauliusLeapSlam", "slam1", "GAPauliusLeapSlam"), new("EASPauliusLeapSlam", "slam2", "GAPauliusLeapSlam2"),
        // Siro: the slam, three seconds later the blast out of both arms at once (who stands in both cones is hit once).
        new("GemlingBossGemBlastCombo", "slam", "GAGemlingBossGemBlastSlam"), new("GemlingBossGemBlastCombo", "blast", "GSGemlingBossGemBlast", Gap: 0.5),
        // Armando: the smoke goes off at the snap of his fingers, where he had blown it; the flame point ends in a vortex round him.
        new("EASDwarvenPipeBossForward", "snap", "GSDwarvenPipeBossSmokeExplosion", Aim: "smoke"),
        new("EASDwarvenPipeBossLeft", "snap", "GSDwarvenPipeBossSmokeExplosion", Aim: "smoke"),
        new("EASDwarvenPipeBossRight", "snap", "GSDwarvenPipeBossSmokeExplosion", Aim: "smoke"),
        new("GSDwarvenPipeBossFlamePoint", "vortex", "GSDwarvenPipeBossFlamePointVortex", Besides: true),
        // Thrax: the ball strikes where it is on its chain, thrown out and back or swung round him.
        new("EASCyclopsBossBallThrow", "ballsmash", "GACyclopsBossBallSmack", Gap: 1),
        new("EASCyclopsBossBallSpin", "ballsmashred", "GACyclopsBossBallSmackRedFlash", Gap: 1),
        // Nero: the staff comes down before the lasers.
        new("EASTwilightOrderHighPriestLasers", "slam", "GAHighPriestLasersStaffSlam"),
        new("EASTwilightOrderHighPriestDemonLasers", "slam", "GAHighPriestLasersStaffSlamCorrupted"),
        // Lumerius on the ground, and in the air (his .act's stance3).
        new("EAALumeriusBossDunkSlam", "dunk_slam", "GALumeriusBossDunkSlamImpact"),
        // Three rings round her, one within the other down to the middle, 1.5 s after the clip's one event for them (that all three start with it is inferred).
        new("EAALumeriusBossInwardsDonutSlam", "spawn_rings", "GALumeriusBossInwardDonut1", Drawn: true),
        new("EAALumeriusBossInwardsDonutSlam", "spawn_rings", "GALumeriusBossInwardDonut2", Drawn: true),
        new("EAALumeriusBossInwardsDonutSlam", "spawn_rings", "GALumeriusBossInwardDonut3", Drawn: true),
        new("MAASLumeriusBossBackSwingRight", "slam_cascade", "GALumeriusBossMeleeSlamCascade", Besides: true),
        new("EAALumeriusBossP2HoverSlam", "stomp_impact", "GALumeriusBossP2HoverSlamStompImpact", "stance3"),
        new("EAALumeriusBossP2HoverSlam", "descry_impact", "GALumeriusBossP2HoverSlamDescryImpact", "stance3"),
        new("EAALumeriusBossP2HoverSlam", "descry_blast", "GALumeriusBossP2HoverSlamDescryRectBlast", "stance3"),
        new("EASLumeriusBossP2LaserBeam", "laser_pulse_1", "GSLumeriusBossP2LaserBeamImpact1", "stance3", "create_laser"),
        new("EASLumeriusBossP2LaserBeam", "laser_pulse_2", "GSLumeriusBossP2LaserBeamImpact2", "stance3", "create_laser"),
        new("EASLumeriusBossP2LaserBeam", "laser_pulse_3", "GSLumeriusBossP2LaserBeamImpact3", "stance3", "create_laser"),
        new("EASLumeriusBossP2CombinedBeamNuke", "shoot_beam", "GSLumeriusBossP2CombinedBeamNukeImpact", "stance3"),
        new("EASLumeriusBossP2DescryClap", "clap", "GALumeriusBossP2DescryClapImpactCenter", "stance3", "spawn_clappers"),
        // The Arbiter of Divinity on his feet (his spear combo's clip is another while he still lies there): three cuts and a stab between the first two.
        // Open: which of ...Slam1 and ...Slam2 the event final_slam sets off, the bolts and the beams.
        new("EAAAoDP1_ExtendoSpearCombo", "lacerate1", "GAAoDP1_ExtendoSpearComboLacerate1", Drawn: true), new("EAAAoDP1_ExtendoSpearCombo", "dash_stab", "GAAoDP1_ExtendoSpearComboDashStab", Drawn: true),
        new("EAAAoDP1_ExtendoSpearCombo", "lacerate2", "GAAoDP1_ExtendoSpearComboLacerate2", Drawn: true), new("EAAAoDP1_ExtendoSpearCombo", "lacerate3", "GAAoDP1_ExtendoSpearComboLacerate3", Drawn: true),
        // Jamanra in the maps: his beam ends in its blast, as in the act (RisenKingBeam).
        new("TBPerennialKingBall", "contact", "GSPerennialKingCorruptionBallExplode", Drawn: true),
    ];

    static BossScriptPoe2 WithBlows(Poe2BossesLate.Boss b, BossScriptPoe2 script)
    {
        if (b.Skills is not { } skills || !Blows.Any(x => skills.Any(s => s.Effect == x.Move))) return script;
        var all = Poe2BossesLate.Moves(b);
        return EachMove(script, m =>
        {
            var blows = Blows.Where(x => x.Move == m.Effect).ToList();
            var parts = blows.Select(x => PartAt(b, x.Move, x.Stance, x.Event, x.Part) is not { } part || all.All(s => s.Effect != x.Part) ? null : part with
            {
                GapSeconds = x.Gap,
                Drawn = x.Drawn,
                Aimed = x.Aim is { } made && PartAt(b, x.Move, x.Stance, made, x.Part) is { } down ? (down.Seconds![0], down.Places![0]) : null,
                Damage = ctx => PartHit(ctx, b, all.First(s => s.Effect == x.Part)),
            }).OfType<BossPartPoe2>().ToList();
            return parts.Count == 0 ? m : m.Striking(blows[0].Besides, parts);
        });
    }

    // What a part deals: a spell its own damage at the boss's level, an attack the boss's hit times the part's own multipliers.
    static (int Min, int Max)? PartHit(BossContextPoe2 ctx, Poe2BossesLate.Boss b, Poe2BossesLate.Move part) => part.IsSpell
        ? ctx.Level >= 1 && ctx.Level <= LateLevels.Value.Count ? Poe2BossesLate.SpellHit(part, b, LateLevels.Value[ctx.Level - 1], ctx.Hit) : null
        : (Math.Max(1, (int)Math.Round(ctx.Hit.Min * part.AttackMore)), Math.Max(1, (int)Math.Round(ctx.Hit.Max * part.AttackMore)));

    // After a change to stance3 the client plays that stance's clips, and animation-clips.json has the creation stance's: a move whose key has a clip
    // there lasts as long as that and lands at its contact (without one in the middle, as the moves without a known contact: ours).
    static BossScriptPoe2 InStance3(Poe2BossesLate.Boss b, BossScriptPoe2 script)
    {
        if (Poe2BossesLate.PhasesOf(b).FirstOrDefault(p => p.Change?.Key == "ChangeToStance3") is not { } stage) return script;
        return script with
        {
            Phases = [.. script.Phases.Select(p => p.EnterBelow > stage.EnterBelow ? p : p with { Moves = [.. p.Moves.Select(m =>
                b.Skills?.FirstOrDefault(s => s.Effect == m.Effect)?.ClipIn("stance3") is not { } clip ? m : m with
                {
                    OwnClock = true, ActionSeconds = clip.Ms / 1000.0,
                    DelaySeconds = (clip.Events?.GetValueOrDefault("contact") is [var at, ..] && at > 0 ? at : clip.Ms / 2) / 1000.0,
                })] })],
        };
    }

    static string CampaignName(string id)
    {
        string tail = id[(id.LastIndexOf('/') + 1)..];
        int map = tail.IndexOf("MAP", StringComparison.OrdinalIgnoreCase);
        return map > 0 ? tail[..map].TrimEnd('_') : tail.TrimEnd('_');
    }

    static BossScriptPoe2 EachMove(BossScriptPoe2 script, Func<BossMovePoe2, BossMovePoe2> change) =>
        script with { Phases = [.. script.Phases.Select(p => p with { Moves = [.. p.Moves.Select(change)] })] };

    // A part at every time its event has in the clip the skill plays in a stance, each at its place on the model.
    static BossPartPoe2? PartAt(Poe2BossesLate.Boss b, string move, string? stance, string name, string part)
    {
        if (b.Skills?.FirstOrDefault(s => s.Effect == move)?.ClipIn(stance) is not { Events: { } events } clip || !events.TryGetValue(name, out var times)) return null;
        float[][]? at = clip.At?.GetValueOrDefault(name);
        return new(part, name)
        {
            Seconds = [.. times.Select(t => t / 1000.0)],
            Places = [.. times.Select((_, n) => at is not null && n < at.Length && at[n].Length > 1 ? new StrikePlace(at[n][0], at[n][1]) : (StrikePlace?)null)],
        };
    }

    // The damage over time of a skill's stat set, a second and by type, as every unique monster's (FireWakePerSecond).
    static List<(Poe2DamageType Type, double PerSecond)> DotOf(Poe2BossesLate.Boss b, string effect, int level) =>
        [.. (b.Skills?.FirstOrDefault(s => s.Effect == effect)?.Sets.FirstOrDefault(s => s.DotPerMinute is not null) is { } set ? Poe2BossesLate.SpellDamage(set, level) : [])
            .Where(d => d.PerSecond > 0 && Enum.TryParse<Poe2DamageType>(d.Type, ignoreCase: true, out _))
            .Select(d => (Enum.Parse<Poe2DamageType>(d.Type, ignoreCase: true), d.PerSecond * Act1BossScripts.UniqueDamage * Poe2Bosses.DamageScale))];

    // Lays the ground of one of the boss's skills (its art, its duration and its damage from its stats) now.
    static IEnumerable<byte[]> LayGround(BossContextPoe2 b, Poe2BossesLate.Boss record, string effect, (int X, int Y) at, double radiusCells, double now, int limit = 8)
    {
        if (!b.Session.GroundEffectsEnabled || b.SkillData(effect) is not { } skill || Poe2GroundEffects.FromStats(skill.Stats) is not { } art) return [];
        return b.Session.AddGround(new GroundSpecPoe2(art.Type, art.Variation, at, radiusCells, skill.Stat("base_skill_effect_duration", BossGroundMs) / 1000.0,
            Hostile: true, Dot: DotOf(record, effect, b.Level), Key: $"boss:{b.Index}:{effect}", Limit: limit), now).ToList();
    }

    // ---- Odyg, the Watch Sergeant (G5_1) --------------------------------------------------------------------------------

    // His flame wave first (web: breach.gg, poexile.com). His charge leaves burning ground on its way (the skill CGE...ChargeBurningGround;
    // web: four guides) and ends in a stomp and a bash (charge_end's second step and its charge_bash; the order is the web's too).
    static BossScriptPoe2 Odyg(Poe2BossesLate.Boss b, BossScriptPoe2 script) => EachMove(script, m => m.Effect == "TCHarborBossCharge"
        ? m with { Use = (ctx, cast) => ChargeWay(ctx, cast, b) } : m) with { Opens = "EASHarborBossFlamewall" };

    static IEnumerable<byte[]> ChargeWay(BossContextPoe2 b, BossMoveCastPoe2 cast, Poe2BossesLate.Boss record)
    {
        const string ground = "CGEHarborBossChargeBurningGround", stomp = "GAHarborBossChargeStomp", bash = "GAHarborBossChargeBash";
        double radius = AreaCells(BossGroundRadiusUnits) * Math.Max(0.1, 1 + (b.SkillData(ground)?.Stat("active_skill_area_of_effect_radius_+%_final") ?? 0) / 100.0);
        (int X, int Y)? last = null;
        var way = (X: (double)(cast.At.X - cast.From.X), Y: (double)(cast.At.Y - cast.From.Y));
        double length = Math.Max(1, Math.Sqrt(way.X * way.X + way.Y * way.Y)), rate = b.Session.MonsterActionSpeed(b.Index, cast.Start) * b.Session.MonsterAttackSpeed(b.Index, effect: cast.Move.Effect);
        Look(cast.Start);
        return [];

        void Look(double at) => b.Schedule(at, t =>
        {
            if (b.Charge is not { } charge || !b.MonsterAlive(b.Index)) return [];
            var cell = b.Cell(t);
            if (charge.Ending)
            {
                Blow(stomp, b.KeyEventSeconds("ChargeEnd", "fire_foot") is [var foot, ..] ? foot : 0, t);
                Blow(bash, b.KeyEventSeconds("ChargeEnd", "charge_bash") is [var hit, ..] ? hit : 0, t);
                return Lay(cell, t);
            }
            Look(t + 0.05);
            // One circle beside the next (ours: the data has a circle's size and its time, not how many).
            return charge.Began && (last is not { } l || Math.Sqrt(Math.Pow(cell.X - l.X, 2) + Math.Pow(cell.Y - l.Y, 2)) >= radius) ? Lay(cell, t) : [];
        });

        IEnumerable<byte[]> Lay((int X, int Y) cell, double t) { last = cell; return LayGround(b, record, ground, cell, radius, t); }

        void Blow(string part, double after, double t)
        {
            if (b.SkillData(part) is not { } skill) return;
            double more = 1 + skill.Multiplier / 10000.0;
            var damage = (Math.Max(1, (int)Math.Round(b.Hit.Min * more)), Math.Max(1, (int)Math.Round(b.Hit.Max * more)));
            var goesOn = b.Session.StillActs(b.Index, cast.Start);
            b.Schedule(t + after / (rate > 0 ? rate : 1), now =>
            {
                var from = b.Cell(now);
                // (The stomp starts at its action's target: his foot.)
                double ahead = skill.GeometryShape is { Data.Origin: 4 } ? 0 : 10;
                if (goesOn(now)) b.HitGeometry(skill, from, ((int)Math.Round(from.X + way.X / length * ahead), (int)Math.Round(from.Y + way.Y / length * ahead)), damage, now);
                return [];
            });
        }
    }

    // ---- Ursea, Matron of the Slumborn (G5_2) ---------------------------------------------------------------------------

    public const string Unwanted = "Metadata/Monsters/MidWifeandBaby/Baby/BabyBoss__";

    // Three cuts of the scissors and eight of the two blades, each with its own skill at its own event (2h_combo_01's scissor_combo_chop1 to 3,
    // dualwield_combo_01's dualwield_combo_chop; which part goes with which event is inferred from the names). Her belly cut opens at
    // c_section_01's spawn_baby and The Unwanted joins the fight: the one variety her .ot preloads (web: a second enemy with a bar of its own).
    static BossScriptPoe2 Ursea(Poe2BossesLate.Boss b, BossScriptPoe2 script)
    {
        const string scissors = "MAAMidwifeBossScissorCombo1", blades = "EAAMidwifeBossDualWieldCombo1";
        script = EachMove(script, m => m.Effect switch
        {
            scissors when PartAt(b, scissors, null, "scissor_combo_chop1", "GAMidwifeBossScissorCombo1") is { } one
                && PartAt(b, scissors, null, "scissor_combo_chop2", "GAMidwifeBossScissorCombo2") is { } two
                && PartAt(b, scissors, null, "scissor_combo_chop3", "GAMidwifeBossScissorCombo3") is { } three =>
                    m.Striking(false, one, two, three),
            blades when PartAt(b, blades, "stance3", "dualwield_combo_chop", "GAMidwifeBossDualWieldCombo1Impact") is { } chops =>
                (m with { ActionSeconds = b.Skills!.First(s => s.Effect == blades).ClipIn("stance3")!.Ms / 1000.0 }).Striking(false, chops),
            _ => m,
        });
        return script with
        {
            Adds = [.. script.Adds, (Unwanted, 1)],
            Phases = [.. script.Phases.Select(p => p.OnEnter is not { } enters ? p : p with
            {
                OnEnter = (ctx, now) =>
                {
                    double born = ctx.KeyEventSeconds("ChangeToStance3", "spawn_baby") is [var at, ..] ? at : 2;
                    ctx.Schedule(now + born, t => ctx.MonsterAlive(ctx.Index) ? ctx.Summon(Unwanted, 1, ctx.Cell(t), 6, t) : []);
                    return enters(ctx, now);
                },
            })],
        };
    }

    // ---- The Vermin Lord (G5_3_1) ---------------------------------------------------------------------------------------

    // attack_04, 05 and 06 strike in a lane 140 units wide straight ahead, 100 units to his right, to his left and in the middle.
    const double LaneCells = 100 * MonsterWalk.UnitsToCells, HalfLaneCells = 70 * MonsterWalk.UnitsToCells;

    // All his attacks have action_do_not_face_target, and his .ot locks his orientation to the tunnel: he strikes where he faces and turns
    // with clips of their own. So a player at his side is safe until he has turned (web: every guide says to fight him from the side).
    // Which swing or turn he takes for a player at which side is inferred from the names and the lanes; the angles are ours.
    static BossScriptPoe2 VerminLord(Poe2BossesLate.Boss b, BossScriptPoe2 script)
    {
        const string slam = "EAARatKingSlamForward", roll = "EAARatKingRollingSlam", vomit = "EASRatKingCloseRangeVomit", ball = "EASRatKingVomitBall";
        static bool Before(double ahead, double left) => ahead > 0 && Math.Abs(left) <= ahead;
        static bool Behind(double ahead, double left) => ahead < 0 && Math.Abs(left) < -ahead;
        static Func<double, double, bool> Lane(double middle) => (ahead, left) => ahead > 0 && Math.Abs(left - middle) <= HalfLaneCells;
        script = EachMove(script, m => m.Effect switch
        {
            "MAASRatKingMeleeCentre" => m with { Where = Lane(0) },
            "MAASRatKingMeleeLeft" => m with { Where = Lane(LaneCells) },
            "MAASRatKingMeleeRight" => m with { Where = Lane(-LaneCells) },
            slam when PartAt(b, slam, null, "slam", "GARatKingSlamForward") is { } part => (m with { Where = Before }).Striking(false, part),
            // The roll's own strikes stay (27 contacts); its landing cannot be blocked (his .ot gives the roll's part that stat; web), as the roll.
            roll when PartAt(b, roll, null, "body_slam", "GARatKingSlamFlip") is { } lands =>
                (m with { Where = Before }).Striking(true, lands with { Rule = "GARatKingRollingSlam" }),
            vomit when PartAt(b, vomit, null, "vomit", "GSRatKingCloseRangeVomit") is { } spray => Vomits(m with { Where = Before }, spray),
            ball => m with { Where = Before, AtPlayer = true },
            _ => m,
        });
        var turns = new[]
        {
            Turn("EASLeftTurn90", 90, (ahead, left) => left > 0 && !Before(ahead, left) && !Behind(ahead, left)),
            Turn("EASRightTurn90", -90, (ahead, left) => left <= 0 && !Before(ahead, left) && !Behind(ahead, left)),
            Turn("EASLeftTurn180", 180, Behind) is { } about && PartAt(b, "EASLeftTurn180", null, "contact", "GARatKingTurnSlam") is { } tail
                ? about.Striking(false, tail) : null,
        }.OfType<BossMovePoe2>().ToList();
        return script with
        {
            KeepsHeading = true,
            Phases = [.. script.Phases.Select(p => p with { Moves = [.. p.Moves, .. turns] })],
            // He cannot be harmed before he is out of the ground (web: the patch notes of 1.0.0c) and slams as he comes out (turn_slam).
            OnAggro = (ctx, now) =>
            {
                if (ctx.KeySeconds(ctx.Index, "ChangeToStance1") is { } rises) ctx.Untargetable(rises, now);
                if (ctx.KeyEventSeconds("ChangeToStance1", "turn_slam") is [var at, ..] && ctx.SkillData("GARatKingTurnSlam") is { } part)
                    ctx.Schedule(now + at, t =>
                    {
                        double more = 1 + part.Multiplier / 10000.0;
                        ctx.HitGeometry(part, ctx.Cell(t), ctx.Cell(t), ((int)(ctx.Hit.Min * more), (int)(ctx.Hit.Max * more)), t);
                        return [];
                    });
                return [];
            },
        };

        BossMovePoe2? Turn(string effect, double degrees, Func<double, double, bool> where) => b.Skills?.FirstOrDefault(s => s.Effect == effect)?.ClipIn(null) is { } clip
            ? BossMovePoe2.Custom(effect, (_, _) => [], weight: 4, maxCells: b.MaxAttackCells) with { ActionSeconds = clip.Ms / 1000.0, TurnsDegrees = degrees, Where = where }
            : null;

        // The spray hits where the clip has it and leaves its pool there.
        BossMovePoe2 Vomits(BossMovePoe2 m, BossPartPoe2 spray)
        {
            var hits = m.Striking(false, spray with { Damage = ctx => PartHit(ctx, b, Poe2BossesLate.Moves(b).First(s => s.Effect == spray.Effect)) });
            return hits with
            {
                Use = (ctx, cast) =>
                {
                    var own = hits.Use!(ctx, cast).ToList();
                    if (ctx.SkillData(spray.Effect) is not { GeometryShape: { } shape }) return own;
                    double scale = ctx.Monster.Variety is { ModelSizeMultiplier: > 0 } v ? v.ModelSizeMultiplier / 100.0 : 1;
                    double rate = ctx.Session.MonsterActionSpeed(ctx.Index, cast.Start) * ctx.Session.MonsterAttackSpeed(ctx.Index, effect: cast.Move.Effect);
                    var goesOn = ctx.Session.StillActs(ctx.Index, cast.Start);
                    ctx.Schedule(cast.Start + spray.Seconds![0] / (rate > 0 ? rate : 1), t =>
                    {
                        if (!goesOn(t)) return [];
                        var (from, to) = (ctx.Cell(t), ctx.StrikesAt(t));
                        var at = spray.Places![0] is { } place ? Poe2GeometryAttack.ContactCell(from, (to.X - from.X, to.Y - from.Y), place, scale) : from;
                        return LayGround(ctx, b, spray.Effect, at, AreaCells(shape.Data.Radius), t);
                    });
                    return own;
                },
            };
        }
    }

    // ---- Lumerius, the Saviour (G5_16): Fire Donut of Destruction (BOSS-58) -----------------------------------------

    /// <summary>Whether Lumerius's arena can place <c>LumeriusBossDescryDonutBlocker</c> objects; when false (or when no
    /// walkable blocker cell exists), <c>CTS4LumeriusBossP2FireDonutOfDestruction</c> is not picked.</summary>
    public bool LumeriusDonutCoverAvailable { get; init; } = true;

    /// <summary>The active <c>LumeriusBossDescryDonutBlocker</c> cells during Lumerius's Fire Donut stance.</summary>
    public IReadOnlyList<(int X, int Y)> LumeriusDonutBlockers { get; private set; } = [];

    /// <summary>The active <c>LumeriusBossDescryDonutFire</c> wall piece cells during Lumerius's Fire Donut stance.</summary>
    public IReadOnlyList<(int X, int Y)> LumeriusDonutFireWalls { get; private set; } = [];

    /// <summary>Whether Lumerius is currently inside his stance-4 Fire Donut of Destruction.</summary>
    public bool LumeriusInFireDonutStance { get; private set; }

    internal bool TryPlaceLumeriusDonutBlockers((int X, int Y) boss, (int X, int Y) player, out List<(int X, int Y)> cells)
    {
        cells = [];
        if (!LumeriusDonutCoverAvailable) return false;
        double dx = player.X - boss.X, dy = player.Y - boss.Y;
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-6) (dx, dy, len) = (1, 0, 1);
        double ux = dx / len, uy = dy / len;
        int dist = Poe2BossesLate.LumeriusDonutBlockerDistance;
        foreach (int sign in new[] { 1, -1 })
        {
            var candidate = (boss.X + (int)Math.Round(sign * ux * dist), boss.Y + (int)Math.Round(sign * uy * dist));
            if (_walkable is null || _walkable(candidate.Item1, candidate.Item2)) cells.Add(candidate);
        }
        return cells.Count > 0;
    }

    static List<((int X, int Y) Cell, float Rotation)> LumeriusFireRing((int X, int Y) boss)
    {
        // Estimate: the client files do not name the exact count or coordinates of LumeriusBossDescryDonutFire wall pieces,
        // so place an even ring at LumeriusDonutRadius (74 cells) facing inward toward Lumerius.
        int count = Poe2BossesLate.LumeriusDonutFireWallCount;
        double radius = Poe2BossesLate.LumeriusDonutRadius;
        var ring = new List<((int X, int Y), float)>(count);
        for (int n = 0; n < count; n++)
        {
            double angle = n * 2.0 * Math.PI / count;
            var cell = (boss.X + (int)Math.Round(Math.Cos(angle) * radius), boss.Y + (int)Math.Round(Math.Sin(angle) * radius));
            float inward = (float)Math.Atan2(boss.Y - cell.Item2, boss.X - cell.Item1);
            ring.Add((cell, inward));
        }
        return ring;
    }

    static BossScriptPoe2 Lumerius(Poe2BossesLate.Boss b, BossScriptPoe2 script)
    {
        var all = Poe2BossesLate.Moves(b);
        var explosion = all.FirstOrDefault(m => m.Effect == Poe2BossesLate.LumeriusFireDonutExplosion);
        var clip = b.Skills?.FirstOrDefault(s => s.Effect == Poe2BossesLate.LumeriusFireDonutMove)?.ClipIn("stance3");
        double spawnAt = (clip?.Events?.GetValueOrDefault("spawn_descry_donut") is [var sp, ..] ? sp : 1558) / 1000.0;
        double activateAt = (clip?.Events?.GetValueOrDefault("activate_descrys") is [var ac, ..] ? ac : 2198) / 1000.0;
        double clipSeconds = (clip?.Ms is > 0 ? clip.Ms : 3433) / 1000.0;
        double exitAt = Math.Max(clipSeconds + 0.5, activateAt + 1.8);
        double exitSeconds = Poe2BossesLate.LumeriusDonutExitSeconds;

        return EachMove(script, m => m.Effect != Poe2BossesLate.LumeriusFireDonutMove ? m : m with
        {
            Shape = BossShape.Custom,
            Aim = BossAim.Self,
            MaxCells = Poe2BossesLate.LumeriusDonutRadius,
            OwnClock = true,
            ActionSeconds = exitAt + exitSeconds,
            When = (ctx, now) => !ctx.Session.LumeriusInFireDonutStance
                && ctx.Session.TryPlaceLumeriusDonutBlockers(ctx.Cell(now), ctx.PlayerCell(now), out _),
            Use = (ctx, cast) =>
            {
                if (!ctx.Session.TryPlaceLumeriusDonutBlockers(cast.From, ctx.PlayerCell(cast.Start), out var blockerCells)) return [];
                ctx.Session.LumeriusInFireDonutStance = true;
                var blockerIds = new List<uint>(blockerCells.Count);
                var wallIds = new List<uint>(Poe2BossesLate.LumeriusDonutFireWallCount);
                var ring = LumeriusFireRing(cast.From);
                var damage = explosion is not null && PartHit(ctx, b, explosion) is { } d
                    ? d : (Math.Max(1, ctx.Hit.Min * 4), Math.Max(1, ctx.Hit.Max * 4));
                var slamDamage = (Math.Max(1, ctx.Hit.Min * 2), Math.Max(1, ctx.Hit.Max * 2));
                bool cleaned = false;

                List<byte[]> Cleanup()
                {
                    if (cleaned) return [];
                    cleaned = true;
                    ctx.Session.LumeriusInFireDonutStance = false;
                    ctx.Session.LumeriusDonutBlockers = [];
                    ctx.Session.LumeriusDonutFireWalls = [];
                    var removed = new List<byte[]>();
                    foreach (uint id in blockerIds)
                    {
                        if (ctx.PropOpens(id) is { } open) removed.Add(open);
                        if (ctx.PropGone(id) is { } gone) removed.Add(gone);
                    }
                    foreach (uint id in wallIds)
                        if (ctx.PropGone(id) is { } gone) removed.Add(gone);
                    if (ctx.MonsterAlive(ctx.Index)) removed.AddRange(ctx.SetState("elemental_donut_zoom", 0));
                    return removed;
                }

                // Start slam at 1.5 s (32 cells wide), matching phase2_elemental_donut_start_01.
                ctx.Schedule(cast.Start + Poe2BossesLate.LumeriusDonutStartSlamSeconds, t =>
                {
                    if (!ctx.MonsterAlive(ctx.Index)) return Cleanup();
                    var bossCell = ctx.Cell(t);
                    double r = Poe2BossesLate.LumeriusDonutStartSlamRadius;
                    return [.. ctx.HitAs(Poe2BossesLate.LumeriusFireDonutMove, () => ctx.Session.BossHitPlayer(ctx.Index, p =>
                    {
                        double dx = p.X - bossCell.X, dy = p.Y - bossCell.Y;
                        return dx * dx + dy * dy <= r * r;
                    }, slamDamage, t))];
                });

                // Spawn blockers (with PropBlocks so client & server agree on collision) and the ring of LumeriusBossDescryDonutFire
                // wall pieces at spawn_descry_donut (1.558 s).
                ctx.Schedule(cast.Start + spawnAt, t =>
                {
                    if (!ctx.MonsterAlive(ctx.Index)) return Cleanup();
                    ctx.Session.LumeriusDonutBlockers = blockerCells;
                    ctx.Session.LumeriusDonutFireWalls = [.. ring.Select(w => w.Cell)];
                    var created = new List<byte[]>(blockerCells.Count * 2 + ring.Count);
                    foreach (var (bx, by) in blockerCells)
                    {
                        var obj = new ServerObjectPoe2(Poe2BossesLate.LumeriusDonutBlockerType, bx, by,
                            Poe2BossesLate.LumeriusDonutBlockerComponents, Model: Poe2BossesLate.LumeriusDonutBlockerModel)
                        {
                            Shut = true,
                        };
                        var (id, make) = ctx.StandProp(obj, t);
                        blockerIds.Add(id);
                        created.Add(make);
                        created.AddRange(ctx.PropBlocks(id, Poe2BossesLate.LumeriusDonutBlockerModel, t));
                    }
                    foreach (var (cell, rot) in ring)
                    {
                        var wall = new ServerObjectPoe2(Poe2BossesLate.LumeriusDonutFireType, cell.X, cell.Y,
                            Poe2BossesLate.LumeriusDonutFireComponents, Rotation: rot, Model: Poe2BossesLate.LumeriusDonutFireModel,
                            SharedStates: [1])
                        {
                            StateDefaults = [("has_arena_mid", 0)],
                        };
                        var (id, make) = ctx.StandProp(wall, t);
                        wallIds.Add(id);
                        created.Add(make);
                    }
                    return created;
                });

                // Inward flame cones (88 cells, 35 degrees) from the ring of LumeriusBossDescryDonutFire wall pieces at activate_descrys.
                ctx.Schedule(cast.Start + activateAt, t =>
                {
                    if (!ctx.MonsterAlive(ctx.Index)) return Cleanup();
                    var walls = ctx.Session.LumeriusDonutFireWalls;
                    if (walls.Count == 0) return [];
                    var bossCell = ctx.Cell(t);
                    return [.. ctx.HitAs(Poe2BossesLate.LumeriusFireDonutExplosion, () => ctx.Session.BossHitPlayer(ctx.Index, p =>
                        walls.Any(w => Poe2BossesLate.InDonutFireCone(w, bossCell, p)), damage, t))];
                });

                // Begin exit clip (phase2_elemental_donut_end_01, 6.4 s): slam at 4.1 s, final 74-cell burst at 5.2 s, cleanup at end.
                ctx.Schedule(cast.Start + exitAt, t =>
                {
                    if (!ctx.MonsterAlive(ctx.Index)) return Cleanup();
                    ctx.Busy(t + exitSeconds);
                    var sent = new List<byte[]>();
                    if (ctx.SkillData(Poe2BossesLate.LumeriusFireDonutExit) is not null)
                        sent.AddRange(ctx.Action(Poe2BossesLate.LumeriusFireDonutExit, ctx.Cell(t), t, exitSeconds));

                    ctx.Schedule(t + Poe2BossesLate.LumeriusDonutExitSlamSeconds, slamAt =>
                    {
                        if (!ctx.MonsterAlive(ctx.Index)) return Cleanup();
                        var bossCell = ctx.Cell(slamAt);
                        double r = Poe2BossesLate.LumeriusDonutStartSlamRadius;
                        return [.. ctx.HitAs(Poe2BossesLate.LumeriusFireDonutExit, () => ctx.Session.BossHitPlayer(ctx.Index, p =>
                        {
                            double dx = p.X - bossCell.X, dy = p.Y - bossCell.Y;
                            return dx * dx + dy * dy <= r * r;
                        }, slamDamage, slamAt))];
                    });

                    ctx.Schedule(t + Poe2BossesLate.LumeriusDonutExitBurstSeconds, burstAt =>
                    {
                        if (!ctx.MonsterAlive(ctx.Index)) return Cleanup();
                        var bossCell = ctx.Cell(burstAt);
                        double r = Poe2BossesLate.LumeriusDonutRadius;
                        return [.. ctx.HitAs(Poe2BossesLate.LumeriusFireDonutExplosion, () => ctx.Session.BossHitPlayer(ctx.Index, p =>
                        {
                            double dx = p.X - bossCell.X, dy = p.Y - bossCell.Y;
                            return dx * dx + dy * dy <= r * r;
                        }, damage, burstAt))];
                    });

                    ctx.Schedule(t + exitSeconds, _ => Cleanup());
                    return sent;
                });

                return [.. ctx.SetState("elemental_donut_zoom", 1)];
            },
        });
    }
}
