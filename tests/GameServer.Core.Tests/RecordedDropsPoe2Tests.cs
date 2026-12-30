using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>Monster drops, gold and the vendors' stock as recorded on the official server, 28 Dec, 1.0.1, levels 1 to 14; on the real tables, fixed seeds.</summary>
[Collection(SharedState.Name)]
public sealed class RecordedDropsPoe2Tests : SharedState
{
    static readonly string? Dir = VendorsPoe2Tests.RealData();
    static readonly IReadOnlyDictionary<string, Poe2Items.ItemType>? Types = Dir is null ? null : Poe2Items.Load(Path.Combine(Dir, "item-types.json"));
    static readonly Poe2ModTable? Mods = Dir is null ? null : Poe2ModTable.Load(Path.Combine(Dir, "mods.json"));
    static readonly Poe2Gems? Gems = Dir is null ? null : Poe2Gems.Load(Path.Combine(Dir, "gems.json"));

    public RecordedDropsPoe2Tests() => (Poe2Drops.Recorded, Poe2Drops.RecordedGold, Poe2Shops.Recorded) = (true, true, true);

    static List<IReadOnlyList<Item>> Kills(Poe2DropContext c, int kills) =>
        [.. Enumerable.Range(0, kills).Select(seed => Poe2Drops.Roll(new(Types!, Gems, Mods), c, new Random(seed)))];

    static Poe2Items.ItemType TypeOf(Item i) => Types!.Values.First(t => t.Hash == i.TypeHash);
    static bool IsGold(Item i) => i.TypeHash == Types![Poe2Items.GoldCoin].Hash;
    static bool IsGear(Item i) => Poe2Items.IsGeneralGearBase(TypeOf(i));

    [Fact]
    public void Normal_monsters_up_to_level_13_drop_an_eighth_magic_gear_and_no_rare()
    {
        if (Dir is null) return;
        var gear = Kills(new(8), 40000).SelectMany(k => k).Where(IsGear).ToList();
        Assert.True(gear.Count > 500);
        Assert.DoesNotContain(gear, i => i.Rarity >= ItemRarity.Rare);
        Assert.InRange(gear.Count(i => i.Rarity == ItemRarity.Magic) / (double)gear.Count, 0.09, 0.16);   // recorded 9 of 72
    }

    [Fact]
    public void The_kinds_have_the_recorded_shares_and_no_transmutation_shard()
    {
        if (Dir is null) return;
        var items = Kills(new(8), 40000).SelectMany(k => k).Where(i => !IsGold(i)).ToList();
        Assert.DoesNotContain(items, i => TypeOf(i).Id.EndsWith("CurrencyUpgradeToMagicShard", StringComparison.Ordinal));
        Assert.DoesNotContain(items, i => TypeOf(i).Id.Contains("ReservationGemUncut", StringComparison.Ordinal));
        Assert.InRange(items.Count(i => TypeOf(i).Id.StartsWith("Metadata/Items/Currency/", StringComparison.Ordinal)) / (double)items.Count, 0.12, 0.16);   // 13 of 91
        Assert.InRange(items.Count(IsGear) / (double)items.Count, 0.74, 0.84);
    }

    [Fact]
    public void A_boss_gives_one_rare_piece_and_the_rest_at_most_magic()
    {
        if (Dir is null) return;
        var kills = Kills(new(10, MonsterRarity.Unique, ItemRarity: 1600, Source: Poe2DropSource.Boss), 300);
        Assert.All(kills, k => Assert.Equal(1, k.Count(i => IsGear(i) && i.Rarity == ItemRarity.Rare)));
    }

    // The Miller's and the Hag's data have the stat of half magic items in place of a rare: neither gave one.
    [Fact]
    public void A_boss_with_half_magic_items_gives_no_rare()
    {
        if (Dir is null) return;
        var kills = Kills(new(4, MonsterRarity.Unique, Source: Poe2DropSource.Boss, HalfMagic: true), 300);
        Assert.DoesNotContain(kills.SelectMany(k => k), i => IsGear(i) && i.Rarity == ItemRarity.Rare);
    }

    [Fact]
    public void A_rare_monster_gives_a_magic_piece_and_gold()
    {
        if (Dir is null) return;
        Assert.All(Kills(new(8, MonsterRarity.Rare), 300), k =>
        {
            Assert.Contains(k, i => IsGear(i) && i.Rarity == ItemRarity.Magic);
            Assert.Contains(k, IsGold);
        });
    }

    [Theory]
    [InlineData(1, MonsterRarity.Normal, 1, 10, 0.11)]
    [InlineData(13, MonsterRarity.Normal, 1, 10, 0.11)]
    [InlineData(13, MonsterRarity.Rare, 1, 10, 0.68)]
    [InlineData(13, MonsterRarity.Unique, 10, 100, 0.125)]
    public void A_gold_pile_is_the_line_times_one_ten_or_a_hundred(int level, MonsterRarity rarity, int usual, int large, double share)
    {
        if (Dir is null) return;
        double line = Poe2Drops.GoldLine(level);
        var piles = Kills(new(level, rarity, Source: rarity == MonsterRarity.Unique ? Poe2DropSource.Boss : Poe2DropSource.Monster), 6000)
            .SelectMany(k => k).Where(IsGold).Select(i => (int)i.StackSize).ToList();
        Assert.All(piles, p => Assert.Contains(new[] { 1, 10, 100 }, f => p >= Math.Max(1, Math.Floor(line * 0.57 * f)) && p <= line * 1.43 * f));
        Assert.InRange(piles.Count(p => p >= Math.Floor(line * 0.57 * large)) / (double)piles.Count, share * 0.8, share * 1.2);
        Assert.Contains(piles, p => p <= line * 1.43 * usual);
    }

    [Fact]
    public void Above_the_recorded_levels_the_drops_are_as_before()
    {
        if (Dir is null) return;
        Assert.True(Poe2Drops.RecordedAt(new(15)));
        Assert.False(Poe2Drops.RecordedAt(new(16)));
        Assert.Contains(Kills(new(60), 20000).SelectMany(k => k), i => IsGear(i) && i.Rarity == ItemRarity.Rare);
    }

    // ---- The rates against the recorded ones (27 to 29 Dec, levels 1 to 15): each within what the number of recorded cases leaves open (95 %) ----

    static bool IsCurrency(Item i) => TypeOf(i).Id.StartsWith("Metadata/Items/Currency/Currency", StringComparison.Ordinal);
    static bool IsShard(Item i) => TypeOf(i).Id.EndsWith("Shard", StringComparison.Ordinal);

    [Theory]
    [InlineData(MonsterRarity.Normal, 0.043, 0.062, 0.052, 0.072)]   // 118 items and 130 piles of 2,293
    [InlineData(MonsterRarity.Magic, 0.18, 0.40, 0.29, 0.59)]        // 26 and 41 of 95
    [InlineData(MonsterRarity.Rare, 2.05, 3.41, 1.15, 2.22)]         // 64 and 39 of 24
    [InlineData(MonsterRarity.Unique, 3.5, 5.6, 1.19, 2.52)]         // 76 and 30 of 17
    public void A_kill_gives_as_many_items_and_piles_as_recorded(MonsterRarity rarity, double fewest, double most, double fewestGold, double mostGold)
    {
        if (Dir is null) return;
        int kills = rarity == MonsterRarity.Normal ? 60000 : 6000;
        var all = Kills(Poe2Drops.ForMonster(8, rarity), kills);
        Assert.InRange(all.Sum(k => k.Count(i => !IsGold(i))) / (double)kills, fewest, most);
        Assert.InRange(all.Sum(k => k.Count(IsGold)) / (double)kills, fewestGold, mostGold);
    }

    static List<IReadOnlyList<Item>> Chests(MonsterRarity rarity, int level, int chests) => [.. Enumerable.Range(0, chests).Select(seed =>
    {
        var random = new Random(seed);
        var (items, gold) = Poe2Drops.RecordedChest(rarity, random);
        return Poe2Drops.RollItems(new(Types!, Gems, Mods), new(level, rarity, Source: Poe2DropSource.Chest), items, 100, random, gold);
    })];

    [Theory]
    [InlineData(MonsterRarity.Normal, 0.57, 1.48, 0.01, 0.36, ItemRarity.Magic)]   // 19 items and 2 piles of 20
    [InlineData(MonsterRarity.Magic, 2.04, 3.18, 0.61, 1.30, ItemRarity.Magic)]    // 82 and 29 of 32
    [InlineData(MonsterRarity.Rare, 1.71, 3.97, 0.61, 2.19, ItemRarity.Rare)]      // 24 and 11 of 9
    public void A_chest_gives_as_many_items_and_piles_as_recorded(MonsterRarity rarity, double fewest, double most, double fewestGold, double mostGold, ItemRarity best)
    {
        if (Dir is null) return;
        var all = Chests(rarity, 8, 6000);
        Assert.InRange(all.Average(c => c.Count(i => !IsGold(i))), fewest, most);
        Assert.InRange(all.Average(c => c.Count(IsGold)), fewestGold, mostGold);
        Assert.DoesNotContain(all.SelectMany(c => c), i => IsGear(i) && i.Rarity > best);
        if (rarity != MonsterRarity.Normal)
            Assert.All(all.Where(c => c.Any(i => !IsGold(i))), c => Assert.Contains(c, i => i.Rarity == best));   // a flask, too
    }

    [Fact]
    public void Only_a_boss_gives_a_shard_and_it_is_the_regal_one()
    {
        if (Dir is null) return;
        List<Item> Found(IEnumerable<IReadOnlyList<Item>> from) => [.. from.SelectMany(k => k).Where(IsCurrency)];
        foreach (int level in new[] { 1, 2, 5, 13, 15 })
        {
            foreach (var rarity in new[] { MonsterRarity.Normal, MonsterRarity.Magic, MonsterRarity.Rare })
            {
                Assert.DoesNotContain(Found(Kills(Poe2Drops.ForMonster(level, rarity), rarity == MonsterRarity.Normal ? 20000 : 3000)), IsShard);
                Assert.DoesNotContain(Found(Chests(rarity, level, 3000)), IsShard);
            }
        }
        var boss = Found(Kills(Poe2Drops.ForMonster(10, MonsterRarity.Unique), 6000));
        Assert.InRange(boss.Count(IsShard) / (double)boss.Count, 0.03, 0.06);   // 1 of 22
        Assert.All(boss.Where(IsShard), i => Assert.Equal("Metadata/Items/Currency/CurrencyUpgradeMagicToRareShard", TypeOf(i).Id));
        Assert.DoesNotContain(boss, i => TypeOf(i).Id.EndsWith("CurrencyIdentification", StringComparison.Ordinal));   // none of 22
    }

    [Fact]
    public void A_heap_of_gold_gives_gold_only()
    {
        if (Dir is null) return;
        var heaps = (bool high) => Enumerable.Range(0, 2000).Select(seed => Poe2Drops.GoldHeap(new(Types!), new(7, Source: Poe2DropSource.Chest), high, new Random(seed))).ToList();
        Assert.All(heaps(false), h => Assert.True(IsGold(Assert.Single(h))));
        Assert.All(heaps(true), h =>
        {
            Assert.InRange(h.Count, 4, 5);
            Assert.All(h, i => Assert.Equal((true, 0), (IsGold(i), (int)i.StackSize % 3)));
        });
    }

    // ---- The vendors ----

    static readonly string[] Armed = ["One Hand Sword", "Two Hand Sword", "One Hand Mace", "Two Hand Mace", "Warstaff", "Bow", "Crossbow", "Spear", "Dagger", "Talisman"];
    static List<Poe2Shops.Offer> Lines(IReadOnlyList<Poe2Shops.Tab> tabs) => [.. tabs.SelectMany(t => t.Offers).Where(o => !o.Restock)];

    [Fact]
    public void Una_has_22_lines_and_Renly_53_to_55_with_the_recorded_rarities_and_item_levels()
    {
        if (Dir is null) return;
        List<Poe2Shops.Offer> gear = [];
        for (int seed = 0; seed < 60; seed++)
        {
            var una = Poe2Shops.Stock("Metadata/NPC/Four_Act1/Una", Types!, 8, new Random(seed), Mods);
            var renly = Poe2Shops.Stock("Metadata/NPC/Four_Act1/Renly", Types!, 8, new Random(seed), Mods);
            Assert.Equal((1, 22), (una.Count, una.Sum(t => t.Offers.Count)));
            Assert.InRange(renly.Sum(t => t.Offers.Count), 53, 55);
            Assert.DoesNotContain(Lines(renly), o => Types![o.TypeId].ClassName is "Wand" or "Staff" or "Sceptre" or "Focus" or "Amulet" or "Ring");
            Assert.DoesNotContain(Lines(una), o => Armed.Contains(Types![o.TypeId].ClassName));
            gear.AddRange(Lines(una).Concat(Lines(renly)).Where(o => Poe2Items.IsGeneralGearBase(Types![o.TypeId])));
        }
        Assert.Equal(Enumerable.Range(5, 7), gear.Select(o => (int)o.Item!.ItemLevel).Distinct().Order());   // three below to three above
        Assert.InRange(gear.Count(o => o.Item!.Rarity == ItemRarity.Magic) / (double)gear.Count, 0.75, 0.82);   // 286 of 365
        Assert.InRange(gear.Count(o => o.Item!.Rarity == ItemRarity.Rare) / (double)gear.Count, 0.004, 0.025);   // 4 of 365
    }

    [Fact]
    public void A_level_up_keeps_two_fifths_and_none_out_of_the_range()
    {
        if (Dir is null) return;
        int within = 0, kept = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            var old = Poe2Shops.Stock("Metadata/NPC/Four_Act1/Renly", Types!, 8, new Random(seed), Mods);
            var fresh = Lines(Poe2Shops.Refresh(old, "Metadata/NPC/Four_Act1/Renly", Types!, 9, new Random(1000 + seed), Mods));
            Assert.InRange(fresh.Count, 53, 55);
            foreach (var o in Lines(old))
            {
                bool stays = fresh.Any(f => ReferenceEquals(f, o));
                if (o.Item!.ItemLevel < 6) { Assert.False(stays); continue; }   // 24 of 24 went
                within++;
                if (stays) kept++;
            }
        }
        Assert.InRange(kept / (double)within, 0.36, 0.46);   // 62 of 150
    }
}
