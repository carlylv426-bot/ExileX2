using GameServer.Data.Terrain.Generation;

namespace GameServer.Data.Tests;

public class Poe2TrialRoomTerrainTests
{
    const string Folder = "Metadata/Terrain/Gallows/Leagues/Sanctum/Level_1/Rooms/";
    const string Objects = "Metadata/Terrain/Gallows/Leagues/Sanctum/Objects/";

    private static Poe2Level Map()
    {
        var rooms = new List<PlacedArmRoom>();
        var points = new List<Poe2RoomPoint>();
        var markers = new List<Poe2PlacedObject>();
        string[] names = ["Arena/arena_01", "Explore/explore_01", "Ritual/ritual_01", "Lair/lair_01",
            "Gauntlet/gauntlet_01", "Arena/arena_02", "Ritual/ritual_02", "Unique/boss_01"];
        var walk = new byte[800 * 40];
        for (int i = 0; i < names.Length; i++)
        {
            string room = Folder + names[i] + ".arm";
            int x = 100 * i;
            rooms.Add(new(room, x, 0, 90, 40, 0));
            for (int y = 2; y < 32; y++)
                Array.Fill(walk, (byte)1, y * 800 + x + 5, 80);
            points.Add(new("telepad", x + 8, 12, 0, room));
            points.Add(new("", x + 54, 12, 0, room));
            void Mark(string name, int offset) => markers.Add(new(Objects + name, null, room, x + offset, 12, 0));
            if (i is 0 or 5)
            {
                Mark("SanctumEncounterTimer", 50);
                Mark("SanctumEncounterTimerLever", 56);
                Mark("Spawners/SanctumSpawnerFloor1_Arena_General_01", 62);
            }
            if (i == 1)
            {
                Mark("HourglassLethal", 75);
                Mark("HourglassLethal", 38);
            }
            if (i is 2 or 6)
            {
                Mark("PortalRitual", 50);
                Mark("PortalRitual", 78);
                Mark("Spawners/SanctumSpawnerFloor1_Ritual_01", 60);
            }
            if (i == 3)
            {
                Mark("SanctumEncounterKillCounter", 46);
                Mark("Spawners/SanctumSpawnerFloor1_Lair_Rare_01", 62);
            }
            if (i == 4)
            {
                Mark("SanctumGenericLever", 50);
                Mark("SanctumProxGoal", 79);
            }
        }
        return new("Sanctum_1", 1, 800, 40, walk, markers, rooms, new Dictionary<string, Poe2Entrance>(), 0, 0, [])
            { Points = points };
    }

    [Fact]
    public void Repeated_room_kinds_keep_their_own_spawns_and_a_blocked_timer_uses_a_nearby_landing()
    {
        var map = Map();
        map.Walk[12 * map.Width + 50] = 0;
        var rooms = Poe2TrialTerrain.ExpeditionRooms(map);
        Assert.Equal(7, rooms.Count);
        Assert.NotEqual((50, 12), rooms[0].Centre);
        Assert.Equal((62, 12), Assert.Single(rooms[0].Spawns));
        Assert.Equal((562, 12), Assert.Single(rooms[5].Spawns));
        Assert.Equal((138, 12), rooms[1].Centre);
        Assert.Equal((175, 12), rooms[1].Exit);
        Assert.All(rooms, room => Assert.Equal(room.Exit, room.Waypoints[^1]));
    }

    [Fact]
    public void Unreachable_or_wrong_room_objectives_cannot_be_replaced_by_another_rooms_markers()
    {
        var map = Map();
        var bad = map.Objects[0] with { Room = map.Rooms[5].Path };
        Assert.Throws<InvalidDataException>(() =>
            Poe2TrialTerrain.ExpeditionRooms(map with { Objects = [bad, .. map.Objects.Skip(1)] }));
        Assert.Throws<InvalidDataException>(() =>
            Poe2TrialTerrain.ExpeditionRooms(map with { Rooms = [.. map.Rooms.Skip(1)] }));
        Assert.Throws<InvalidDataException>(() => Poe2TrialTerrain.ExpeditionRooms(map with { Area = "Sanctum_2" }));
        for (int y = 0; y < map.Height; y++) map.Walk[map.Width * y + 25] = 0;
        Assert.Throws<InvalidDataException>(() => Poe2TrialTerrain.ExpeditionRooms(map));
    }

    // The client builds a floor beside its foyer's own room, and an encounter leads into a treasure room: neither is a trial room.
    [Theory]
    [InlineData("Airlock/airlock_01")]
    [InlineData("Treasure/treasure_chest_bronze")]
    public void The_rooms_beside_the_trials_do_not_count(string name)
    {
        var map = Map();
        var other = map.Rooms[0] with { Path = Folder + name + ".arm", X = 795, Y = 0, Width = 5 };
        Assert.Equal(7, Poe2TrialTerrain.ExpeditionRooms(map with { Rooms = [other, .. map.Rooms, other] }).Count);
        Assert.Throws<InvalidDataException>(() => Poe2TrialTerrain.ExpeditionRooms(map with { Rooms = [other, .. map.Rooms.Skip(1)] }));
    }

    // SanctumPlugin's (1.0.1): bytes read at 0x142b847c0, rooms set side by side at 0x1422a8880, graph made at 0x1422a8250.
    [Theory]
    [InlineData(1, 0, 0, 1, 4)]
    [InlineData(0, 0, 0, 0, 4)]
    [InlineData(0, 3, 3, 0, 7)]   // the first one moves
    [InlineData(3, 0, 0, 3, 5)]   // the second one reaches past it
    public void Rooms_are_told_by_their_rows_and_replace_the_floors_graph(int way, int otherWay, int y, int otherY, int height)
    {
        var alone = new SanctumEntry("Sanctum_1", new(0x01bc, "boss", 7, 3, 1));
        var pair = new SanctumEntry("Sanctum_1", new(28, "gauntlet", 3, 4, way), new(48, "chest", 1, 2, otherWay));
        Assert.Equal([2, 0xbc, 1, 0xff, 0xff, 28, 0, 48, 0], SanctumEntry.Data([alone, pair]));
        static (string, int, int, int)[] Nodes(TileGraph g) => [.. g.Nodes.Select(n => (n.Tag, n.X, n.Y, (int)n.Orientation))];
        var graph = new TileGraph { Width = 6, Height = 4, Nodes = [new GraphNode { Tag = "land" }, new GraphNode { X = 23 }] };
        graph.Edges.Add(new());
        alone.Graph(graph);
        Assert.Equal([("boss", 0, 0, 0)], Nodes(graph));
        Assert.Equal((7, 3), (graph.Width, graph.Height));
        Assert.Empty(graph.Edges);
        pair.Graph(graph);
        Assert.Equal([("gauntlet", 0, y * 23, 0), ("chest", 3 * 23, otherY * 23, 0)], Nodes(graph));
        Assert.Equal((4, height), (graph.Width, graph.Height));
    }

    [Fact]
    public void An_expedition_never_loads_an_unrelated_area()
    {
        byte[]? NoRead(string _) => throw new InvalidOperationException();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Poe2TrialTerrain.GenerateExpedition(new TerrainCache(NoRead), NoRead, "G2_13", 1));
    }
}
