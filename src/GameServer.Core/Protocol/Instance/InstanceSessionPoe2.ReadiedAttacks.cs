using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The attacks that are others from Ready Stance: they strike with a further stat set, at that set's own speed
/// (supplementary_stat_container_attack_speed_+%_final), in their "…Readied" clip.
/// <list type="bullet">
/// <item><b>Charged Slash</b> (class LightningAssault 0x143895e80) spins: its clip's three hits, five with two swords, all round the
/// player, and in the clip's unleashed_slow_zone (0x141d4eb90) the projectiles of its third set, one after the other, each a
/// share of the full turn on from the last (0x141d4efe0), the first where the player aims.</item>
/// <item><b>Haemorrhage</b> and <b>Perforate</b> begin with their final strike
/// (active_skill_skips_to_final_strike_when_used_from_readied_stance), the set statset_index_for_final_animation_combo_index names.</item>
/// <item><b>The sword's own attack</b> (Sword Slash, class DefaultMeleeReadied 0x143a06aa8, default_melee_readied.geal) "Fires shockwaves if used in
/// Ready Stance, blood waves from Blood Stance", besides its strike: one at each contact of its clip (0x141ea2b70), which runs the set's area radius in
/// normal_wave_duration_ms, its half width the secondary radius (0x141ea3200). Its Sand Disks: InstanceSessionPoe2.SandDisks.cs.</item>
/// </list>
/// Not here: the charge the spin takes from a buried blade charged for a second and what it fires then (0x141d4f680), what
/// Blood and Sand Stance add. Perforate's drill and Haemorrhage's wounds: InstanceSessionPoe2.BloodyStrikes.cs.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    private const string ChargedSlash = "ChargedSlashPlayer", SetSpeed = "supplementary_stat_container_attack_speed_+%_final";

    // The stat set an attack strikes with from Ready Stance; 0: its usual one.
    private static int ReadiedSet(Poe2Gems.Effect effect) => effect.Id == ChargedSlash ? 1
        : effect.Sets is [var main, ..] && main.Flags.Contains("active_skill_skips_to_final_strike_when_used_from_readied_stance")
            ? main.Stats.GetValueOrDefault("statset_index_for_final_animation_combo_index") : 0;

    // What that set's speed makes of the attack's time.
    private double ReadiedTime(uint skillId)
    {
        if (!(InStance(observationTime) || _usedReadied && _playerAction?.SkillId == skillId) || GemOf(skillId)?.Gem.Effect is not { } effect || ReadiedSet(effect) is not (> 0 and var set)) return 1;
        double Speed(int s) => 1 + effect.Stat(null, s, SetSpeed) / 100.0;
        return Speed(0) / Speed(set);
    }

    // The client takes the hand's attack speed from the list of the set it strikes with, else from the main one (0x11d, 0x11e), and works
    // nothing out from the set's own speed: the spin would play at the plain slash's.
    internal static IReadOnlyList<IReadOnlyList<(uint Key, int Value)>>? ReadiedSpeed(Poe2Gems.Effect effect, IReadOnlyList<(uint Key, int Value)>? main,
        IReadOnlyList<IReadOnlyList<(uint Key, int Value)>>? lists)
    {
        if (lists is null || effect.Id != ChargedSlash) return lists;
        double Speed(int s) => 1 + effect.Stat(null, s, SetSpeed) / 100.0;
        var speeds = (main ?? []).Where(s => s.Key is 0x11d or 0x11e)
            .Select(s => (s.Key, Poe2AttackTime.SpeedPercent((1 + s.Value / 100.0) * Speed(1) / Speed(0)))).ToList();
        return [.. lists.Select((list, k) => k == 0 ? [.. list, .. speeds] : list)];
    }

    // The hand's reach with a further set's melee_range_+; the main set's is in the record's distance already.
    private static int SetRange(AttackUse use, int set) =>
        use.Weapon.Range + use.Value(set, "melee_range_+") - use.Value(0, "melee_range_+");

    private const string Shockwave = "MeleeReadiedSlashPlayer", ShockwaveBlood = "MeleeReadiedSlashBloodPlayer";

    // Charged Slash's "unleashed_offset" (the same in every readied clip): where its projectiles start, in the clip's own space.
    private const double UnleashedX = 14, UnleashedY = -138.5156;

    /// <summary>normal_wave_duration_ms (default_melee_readied.geal).</summary>
    public const double ShockwaveSeconds = 0.4;

    // Its readied clips name their contacts "contact_L": two swords' have a second one (ready_melee.atl, the times over the clip's 583 ms).
    private double[]? ReadiedContacts(AttackUse use, double seconds) =>
        !_usedReadied || use.SkillId != Poe2StartingSkills.WeaponAttackId || SetNamed(use, Shockwave) <= 0 ? null
            : OffHandWeapon is { Weapon: not null } ? [seconds * 0.226, seconds * 0.303] : [seconds * 0.226];

    // The waves of the sword's own attack, one at each contact and each of one hand (0x141ea317e): first Blood Stance's and Sand Stance's one each, then plain ones, so the second
    // of two swords sends a plain one from Blood Stance (0x141cef930 lists the first, 0x141ea2b70 takes them in turn).
    private void SendShockwaves(AttackUse use, (int X, int Y) aim, double[] contacts)
    {
        if (use.SkillId != Poe2StartingSkills.WeaponAttackId || SetNamed(use, Shockwave) is not (> 0 and var plain)) return;
        for (int k = 0; k < contacts.Length; k++)
        {
            int turn = k;
            ScheduleAction(contacts[k], t =>
            {
                bool blood = turn == 0 && _usedBlood && BloodNotSand();
                int coated = (_usedBlood ? 1 : 0) + (_usedSand ? 1 : 0);    // the first turns are Blood and Sand Stance's
                if (!blood && !(_usedReadied && turn >= coated)) return;
                var hand = turn % 2 == 1 && use.Other is { } other ? other : use with { Other = null };
                int set = blood ? SetNamed(use, ShockwaveBlood) : plain;
                double duration = blood ? BloodWaveSeconds : ShockwaveSeconds;
                SlashBlood(hand, set, Walk.Cell(t), Math.Atan2(aim.Y, aim.X), [], t, duration);
            }, cancellable: true);
        }
    }

    private void SpinSlash(AttackUse use, (int X, int Y) from, (int X, int Y) aim, double swing, double seconds, double[] contacts)
    {
        const int Slash = 1, Beam = 2;
        var (min, max) = use.Damage(Slash);
        double reach = SetRange(use, Slash) / UnitsPerCell + ReachSlack;
        for (int k = 0; k < contacts.Length; k++)
            _skillHits.Add(new(swing + contacts[k], from, null, reach, false, min, max, 0, null, 0, Use: use, Set: Slash,
                Swing: SwingOf(ChargedSlash, seconds, aim, SetRange(use, Slash), k, contacts.Length)));
        int beams = use.Value(Beam, "base_number_of_projectiles") + use.Modifiers.AdditionalProjectiles;
        if (beams <= 0 || PlayerClips.Repeats(ClassRow.ObjectType, ReadiedClip(ChargedSlash)!, MainHand?.Stance, OffHand?.Stance, seconds, beams, slowed: false).Timing is not { } zone) return;
        var (low, high) = use.Damage(Beam);
        int chains = use.Value(Beam, "number_of_chains");
        // The offset turned a share of the full turn on for each (0x141d60560): there the projectile starts and away from the player it flies,
        // turned as the player is by then. An enemy between the two is struck first.
        var stats = AttackVolleyGeometry(use.Gem.Effect, seconds, use.Modifiers, Beam).Stats;
        double first = Math.Atan2(UnleashedY, UnleashedX), far = Math.Sqrt(UnleashedX * UnleashedX + UnleashedY * UnleashedY), facing = Math.Atan2(aim.Y, aim.X) + Math.PI / 2;
        for (int k = 0; k < beams; k++)
        {
            double turn = first - 2 * Math.PI * k / beams;
            var (x, y) = (Math.Cos(turn + facing), Math.Sin(turn + facing));
            var geometry = new VolleyGeometry(stats, ((float)(far * Math.Cos(turn)), (float)(far * Math.Sin(turn))), new Poe2Projectiles.FanStats(RemoveDefaultSpread: true));
            var continuation = AttackContinuation(use, new Poe2Gems.Hit(0, 0, 1, 0, chains), swing);
            _skillProjectiles.Add(new SkillProjectile
            {
                Ux = x, Uy = y, Release = swing + zone.Shots[k], Length = AttackPoe2.RangedAttackRange, Use = use, Set = Beam,
                ChainsLeft = chains, Minimum = low, Maximum = high, VolleyIndex = k, VolleyCount = beams,
                AimCell = (from.X + aim.X, from.Y + aim.Y), UseFrom = from, Geometry = geometry,
                CollisionRadius = Poe2Spells.ProjectileRows[ChargedSlash].CollisionRadius,
                CellsPerSecond = AttackProjectileSpeed(ChargedSlash) * SpeedFactor(use.Modifiers),
                Continuation = continuation, Hits = continuation?.Hits ?? new(),
            });
        }
    }
}
