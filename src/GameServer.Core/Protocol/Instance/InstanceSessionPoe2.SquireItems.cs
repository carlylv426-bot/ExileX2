using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// What the Squire has besides the plain stats of his items: the player's Strength by "Companions gain your Strength" (Sturdy Ally), the lines
/// that count by his own attributes (Iron Will, Iron Grip, added fire damage per 25 Strength), and what his items do as he hits, kills and walks:
/// life gained, leeched and regenerated, stun build-up, Sundered Armour and Molten Shower. All by the player's rules, with his numbers.
/// <para>The spread of Overkill damage is InstanceSessionPoe2.UniqueArmourItems.cs's, the speed of his boots InstanceSessionPoe2.Allies.cs's.</para>
/// <para>Not built: the other lines a weapon has for its own hits (bleeding, poison, blind, daze, penetration, impales, Culling Strike), the
/// other skills that items trigger, and the lines under a condition that the attack calculators do not ask for themselves.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Life for each Strength a companion gains: Path of Building's rule (the client only sums the Strength).</summary>
    internal const int LifePerStrengthGained = 2;

    private const string MoltenShowerEffect = "TriggeredMoltenShowerPlayer";

    // "Companions gain your Strength" (virtual_companion_additional_strength, 0x142782f10: all of it).
    private int StrengthForCompanions() =>
        Poe2PassiveStats.Enabled && PassiveStat("companions_gain_your_strength") != 0 ? Math.Max(0, CurrentSheet().Strength) : 0;

    // The life that comes and goes while he is out.
    private static int SquireFlatLife(Squire he) => he.Of("base_maximum_life") + LifePerStrengthGained * he.Lent;

    // The lines of his items that count by an attribute, by his own (the player's: AddByQuantity). The player's other quantities are not his.
    private static void AddByAttributes(Dictionary<string, int> gear, int strength, int dexterity, int intelligence)
    {
        foreach (var (row, value) in Poe2ConditionalStats.FixedOf(gear))
        {
            int? quantity = row.State switch
            {
                "strength" => strength, "dexterity" => dexterity, "intelligence" => intelligence,
                "lowest_attribute" => Math.Min(strength, Math.Min(dexterity, intelligence)), _ => null,
            };
            if (quantity is int of && Poe2ConditionalStats.Adds(row, value, of) is var more and not 0) gear[row.Plain] = gear.GetValueOrDefault(row.Plain) + more;
        }
    }

    // "{0} to {1} Added Attack Fire Damage per 25 Strength", as AddUniqueWeaponDamage has the player's.
    private static void AddFireByStrength(Dictionary<string, int> t, int strength)
    {
        foreach (string end in new[] { "minimum", "maximum" })
            if (t.GetValueOrDefault($"{end}_added_fire_damage_to_attacks_per_25_strength") * (strength / 25) is var fire and not 0)
                t[$"attack_{end}_added_fire_damage"] = t.GetValueOrDefault($"attack_{end}_added_fire_damage") + fire;
    }

    // A stat of his items alone; 0 for another ally.
    private int SquireItem(Minion m, string stat) => IsSquire(m) && SquireNow() is { } squire ? squire.Of(stat) : 0;

    // A local stat of the weapon in a hand of his; and of the hand he strikes with now.
    private int SquireLocal(byte row, string stat) => SquireHand(row) is { Weapon: not null } type ? LocalStats(_squireGear[row].Items[0].Item, type).GetValueOrDefault(stat) : 0;

    private byte SquireStrikingRow => _squireUses?.OffHand == true ? Poe2Squire.OffhandRow : Poe2Squire.WeaponRow;

    private int SquireStriking(string stat) => SquireLocal(SquireStrikingRow, stat);

    private int SquireStunIncrease(Minion m) => IsSquire(m) ? SquireItem(m, "hit_damage_stun_multiplier_+%") + SquireStriking("local_hit_damage_stun_multiplier_+%") : 0;

    // A second's life by his items.
    private double SquireRegeneration(Minion m) => !IsSquire(m) || SquireNow() is not { } squire ? 0
        : (squire.Of("base_life_regeneration_rate_per_minute") + m.MaximumLife * squire.Of("life_regeneration_rate_per_minute_%") / 100.0) / 60
            * Math.Max(0, 1 + squire.Of("life_regeneration_rate_+%") / 100.0);

    // After a hit of his on the i-th monster, which had `before` life.
    private List<byte[]> AfterSquireHit(Minion m, int i, int before, double now)
    {
        var sent = new List<byte[]>();
        if (before <= 0 || SquireNow() is not { } squire) return sent;
        double life = squire.Of("base_life_gain_per_target") + squire.Of("life_and_mana_gain_per_hit") + SquireStriking("local_life_gain_per_target");
        if (_monsterLife[i] <= 0) life += Poe2PassiveStats.OnKill(squire.Gear, m.MaximumLife, 0, squire.Level).Life;
        if (life > 0 && HealAlly(m, life) is { } healed) sent.Add(healed);
        if (!HitTriggers) return sent;
        // "{0}% chance to Sunder Fully Broken Armour on hit".
        if (MonsterAlive(i) && MonsterArmourFullyBroken(i, now) && Chance(SquireStriking("local_chance_%_to_inflict_sundered_armour_on_hit")))
            sent.AddRange(SunderArmour(i, m.SkillId, now));
        SquireShowers(m, squire, i, now);
        return sent;
    }

    private double _squireShowersFull = double.NegativeInfinity;   // when every use of it is back

    // "Hits with this Weapon have {0}% chance to Trigger Molten Shower per 25 Strength": his Strength and the weapon that hit, else as the player's
    // (ShowerOnHit). A triggered skill triggers nothing. His Actor has no record of it, so the client is told of the damage alone (ours).
    private void SquireShowers(Minion m, Squire squire, int i, double now)
    {
        if (_squireUses?.Gem?.Effect.Id == MoltenShowerEffect || !squire.Showers.TryGetValue(SquireStrikingRow, out var shower)
            || !Chance(SquireStriking(MoltenShowerChance) * (squire.Strength / 25)) || shower.Combat?.Hits.FirstOrDefault() is not { } hit) return;
        if (SkillCooldownPoe2.Of(shower.Combat) is { HasCooldown: true } cooldown)
        {
            // Its uses come back one after the other.
            double full = Math.Max(now, _squireShowersFull) + cooldown.BaseSeconds;
            if (full - now > cooldown.BaseSeconds * Math.Max(1, shower.Combat.Uses) + 1e-9) return;
            _squireShowersFull = full;
        }
        var from = MonsterCell(i, now);
        double least = shower.Stat("skill_mortar_minimum_projectile_distance"), most = shower.Stat("skill_mortar_maximum_projectile_distance"), radius = SquireRadius(m, shower) + AreaSlack;
        int count = Math.Max(1, shower.Stat("base_number_of_projectiles"));
        for (int n = 0; n < count; n++)
        {
            double angle = (n + DebuffRandom.NextDouble()) * Math.Tau / count, far = AreaCells(least + DebuffRandom.NextDouble() * (most - least));
            var at = ((int)Math.Round(from.X + far * Math.Cos(angle)), (int)Math.Round(from.Y + far * Math.Sin(angle)));
            Schedule(now, t =>
            {
                if (m.Life <= 0 || !_minions.Contains(m)) return [];
                var before = _squireUses;
                _squireUses = shower;
                try { return SquireStrikes(m, shower, hit, i, at, null, false, t, which: k => InArea(k, at, radius, t)); }
                finally { _squireUses = before; }
            });
        }
    }
}
