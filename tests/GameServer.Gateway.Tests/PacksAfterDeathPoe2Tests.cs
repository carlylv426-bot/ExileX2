using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Xunit;
using Xunit.Abstractions;

namespace GameServer.Gateway.Tests;

/// <summary>What stands in an area where she wakes after a death. Recorded on the official server, 27 to 29 Dec, 1.0.1: 15 deaths, 11 of them in the
/// Manor Ramparts at one waking place.</summary>
[Collection(SharedState.Name)]
public sealed class PacksAfterDeathPoe2Tests(ITestOutputHelper output, LocalBundles bundles) : SharedState, IClassFixture<LocalBundles>
{
    sealed class LocalWorldTheoryAttribute : TheoryAttribute { public LocalWorldTheoryAttribute() => Skip = RealWorldPoe2Tests.SkipReason; }

    sealed class LocalWorldFactAttribute : FactAttribute { public LocalWorldFactAttribute() => Skip = RealWorldPoe2Tests.SkipReason; }

    static readonly byte[] Resurrect = Convert.FromHexString("006C0000");

    static InstanceSessionPoe2 Session(Poe2Areas.Area area, (int X, int Y) at, IReadOnlyList<Poe2Monster> monsters, bool dies)
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(at.X, at.Y, 100), walkSpeed: 10, area: area, monsters: monsters) { PortalInstance = 7 };
        s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        if (!dies) return s;
        typeof(InstanceSessionPoe2).GetField("_playerLife", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(s, 0);
        s.Handle(Resurrect, 1);
        return s;
    }

    static double Far((int X, int Y) a, Poe2Monster m) => Math.Sqrt(Math.Pow(m.Object.GridX - a.X, 2) + Math.Pow(m.Object.GridY - a.Y, 2));

    /// <summary>One death after the other at one checkpoint: other packs each time, none near her; town and back changes nothing.</summary>
    [LocalWorldTheory]
    [InlineData("G1_2")]
    [InlineData("G1_14")]
    public void Ten_deaths_at_a_checkpoint_bring_new_packs_and_none_beside_her(string id)
    {
        (bool rules, Poe2ProgressionRules.Enabled) = (Poe2ProgressionRules.Enabled, true);
        try
        {
            var area = Poe2Areas.ById(id)!;
            var packs = Poe2MonsterPacks.Load(LocalStage.Of(Poe2MonsterPacks.DefaultPath))[id];
            var varieties = Poe2Monsters.Load(LocalStage.Of(Poe2Monsters.DefaultPath));
            var levels = Poe2Monsters.LoadLevels(LocalStage.Of(Poe2Monsters.DefaultLevelsPath));
            var layout = ServerLevelsPoe2.From(bundles.Generate(id, 1));
            var checkpoints = (layout.Objects ?? []).Where(o => o.Type.EndsWith("/Checkpoint", StringComparison.Ordinal)).Select(o => (o.X, o.Y)).ToList();
            Assert.NotEmpty(checkpoints);
            foreach (var wakes in checkpoints)
            {
                string key = Guid.NewGuid().ToString();
                int roll = 0;
                (IReadOnlyList<Poe2Monster> Monsters, Poe2InstanceMonsters.Visit? Visit) Enter() => Program.Poe2InstanceMonstersFor("test", area, key, TimeSpan.FromMinutes(8),
                    () => Poe2Monsters.InArea(Program.Poe2AreaPacks(packs, layout, wakes, [], null, new Random(roll++)), varieties, area.Level, levels, []));
                var seen = new HashSet<string>();
                for (int death = 0; death < 10; death++)
                {
                    var (monsters, visit) = Enter();
                    string places = string.Join(" ", monsters.Select(m => $"{m.Object.GridX},{m.Object.GridY}"));
                    Assert.True(seen.Add(places), $"death {death}: the same packs again");
                    double nearest = monsters.Min(m => Far(wakes, m));
                    output.WriteLine($"{id} {wakes} death {death}: {monsters.Count} monsters, the nearest {nearest:0} cells away");
                    Assert.True(nearest >= Poe2MonsterPacks.EntryRadius - Poe2MonsterPacks.SpreadRadius - 6, $"death {death}: {nearest:0} cells");
                    Assert.Equal(death == 0 ? key : $"{key}|{death}", Program.Poe2PopulationKey(key));

                    Program.Poe2LeaveInstance(visit, Session(area, wakes, monsters, dies: false));
                    (monsters, visit) = Enter();
                    Assert.Equal(places, string.Join(" ", monsters.Select(m => $"{m.Object.GridX},{m.Object.GridY}")));
                    Program.Poe2LeaveInstance(visit, Session(area, wakes, monsters, dies: true));
                }
            }
        }
        finally { Poe2ProgressionRules.Enabled = rules; }
    }

    /// <summary>The ground kept free round her takes no area's packs away, from its way in and from each of its checkpoints. The numbers go to the file
    /// that LE2_PACK_TABLE names.</summary>
    [LocalWorldTheory, InParts(3)]
    public void No_area_loses_its_packs_to_the_ground_kept_free(int part, int parts)
    {
        var table = Poe2MonsterRarity.Load(LocalStage.Of(Poe2MonsterRarity.DefaultPath)).Areas!;
        var packs = Poe2MonsterPacks.WithLater(Poe2MonsterPacks.Load(LocalStage.Of(Poe2MonsterPacks.DefaultPath)), Poe2MonsterPacks.Load(LocalStage.Of(Poe2MonsterPacks.LaterPath)));
        List<string> wrong = [], lines = [];
        foreach (string id in InPartsAttribute.Of(packs.Keys.Where(id => Poe2Areas.ById(id) is { Town: false }).Order().ToList(), part, parts))
        {
            ServerLevelsPoe2.AreaData layout;
            try { layout = ServerLevelsPoe2.From(bundles.Generate(id, 1)); }
            catch (Exception e) { output.WriteLine($"{id}: not generated ({e.GetType().Name})"); continue; }
            ushort hash = Poe2Areas.ById(id)!.Hash;
            var (exits, objects) = Program.Poe2Layout("local-test", hash, 1, layout);
            var spawn = Program.Poe2Spawn("local-test", 0, hash, exits, objects, layout.Walkable!, layout.Points);
            int wanted = Poe2MonsterPacks.MonstersOf(id, table.GetValueOrDefault(id)?.Monsters ?? 0);
            foreach (var at in new[] { spawn }.Concat((layout.Objects ?? []).Where(o => o.Type.EndsWith("/Checkpoint", StringComparison.Ordinal)).Select(o => (o.X, o.Y))))
            {
                (int Count, double Nearest) Roll(bool on)
                {
                    (bool was, Poe2MonsterPacks.ClearOfEntry) = (Poe2MonsterPacks.ClearOfEntry, on);
                    try
                    {
                        var all = Program.Poe2AreaPacks(packs[id], layout, at, exits, null, new Random(7), monsters: wanted);
                        return (all.Count, all.Count == 0 ? -1 : all.Min(o => Math.Sqrt(Math.Pow(o.X - at.Item1, 2) + Math.Pow(o.Y - at.Item2, 2))));
                    }
                    finally { Poe2MonsterPacks.ClearOfEntry = was; }
                }
                var (before, after) = (Roll(false), Roll(true));
                int far = 0, ground = 0;
                for (int y = 0; y < layout.Height; y += 4)
                    for (int x = 0; x < layout.Width; x += 4)
                        if (layout.Walkable!(x, y)) { ground++; if (Math.Pow(x - at.Item1, 2) + Math.Pow(y - at.Item2, 2) >= 22500) far++; }
                string line = $"{id}\t{at.Item1},{at.Item2}\t{(at == spawn ? "way in" : "checkpoint")}\tnumber {wanted}\tfar ground {100.0 * far / Math.Max(1, ground):0} %\tbefore {before.Count} from {before.Nearest:0}\tafter {after.Count} from {after.Nearest:0}";
                lines.Add(line);
                if (before.Count > 0 && after.Count < before.Count * 0.9) wrong.Add(line);
            }
        }
        if (Environment.GetEnvironmentVariable("LE2_PACK_TABLE") is { Length: > 0 } file) lock (typeof(InPartsAttribute)) File.AppendAllLines(file, lines);
        Assert.True(wrong.Count == 0, string.Join(" | ", wrong));
    }

    /// <summary>Two chests opened and three items left: a death closes the normal chest and takes the items, the magic one stays open with bit 4
    /// (0x11); or all stays. Twice in a row, then town and back, which changes nothing.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_a_death_does_to_opened_chests_and_items_on_the_ground(bool allStays)
    {
        (bool was, Poe2ProgressionRules.AllStaysAfterDeath) = (Poe2ProgressionRules.AllStaysAfterDeath, allStays);
        try
        {
            string[] components = ["Positioned", "BaseEvents", "Animated", "Chest", "Stats", "ObjectMagicProperties"];
            ChestObjectPoe2 Chest(string name, int x, byte rarity) => Poe2Chests.Of(new(name, components), x, 220) with { Rarity = rarity };
            IReadOnlyList<ChestObjectPoe2> chests = [Chest("Normal", 220, 0), Chest("Magic", 230, 1), Chest("Shut", 240, 0)];
            string key = Guid.NewGuid().ToString();
            var ground = new Poe2InstanceItems();
            var area = Poe2Areas.ById("G1_14")!;
            async Task<(InstanceSessionPoe2 Session, Poe2InstanceItems.Visit Visit)> Enter()
            {
                var served = Program.Poe2OpenSinceDeath(key, chests);
                var s = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 100), walkSpeed: 10, area: area, chests: served, openedChests: Program.Poe2OpenedOf(key, served)) { PortalInstance = 7 };
                var visit = new Poe2InstanceItems.Visit(key, s.TakeGroundItems, () => Task.FromResult(true));
                s.LayGroundItems(await ground.Enter(visit, TimeSpan.FromMinutes(8)));
                s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
                return (s, visit);
            }
            void Leave(InstanceSessionPoe2 s, Poe2InstanceItems.Visit visit)
            {
                if (s.LosesByDeath) Program.Poe2CloseChestsAfterDeath(key, s.Chests);
                ground.Leave(visit);
            }
            byte[] Flags(InstanceSessionPoe2 s) => [.. s.Chests.Select(c => c.ChestData()[0])];

            Program.Poe2KeepOpened(key, chests, [0, 1]);
            var (now, at) = await Enter();
            now.LayGroundItems([.. new[] { 1u, 2u, 3u }.Select(n => new WorldItemObjectPoe2(200 + (int)n, 210, new Item(n, ["Base"], 0)))]);
            Assert.Equal([1, 1, 0], Flags(now));
            for (int death = 0; death < 2; death++)
            {
                typeof(InstanceSessionPoe2).GetField("_playerLife", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(now, 0);
                now.Handle(Resurrect, 1);
                Assert.Equal(!allStays, now.LosesByDeath);
                Leave(now, at);
                (now, at) = await Enter();
                Assert.Equal(allStays ? [1, 1, 0] : [0, 0x11, 0], Flags(now));
                if (allStays) continue;
                Assert.Empty(now.TakeGroundItems());
                now.LayGroundItems([new WorldItemObjectPoe2(205, 210, new Item(9, ["Base"], 0))]);   // left in this life
            }
            Leave(now, at);
            (now, at) = await Enter();
            Assert.Equal(allStays ? [1, 1, 0] : [0, 0x11, 0], Flags(now));
            Assert.Equal(allStays ? [1u, 2u, 3u] : [9u], now.TakeGroundItems().Select(i => i.Item.TypeHash));
        }
        finally { Poe2ProgressionRules.AllStaysAfterDeath = was; }
    }

    /// <summary>A group of the level's own monsters lies dead whole when its nearest member is beside the waking place; the drawn packs, a group farther
    /// off, one with a rare and a sleeper live. Those that only change their stance on aggro are no sleepers.</summary>
    [Fact]
    public void A_levels_own_group_beside_her_is_dead_at_first_sight()
    {
        static Poe2Monster At(int x, int y = 200, MonsterRarity rarity = MonsterRarity.Normal, string? via = null) => new("Metadata/Monsters/Zombies/CourtGuardZombieAxe", 1736, 2,
            new MonsterObjectPoe2(x, y, 20, MonsterObjectPoe2.BaseComponents) { Rarity = rarity }, null, null, null) { Emerge = via is null ? null : new("Emerge", 1, 1, false, via) };
        var made = Program.Poe2DeadNearWaking([At(230),   // drawn
            At(252, via: Poe2MonsterEmerge.ViaAggro), At(290, via: Poe2MonsterEmerge.ViaAggro), At(298, 215),   // 52 to 99 cells: the lab's three guards
            At(93), At(60),   // the nearest at 107
            At(200, 250), At(200, 260, MonsterRarity.Rare),
            At(200, 140, via: Poe2MonsterEmerge.ViaTransitionable)], i => i > 0, (200, 200));
        Assert.Equal([false, true, true, true, false, false, false, false, false], made.Select(m => m.Object.Dead));
    }

    /// <summary>Clearfell's three court guard zombies stand 52 to 98 cells from a checkpoint in this level (seen in the lab).</summary>
    [LocalWorldFact]
    public void The_three_guards_by_Clearfells_checkpoint_are_dead_after_a_death_only()
    {
        var area = Poe2Areas.ById("G1_2")!;
        var layout = ServerLevelsPoe2.From(bundles.Generate("G1_2", 9406));
        var (exits, objects) = Program.Poe2Layout("local-test", area.Hash, 9406, layout);
        var wakes = (X: 1166, Y: 1296);
        string key = Guid.NewGuid().ToString();
        IReadOnlyList<Poe2Monster> Guards(string population) => [.. Program.Poe2AreaMonsters("local-test", area.Hash, 9406, objects, layout, wakes, exits, key, populationKey: population)
            .Where(m => m.VarietyId.Contains("/CourtGuardZombie") && Far(wakes, m) < 124)];
        foreach (var m in Guards(key + "|1")) output.WriteLine($"{m.VarietyId} {m.Object.GridX},{m.Object.GridY} {Far(wakes, m):0} dead {m.Object.Dead}");
        Assert.Equal([false, false, false], Guards(key).Select(m => m.Object.Dead));
        Assert.Equal([true, true, true], Guards(key + "|1").Select(m => m.Object.Dead));
    }
}
