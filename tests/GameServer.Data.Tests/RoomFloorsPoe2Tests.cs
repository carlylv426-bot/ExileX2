using GameServer.Data.Terrain.Generation;
using RoomDoodad = GameServer.Data.Terrain.RoomDoodad;

namespace GameServer.Data.Tests;

/// <summary>A room line's fixed height counts from the floor of its room (<see cref="RoomFloors"/>).</summary>
public class RoomFloorsPoe2Tests
{
    const string Statue = "Metadata/Terrain/Gallows/Act4/4_5_1/Objects/GoddessOfJusticeUI", Waypoint = "Metadata/MiscellaneousObjects/Waypoint";

    static PlacedRoom Room(int floor, params RoomDoodad[] lines) =>
        new(new RoomDef("chapel_01.arm", "", new TileKey { Width = 2, Height = 2 }, new RoomSlot[2, 2]) { Doodads = lines }, 3, 4, 2, 2, []) { Floor = floor };

    static GenerationResult Level(IReadOnlyList<PlacedRoom> rooms) => new(null!, null!, null!, [], [new DoodadRecord(0, 0, 10, 10, [], "", rooms)]);

    [Theory]
    // The prison's chapel: the statue's line has -155.938 and the room stands four levels of 16 up; the dais is at 80 units.
    [InlineData(64, -655.938f)]
    [InlineData(0, -155.938f)]
    [InlineData(-20, 0.312f)]
    public void A_lines_fixed_height_counts_from_its_rooms_floor(int floor, float z)
    {
        var (statue, _, _) = Assert.Single(Poe2Objects.RoomLines(Level([Room(floor, new RoomDoodad(17, 26, "a.ao", Statue, FixedHeight: -155.938f))])));
        Assert.Equal((3 * 23 + 17, 4 * 23 + 26), (statue.X, statue.Y));
        Assert.Equal(z, statue.Z, 0.001f);
    }

    [Fact]
    public void A_waypoint_lines_does_too_and_a_line_without_one_stands_on_the_ground()
    {
        var level = Level([Room(24, new RoomDoodad(5, 5, "w.ao", Waypoint, FixedHeight: 10)), Room(24, new RoomDoodad(6, 5, "w.ao", Waypoint))]);
        Assert.Equal([10 - 24 * 7.8125f, float.NaN], AreaObjects.RoomWaypoints(level).Select(w => w.Z));
        Assert.True(float.IsNaN(Poe2Objects.RoomLines(level)[1].Object.Z));
    }

    [Fact]
    public void Levels_become_units_by_the_rooms_own_storey_height()
    {
        Assert.Equal([64, 0, -32], RoomFloors.InUnits([Room(4), Room(0), Room(-2)], 16).Select(r => r.Floor));
        Assert.Equal([0, 0], RoomFloors.InUnits([Room(4), Room(1)], 0).Select(r => r.Floor));
    }
}
