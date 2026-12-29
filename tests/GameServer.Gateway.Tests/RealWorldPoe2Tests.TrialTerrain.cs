using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Data.Terrain.Generation;

namespace GameServer.Gateway.Tests;

public sealed partial class RealWorldPoe2Tests
{
    [LocalWorldFact]
    public void Sekhemas_rooms_are_floor_specific_and_do_not_mutate_the_shared_terrain_cache()
    {
        using var manifest = OpenStage(out var stage);
        var types = Poe2QuestObjects.Merge(Poe2ServerObjects.WithLater(
            Poe2ServerObjects.Load(Path.Combine(stage, Poe2ServerObjects.DefaultPath)),
            Poe2ServerObjects.LoadLater(Path.Combine(stage, Poe2ServerObjects.LaterPath)), liveLayoutsOnly: true, []),
            Poe2QuestObjects.Load(Path.Combine(stage, Poe2QuestObjects.DefaultPath)), trials: true);
        var files = new TerrainCache(bundles.Read);
        var ordinary = Poe2Level.Generate(files, bundles.Read, "Sanctum_2", 1);
        foreach (string area in new[] { "Sanctum_1", "Sanctum_2", "Sanctum_3", "Sanctum_4" })
        foreach (uint seed in new uint[] { 1, 2 })
        {
            var level = Poe2TrialTerrain.Generate(files, bundles.Read, area, seed);
            var challenge = Poe2TrialTerrain.BossFloor(level);
            Assert.Equal(area[^1] - '0', challenge.Floor);
            Assert.Equal(area == "Sanctum_2", challenge.Twin != null);
            var placed = Program.SekhemasBossPlacement(challenge);
            Assert.Equal(area == "Sanctum_2" ? 2 : 1, placed.Count);
            Assert.Equal(placed.Count, placed.Select(m => m.Placement).Distinct().Count());
            Assert.NotEqual(challenge.Boss, challenge.Entry);
            Assert.Equal(area, level.Area);
            Assert.Equal(seed, level.Seed);
            Assert.EndsWith($"/Level_{area[^1]}/Rooms/Unique/boss_01.arm", TrialRoom(level).Path);
            Assert.Contains(level.Points, p => p.Name.StartsWith("mapboss", StringComparison.Ordinal));
            Assert.Contains(level.Objects, o => o.Type.EndsWith($"/SanctumAscendancyDeviceFloor{area[^1]}", StringComparison.Ordinal));
            Assert.Contains(level.Objects, o => o.Type.EndsWith("/FloorEndPortal", StringComparison.Ordinal));
            output.WriteLine($"BOSS {area} seed={seed} hash={level.TileHash} cells={level.Walk.Count(c => c != 0)}");
            if (area == "Sanctum_1")
            {
                TrialDevices(bundles.Generate("G2_13", seed), bundles.Generate("Sanctum_1_Foyer_1", seed), types);
                var route = Poe2TrialTerrain.FirstFloor(level);
                var altar = TrialDevice(level, types, "SanctumAscendancyDeviceFloor1");
                Assert.Equal((route.Altar.X, route.Altar.Y), (altar.GridX, altar.GridY));
                var flags = new HashSet<string> { "HaveAscendancy", "AscendancyDevice1Used" };
                var used = altar.ForFlags(flags);
                Assert.Equal(1, used.State("label_description"));
                Assert.Equal(1, used.State("activated"));
                Assert.False(used.Blob().AsSpan().SequenceEqual(altar.ForFlags(new HashSet<string>()).Blob()));
                TrialReach(level, route.RewardLanding, (altar.GridX, altar.GridY), 10);
                TrialReach(level, route.RewardLanding, (route.Exit.X, route.Exit.Y), 6);
                bool Open(int x, int y) => (uint)x < level.Width && (uint)y < level.Height && level.Walk[y * level.Width + x] > 0;
                Assert.True(Open(route.Entry.X, route.Entry.Y));
                Assert.True(Open(route.RewardLanding.X, route.RewardLanding.Y));
                Assert.NotEqual(route.Boss, route.Entry);
                Assert.Equal(route.Boss, GridPath.Route(Open, route.Entry, route.Boss, 0)[^1]);
                output.WriteLine($"ROUTE {route.Entry} → {route.Boss} → {route.RewardLanding}");
                var again = Poe2TrialTerrain.Generate(files, bundles.Read, area, seed);
                Assert.Equal(level.TileHash, again.TileHash);
                Assert.True(level.Walk.AsSpan().SequenceEqual(again.Walk));
            }
            var arena = Poe2TrialTerrain.Generate(files, bundles.Read, area, seed, "arena_01");
            Assert.EndsWith($"/Level_{area[^1]}/Rooms/Arena/arena_01.arm", TrialRoom(arena).Path);
            Assert.True(arena.Walk.AsSpan().IndexOfAnyExcept((byte)0) >= 0);
            Assert.Throws<InvalidDataException>(() => Poe2TrialTerrain.FirstFloor(arena));
        }
        var unchanged = Poe2Level.Generate(files, bundles.Read, "Sanctum_2", 1);
        Assert.Equal(ordinary.TileHash, unchanged.TileHash);
        Assert.True(ordinary.Walk.AsSpan().SequenceEqual(unchanged.Walk));
        Assert.Throws<ArgumentException>(() => Poe2TrialTerrain.Generate(files, bundles.Read, "Sanctum_1", 1, "unknown_room"));
    }

    // The client builds a floor in its foyer (SanctumPlugin): the foyer's own room, then the trial's, then, but for the guardian's, the one it leads into.
    static PlacedArmRoom TrialRoom(Poe2Level level)
    {
        Assert.Contains("/Rooms/Airlock/", level.Rooms[0].Path);
        if (level.Rooms.Count > 2) Assert.Contains("/Rooms/Treasure/", level.Rooms[2].Path);
        Assert.Equal(level.Rooms[1].Path.Contains("/boss_01.") ? 2 : 3, level.Rooms.Count);
        Assert.All(level.Objects, o => Assert.Equal(level.Rooms[1].Path, o.Room ?? level.Rooms[1].Path, ignoreCase: true));
        return level.Rooms[1];
    }

    [LocalWorldTheory]
    [InlineData("Sanctum_1")]
    [InlineData("Sanctum_2")]
    [InlineData("Sanctum_3")]
    [InlineData("Sanctum_4")]
    public void The_client_is_told_the_rooms_a_floor_was_made_with(string area)
    {
        ushort foyer = Assert.Single(Poe2Campaign.WorldAreas(bundles.Read("Data/Balance/WorldAreas.datc64")!), a => a.Id == area + "_Foyer_1").Hash;
        var rows = new RawDat(bundles.Read("Data/Balance/SanctumRooms.datc64")!);
        var hashes = new HashSet<uint>();
        for (uint seed = 1; seed <= 6; seed++)
        {
            var level = bundles.GenerateExpedition(area, seed);
            var told = level.TrialFloor!;
            output.WriteLine($"{area} seed {seed}: 0x{told.Area:x4} plugin 0x{told.Plugin:x4} {Convert.ToHexString([.. told.Rooms])}, {level.Width}x{level.Height}, tile hash {level.TileHash}, {level.Milliseconds} ms");
            Assert.Equal((area, foyer, (ushort)0x20b5), (level.Area, told.Area, told.Plugin));
            // A count, then for each entry the rows of its two rooms, 0xffff for none: only the guardian's stands alone.
            Assert.Equal((8, 1 + 8 * 4), (told.Rooms[0], told.Rooms.Count));
            int[] numbers = [.. Enumerable.Range(0, 16).Select(i => told.Rooms[1 + 2 * i] | told.Rooms[2 + 2 * i] << 8)];
            Assert.Equal(0xffff, numbers[^1]);
            string[] named = [.. numbers[..^1].Select(row => rows.String(row, 8))];
            Assert.EndsWith("/Unique/boss_01.arm", named[^1]);
            Assert.All(Enumerable.Range(0, 7), i => Assert.Contains("/Rooms/Treasure/", named[2 * i + 1]));
            // The foyer's own room first, then those, apart from each other.
            Assert.Contains("/Rooms/Airlock/", level.Rooms[0].Path);
            Assert.Equal(named, level.Rooms.Skip(1).Select(r => r.Path), StringComparer.OrdinalIgnoreCase);
            foreach (var (r, i) in level.Rooms.Select((r, i) => (r, i)))
                Assert.All(level.Rooms.Skip(i + 1), o => Assert.True(r.X + r.Width <= o.X || o.X + o.Width <= r.X || r.Y + r.Height <= o.Y || o.Y + o.Height <= r.Y, $"{r} on {o}"));
            Assert.Equal(level.TileHash, bundles.GenerateExpedition(area, seed).TileHash);
            hashes.Add(level.TileHash);
        }
        Assert.Equal(6, hashes.Count);
        // One room: the guardian's alone.
        var guardian = Poe2TrialTerrain.Generate(bundles.Terrain, bundles.Read, area, 1).TrialFloor!;
        Assert.Equal((foyer, 1, 5), (guardian.Area, guardian.Rooms[0], guardian.Rooms.Count));
    }

    static ServerObjectPoe2 TrialDevice(Poe2Level level, IReadOnlyDictionary<string, Poe2ServerObjects.ObjectType> types, string name)
    {
        var layout = ServerLevelsPoe2.From(level);
        var objects = Poe2Areas.WithTileNpcs(layout.Objects!, layout.TileNpcs);
        var placed = Poe2ServerObjects.InArea(objects, types, []);
        var device = Assert.Single(placed, o => o.TypePath.EndsWith("/" + name, StringComparison.Ordinal));
        Assert.Contains("InteractionAction", device.Components);
        Assert.True(device.Present(new HashSet<string>()));
        Assert.NotEmpty(device.ForFlags(new HashSet<string>()).Blob());
        return device;
    }

    static void TrialReach(Poe2Level level, (int X, int Y) start, (int X, int Y) target, int reach)
    {
        bool Open(int x, int y) => (uint)x < level.Width && (uint)y < level.Height && level.Walk[y * level.Width + x] > 0;
        Assert.True(Open(start.X, start.Y), $"{level.Area} blocked start {start}");
        var end = GridPath.Route(Open, start, target, reach, maxNodes: 100000)[^1];
        int dx = end.X - target.X, dy = end.Y - target.Y;
        Assert.True(dx * dx + dy * dy <= reach * reach, $"{level.Area} seed {level.Seed}, {start} reached {end} for {target}");
    }

    static void TrialDevices(Poe2Level approach, Poe2Level foyer, IReadOnlyDictionary<string, Poe2ServerObjects.ObjectType> types)
    {
        var real = TrialDevice(approach, types, "SanctumRelicDevice");
        var dummy = TrialDevice(approach, types, "SanctumRelicDeviceDummy");
        Assert.Equal((real.GridX, real.GridY), (dummy.GridX, dummy.GridY));
        var key = new HashSet<string> { "SanctumKeyHeldBefore" };
        Assert.Equal(1, dummy.ForFlags(key).State("interactable"));
        key.Add("A2AscendancyQuestBegun");
        Assert.Equal(0, dummy.ForFlags(key).State("visible"));
        var start = Assert.Single(approach.Points, p => p.Name == "default");
        TrialReach(approach, (start.X, start.Y), (real.GridX, real.GridY), 10);

        var entry = Assert.Single(foyer.Points, p => p.Name == "default");
        var door = Assert.Single(foyer.Objects, o => o.Type.EndsWith("/AreaTransition_Sanctum", StringComparison.Ordinal));
        TrialReach(foyer, (entry.X, entry.Y), (door.X, door.Y), 0);
    }
}
