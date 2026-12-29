using GameServer.Core.World;

namespace GameServer.Data.Terrain.Generation;

/// <summary>The floors of the Trial of the Sekhemas with rooms the server chooses. The client is told the same rooms in 0x1e
/// (<see cref="Poe2Level.TrialFloor"/>) and builds them beside the floor's first foyer (<see cref="SanctumEntry"/>), so the generator does too.
/// Ordinary level requests never select this layout.</summary>
public static partial class Poe2TrialTerrain
{
    /// <summary>What the client must be told to build a floor: the foyer to enter instead of the floor (Sanctum_1 to Sanctum_4 are not
    /// in SanctumAirlocks, and the client's plugin throws in any other area), the plugin's TerrainPlugins hash and its bytes
    /// (<see cref="SanctumEntry.Data"/>).</summary>
    public sealed record FloorMessage(ushort Area, ushort Plugin, IReadOnlyList<byte> Rooms);

    const string PluginName = "SanctumPlugin";

    /// <summary>Use a floor's local SanctumRooms entry by file stem, e.g. arena_01. Choosing the floor,
    /// serving the zone and issuing rewards all remain caller responsibilities.</summary>
    public static Poe2Level Generate(TerrainCache files, Func<string, byte[]?> read, string areaId, uint seed, string room = "boss_01")
        => GenerateRooms(files, read, areaId, seed, [room]);

    /// <summary>The floor with every room of the local sequence and the guardian's.</summary>
    public static Poe2Level GenerateExpedition(TerrainCache files, Func<string, byte[]?> read, string areaId, uint seed)
        => GenerateRooms(files, read, areaId, seed, [.. Plan(areaId).Select(c => c.Name), "boss_01"]);

    static string Foyer(string areaId) => areaId + "_Foyer_1";

    static void CheckFloor(string areaId)
    {
        if (areaId is not ("Sanctum_1" or "Sanctum_2" or "Sanctum_3" or "Sanctum_4"))
            throw new ArgumentOutOfRangeException(nameof(areaId), "Expected a numbered Sanctum floor");
    }

    static RawDat Table(Func<string, byte[]?> read, string name) =>
        new(read($"Data/Balance/{name}.datc64") ?? read($"Data/{name}.datc64") ?? throw new FileNotFoundException($"{name}.datc64"));

    // The room each encounter's way out leads to, on every floor: without one the way ends at the subgraph's side and is closed, and a gauntlet's
    // goal lies in it. The barest of the treasure rooms; the server puts nothing there.
    const string Beyond = "treasure_chest_bronze";

    static IReadOnlyList<SanctumEntry> Rooms(TerrainCache files, Func<string, byte[]?> read, string areaId, IReadOnlyList<string> names)
    {
        var rooms = Table(read, "SanctumRooms");
        string folder = $"Metadata/Terrain/Gallows/Leagues/Sanctum/Level_{areaId[^1]}/Rooms/";
        SanctumRoom Room(string name)
        {
            int row = rooms.Find(r =>
            {
                string file = rooms.String(r, 8);
                return file.StartsWith(folder, StringComparison.OrdinalIgnoreCase)
                    && Path.GetFileName(file).Equals(name + ".arm", StringComparison.OrdinalIgnoreCase);
            });
            if (row < 0) throw new ArgumentException($"Unknown trial room for {areaId}", nameof(names));
            string path = rooms.String(row, 8);
            var arm = DungeonRoomSet.Parse(files, path, 1, 1) ?? throw new FileNotFoundException(path);
            if (string.IsNullOrEmpty(arm.Tag)) throw new InvalidDataException($"Missing room tag for {path}");
            return new SanctumRoom(row, arm.Tag, arm.Width, arm.Height, rooms.I32(row, 0x48));
        }
        return [.. names.Select(name => new SanctumEntry(areaId, Room(name), name.StartsWith("boss", StringComparison.Ordinal) ? null : Room(Beyond)))];
    }

    private static Poe2Level GenerateRooms(TerrainCache files, Func<string, byte[]?> read, string areaId, uint seed, IReadOnlyList<string> names)
    {
        CheckFloor(areaId);
        foreach (string room in names)
        {
            ArgumentException.ThrowIfNullOrEmpty(room);
            if (room.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
                throw new ArgumentException("Expected a room file stem", nameof(names));
        }
        var chosen = Rooms(files, read, areaId, names);
        var plugins = Table(read, "TerrainPlugins");
        int plugin = plugins.Find(r => plugins.String(r, 0) == PluginName);
        if (plugin < 0) throw new InvalidDataException($"No {PluginName} in TerrainPlugins");
        var foyer = Poe2Level.LoadArea(read, Foyer(areaId));
        var level = Poe2Level.GenerateArea(files, read, foyer with { SanctumRooms = chosen }, seed, false) with
        {
            Area = areaId, TrialFloor = new(foyer.Hash16, plugins.U16(plugin, 8), SanctumEntry.Data(chosen))
        };
        if (TrialRooms(level).Count() != chosen.Count)
            throw new InvalidDataException($"Not every requested room was placed in {areaId}");
        IReadOnlyList<Poe2PlacedObject> Trial(IReadOnlyList<Poe2PlacedObject> objects) => [.. objects.Where(o => o.Room is null || IsTrial(o.Room))];
        return level with
        {
            Objects = Trial(level.Objects), QuestTiles = Trial(level.QuestTiles), TileNpcs = Trial(level.TileNpcs),
            TileChests = Trial(level.TileChests), TileSpawners = Trial(level.TileSpawners)
        };
    }

    /// <summary>The level's rooms without the foyer's own and those the encounters lead into.</summary>
    static IEnumerable<PlacedArmRoom> TrialRooms(Poe2Level level) => level.Rooms.Where(r => IsTrial(r.Path));

    static bool IsTrial(string room) => !room.Contains("/Rooms/Airlock/", StringComparison.OrdinalIgnoreCase)
        && !room.Contains("/Rooms/Treasure/", StringComparison.OrdinalIgnoreCase);

    public sealed record BossRoomRoute((int X, int Y) Entry, (int X, int Y) Boss, (int X, int Y) RewardLanding,
        Poe2PlacedObject Altar, Poe2PlacedObject Exit, int Floor, (int X, int Y)? Twin);

    /// <summary>Resolve the first arena's boss-side pad and reward approach from this instance. The terrain
    /// alone does not lock the altar or exit. Both interactions must check completion independently.</summary>
    public static BossRoomRoute FirstFloor(Poe2Level level) => level.Area == "Sanctum_1"
        ? BossFloor(level) : throw new InvalidDataException("Expected the first Sekhemas boss room");

    public static BossRoomRoute BossFloor(Poe2Level level)
    {
        int floor = level.Area switch
        {
            "Sanctum_1" => 1, "Sanctum_2" => 2, "Sanctum_3" => 3, "Sanctum_4" => 4,
            _ => throw new InvalidDataException("Unsupported trial area")
        };
        string room = $"Metadata/Terrain/Gallows/Leagues/Sanctum/Level_{floor}/Rooms/Unique/boss_01.arm";
        const string objects = "Metadata/Terrain/Gallows/Leagues/Sanctum/Objects/";
        if (TrialRooms(level).Count() is not (1 or 8) || level.Rooms.Count(r => room.Equals(r.Path, StringComparison.OrdinalIgnoreCase)) != 1
            || level.Width <= 0 || level.Height <= 0 || (long)level.Width * level.Height != level.Walk.Length)
            throw new InvalidDataException("Expected the designated Sekhemas boss room");

        bool Open(int x, int y) => (uint)x < level.Width && (uint)y < level.Height && level.Walk[y * level.Width + x] > 0;
        bool Connected((int X, int Y) a, (int X, int Y) b) =>
            GridPath.Route(Open, a, b, stop: 0) is [.., var end] && end == b;
        Poe2PlacedObject Device(string type) => level.Objects.Where(o => o.Type == objects + type).ToArray() is [var device]
            && room.Equals(device.Room, StringComparison.OrdinalIgnoreCase)
            ? device : throw new InvalidDataException($"Missing or ambiguous trial object {type}");

        (int X, int Y) Spawn(string tag) =>
            level.Points.Where(p => p.Name == tag).ToArray() is [var spawn] &&
                room.Equals(spawn.Room, StringComparison.OrdinalIgnoreCase) && Open(spawn.X, spawn.Y)
                ? (spawn.X, spawn.Y) : throw new InvalidDataException($"No unique walkable {tag}");
        var boss = Spawn(floor <= 2 ? "mapboss1" : "mapboss");
        (int X, int Y)? twin = floor == 2 ? Spawn("mapboss2") : null;
        if (twin is { } other && (other == boss || !Connected(boss, other)))
            throw new InvalidDataException("The two sentinel spawns must be distinct and connected");
        var pad = level.Points.Where(p => p.Name == "telepad" && room.Equals(p.Room, StringComparison.OrdinalIgnoreCase)
                && (p.X, p.Y) != boss && Open(p.X, p.Y))
            .OrderBy(p => Distance(p.X - boss.X, p.Y - boss.Y)).FirstOrDefault(p => Connected((p.X, p.Y), boss))
            ?? throw new InvalidDataException("No reachable arena pad");
        var altar = Device($"SanctumAscendancyDeviceFloor{floor}");
        var exit = Device("FloorEndPortal");
        var reward = Approaches(altar)[0];
        // The rocks behind the portal can enclose a few open cells as near to it as the arena's.
        var end = Approaches(exit).Cast<(int X, int Y)?>().FirstOrDefault(c => Connected(c!.Value, reward))
            ?? throw new InvalidDataException("Unreachable trial exit");
        // Later devices are absent from the staged object catalogue. The existing floor
        // portal handles onward travel/reward instead. Keep an explicit click to leave.
        if (floor > 1)
        {
            var path = GridPath.Route(Open, end, reward, stop: 0);
            reward = path.FirstOrDefault(p => Math.Max(Math.Abs(p.X - exit.X), Math.Abs(p.Y - exit.Y)) >= 14, reward);
        }
        return new((pad.X, pad.Y), boss, reward, altar, exit, floor, twin);

        static long Distance(long dx, long dy) => dx * dx + dy * dy;

        // The centres of both devices are obstructed. Stay within interaction range, even when another
        // component of the floor is walkable farther from the object.
        (int X, int Y)[] Approaches(Poe2PlacedObject device)
        {
            const int reach = 10;
            var candidates = from x in Enumerable.Range(device.X - reach, 2 * reach + 1)
                             from y in Enumerable.Range(device.Y - reach, 2 * reach + 1)
                             let d = Distance(x - device.X, y - device.Y)
                             where d <= reach * reach && Open(x, y)
                                 && (Open(x - 1, y) || Open(x + 1, y) || Open(x, y - 1) || Open(x, y + 1))
                             orderby d
                             select (x, y);
            return candidates.ToArray() is { Length: > 0 } found ? found : throw new InvalidDataException($"No landing near {device.Type}");
        }
    }
}
