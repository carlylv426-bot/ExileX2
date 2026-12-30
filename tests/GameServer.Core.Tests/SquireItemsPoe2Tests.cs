using System.Reflection;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using static GameServer.Core.Tests.SquirePoe2Tests;
using static GameServer.Core.Tests.WornStats;

namespace GameServer.Core.Tests;

/// <summary>What the Squire has of the player's Strength and of his items' special lines (InstanceSessionPoe2.SquireItems.cs).</summary>
[Collection(SharedState.Name)]
public sealed class SquireItemsPoe2Tests : SharedState
{
    const string Gains = "companions_gain_your_strength";

    public SquireItemsPoe2Tests()
    {
        (Poe2Squire.Enabled, MonsterObjectPoe2.AllowNoDataExtras) = (true, true);
        if (Ready) Poe2Uniques.Current = ItemWorldPoe2.Uniques;     // most of these lines are only on unique items
    }

    static SavedItem Mace(params (string Stat, int Value)[] more)
    {
        var light = ItemWorldPoe2.Types.Values.Where(t => t.ClassName == "One Hand Mace" && Poe2Items.IsGeneralGearBase(t)).OrderBy(t => t.DropLevel).ThenBy(t => t.Row).First();
        return In(Poe2Squire.WeaponRow, ItemWorldPoe2.Item(light, [ItemWorldPoe2.With(("local_minimum_added_physical_damage", 1000), ("local_maximum_added_physical_damage", 1000)), .. more.Select(m => ItemWorldPoe2.With(m))]));
    }

    static SavedItem Gloves(params (string Stat, int Value)[] stats)
    {
        var light = ItemWorldPoe2.Types.Values.Where(t => t.ClassName == "Gloves" && Poe2Items.IsGeneralGearBase(t)).OrderBy(t => t.DropLevel).ThenBy(t => t.Row).First();
        return In(Poe2Squire.GlovesRow, ItemWorldPoe2.Item(light, stats.Select(m => ItemWorldPoe2.With(m))));
    }

    // A unique of the table with its highest values: a line of its own is dropped from any other item.
    static SavedItem Unique(string name, byte row)
    {
        var u = ItemWorldPoe2.Uniques.All.First(u => u.Name == name);
        return In(row, ItemWorldPoe2.Item(ItemWorldPoe2.Types[u.Base], u.Mods.Where(m => !m.Implicit).Select(m => new SavedMod(m.Hash, [.. m.Stats.Select(x => x.Max)])), unique: true, word: u.Word));
    }

    static SavedItem Irongrasp => Unique("Irongrasp", Poe2Squire.BodyArmourRow);
    static SavedItem Crown => Unique("Crown of Eyes", Poe2Squire.HelmRow);
    static SavedItem Trampletoe => Unique("Trampletoe", Poe2Squire.BootsRow);
    static SavedItem Sprinkler => Unique("Brutus' Lead Sprinkler", Poe2Squire.WeaponRow);

    static InstanceSessionPoe2 Out(IReadOnlyList<SavedItem>? items = null, params (int X, int Y)[] at)
    {
        var s = SquirePoe2Tests.With(items: items, monsters: ItemWorldPoe2.Dummies(null, at));
        s.CombatRandom = new ItemWorldPoe2.Always(0.9999);
        Run(s, 1, 1.5);
        return s;
    }

    static object Of(InstanceSessionPoe2 s) => Call(s, "FindMinion", Him(s))!;
    static T Field<T>(InstanceSessionPoe2 s, string name) => (T)typeof(InstanceSessionPoe2).GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetValue(s)!;
    static void SetLife(object minion, int life) => minion.GetType().GetField("Life")!.SetValue(minion, life);

    static int Strength(InstanceSessionPoe2 s) => (int)Call(s, "SquireNow")!.GetType().GetProperty("Strength")!.GetValue(Call(s, "SquireNow"))!;

    // The damage of his basic attack.
    static (DamagePoe2 Low, DamagePoe2 High) Damage(InstanceSessionPoe2 s)
    {
        object skill = ((System.Collections.IEnumerable)Call(s, "SquireSkills", Call(s, "SquireNow")!)!).Cast<object>().First();
        return ((DamagePoe2, DamagePoe2))Call(s, "SquireDamage", Of(s), skill, new Poe2Gems.Hit(0, 0), 0, null, null)!;
    }

    // ---- the player's Strength ----

    [Fact]
    public void He_gains_the_players_Strength_and_two_life_for_each()
    {
        if (!Ready) return;
        uint Str = Poe2CharacterStats.Strength, ForItems = Poe2CharacterStats.StrengthForRequirements;
        var s = Out();
        uint him = Him(s);
        int own = Entry(s, Str), life = s.MinionLife(him)!.Value;
        void Has(int gained)
        {
            Assert.Equal((own + gained, life + 2 * gained), (Entry(s, Str), Entry(s, Poe2CharacterStats.MaximumLife)));
            Assert.Equal(life + 2 * gained, s.MinionLife(him)!.Value);
            var told = s.MinionObject(him).ExtraStats;
            Assert.Equal((own + gained, own + gained), (told.Single(e => e.Key == Str).Value, told.Single(e => e.Key == ForItems).Value));
        }
        // The notable taken, more Strength taken and the notable given back, all while he is out.
        s.BonusPlayerStats[Gains] = 1;
        Run(s, 2, 3);
        Assert.True(s.Sheet.Strength > 0);
        Has(s.Sheet.Strength);
        int before = s.Sheet.Strength;
        s.BonusPlayerStats["additional_strength"] = 100;
        Run(s, 3, 4);
        Assert.Equal(before + 100, s.Sheet.Strength);
        Has(before + 100);
        s.BonusPlayerStats.Remove(Gains);
        Run(s, 4, 5);
        Has(0);
        Assert.Equal(him, Him(s));
    }

    // ---- the lines that count by his Strength ----

    [Fact]
    public void His_Iron_Will_reaches_his_attacks_with_Crown_of_Eyes()
    {
        if (!Ready) return;
        double bare = Damage(Out([Mace()])).High.Total;
        Assert.Equal(1.0, Damage(Out([Mace(), Irongrasp])).High.Total / bare, 0.01);
        Assert.Equal(1.0, Damage(Out([Mace(), Crown])).High.Total / bare, 0.01);
        var both = Out([Mace(), Irongrasp, Crown]);
        Assert.InRange(Strength(both), 230, 240);
        Assert.Equal(1 + Strength(both) / 2 / 100.0, Damage(both).High.Total / bare, 0.01);
    }

    [Fact]
    public void Added_fire_damage_per_25_Strength_is_by_his_own()
    {
        if (!Ready) return;
        // 5 to 10 for every whole 25: 145 Strength, and 100 more.
        var (low, high) = Damage(Out([Sprinkler]));
        Assert.Equal((25, 50), (low.Fire, high.Fire));
        (low, high) = Damage(Out([Sprinkler, Irongrasp]));
        Assert.Equal((45, 90), (low.Fire, high.Fire));
    }

    // ---- walking, life ----

    [Fact]
    public void His_boots_make_him_faster()
    {
        if (!Ready) return;
        double Speed(params SavedItem[] items) { var s = Out(items); return (double)Call(s, "AllyMoveSpeed", Of(s), 1.5)!; }
        Assert.Equal(Speed() + 0.3, Speed(Gloves(("base_movement_velocity_+%", 30))), 9);
    }

    [Fact]
    public void His_items_give_him_life_by_the_second_and_by_the_enemy_hit()
    {
        if (!Ready) return;
        int Healed(params (string Stat, int Value)[] stats)
        {
            var s = Out([Mace(), Gloves(stats)], (210, 200));
            var him = Of(s);
            SetLife(him, 100);
            Run(s, 1.5, 3.5);
            return s.MinionLife(Him(s))!.Value - 100;
        }
        Assert.Equal(0, Healed(("light_radius_+%", 1)));
        Assert.InRange(Healed(("base_life_regeneration_rate_per_minute", 6000)), 190, 210);
        Assert.True(Healed(("base_life_gain_per_target", 10)) is >= 10 and var gained && gained % 10 == 0);
        Assert.True(Healed(("base_life_leech_from_physical_attack_damage_permyriad", 5000)) > 0);
    }

    // ---- what his weapon and his boots do on a hit and a kill ----

    static readonly (int, int)[] Ring = [(210, 200), .. Enumerable.Range(0, 12).Select(k => (210 + (int)Math.Round(9 * Math.Cos(k * Math.Tau / 12)), 200 + (int)Math.Round(9 * Math.Sin(k * Math.Tau / 12))))];

    [Fact]
    public void His_weapon_triggers_Molten_Shower()
    {
        if (!Ready) return;
        // How many of them are hit in 4.5 seconds. The chance: 5 % for every whole 25 of his 145 Strength.
        int Hit(double roll)
        {
            var s = Out([Sprinkler], Ring);
            s.MaimRandom = new ItemWorldPoe2.Always(roll);
            Run(s, 1.5, 6);
            return Enumerable.Range(0, Ring.Length).Count(i => s.MonsterLife(i) < 100_000_000);
        }
        Assert.InRange(Hit(0.26), 1, 2);
        Assert.InRange(Hit(0.24), 4, Ring.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void His_Overkill_damage_spreads(bool worn)
    {
        if (!Ready) return;
        var s = Out(worn ? [Mace(), Trampletoe] : [Mace()], (210, 200), (220, 200), (300, 200));
        Field<System.Collections.IList>(s, "_monsterLife")[0] = 1;
        double t = 1.5;
        while (t < 8 && s.MonsterLife(0) > 0) s.Tick(t += 0.02);
        Assert.Equal(0, s.MonsterLife(0));
        s.Tick(t + 0.02);
        // 30 % of a hit of about 1200.
        if (worn) Assert.InRange(100_000_000 - s.MonsterLife(1), 300, 450);
        else Assert.Equal(100_000_000, s.MonsterLife(1));
        Assert.Equal(100_000_000, s.MonsterLife(2));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(100, true)]
    public void His_weapon_sunders_armour_that_is_fully_broken(int chance, bool sunders)
    {
        if (!Ready) return;
        foreach (bool broken in new[] { false, true })
        {
            // The implicit of the Morning Star.
            var star = ItemWorldPoe2.Base("Morning Star");
            var s = Out([In(Poe2Squire.WeaponRow, ItemWorldPoe2.Item(star, implicits: [new SavedMod(star.Implicits![0].Hash, [chance])]))], (210, 200));
            s.MaimRandom = new ItemWorldPoe2.Always(0.5);
            if (broken) Field<System.Collections.IDictionary>(s, "_armourFullyBrokenUntil")[0] = 100.0;
            Run(s, 1.5, 4);
            Assert.True(s.MonsterLife(0) < 100_000_000);
            Assert.Equal(broken && sunders, (bool)Call(s, "MonsterSundered", 0, 4.0)!);
        }
    }
}
