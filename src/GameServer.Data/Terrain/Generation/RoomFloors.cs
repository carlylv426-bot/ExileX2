namespace GameServer.Data.Terrain.Generation;

/// <summary>The height a placed room stands at (room +0x18) and the world height of a room line that has a fixed one, which
/// counts from it (build 27643583). A room is listed with the height its slots are tiled at: a dungeon's with its level
/// (<c>0x14245bcc0</c>, the layout room's +0x12), a fill, overlay or injected one with the height it is given
/// (<c>0x1423fc100</c>, <c>0x1423fdf00</c>). A tile graph's rooms take theirs from the map after the height fix-ups
/// (<see cref="Take"/>). All of them are levels until the tiles' heights become the client's units.</summary>
public static class RoomFloors
{
    /// <summary><c>0x1424b3e50</c>, after the height fix-ups: each room takes the height of the map's entry under one of its
    /// slots, less the slot's own: the last slot, row by row, that brings a tile of its own, else the last one at all. A slot
    /// with no edges whose corners share one ground that takes no height (flag 1 off) is passed over, and so is one without a
    /// corner open to a height.</summary>
    internal static void Take(TileGrid grid, List<PlacedRoom> rooms, TerrainCache files)
    {
        for (int i = 0; i < rooms.Count; i++) rooms[i] = rooms[i] with { Floor = Under(grid, rooms[i], files) };
    }

    static int Under(TileGrid grid, PlacedRoom room, TerrainCache files)
    {
        var def = room.Room;
        bool Open(string? ground) => ground is null || ((files.Ground(ground)?.Flags ?? 0) & 1) != 0;
        RoomSlot? any = null, own = null;
        for (int row = 0; row < def.Slots.GetLength(1); row++)
            for (int col = 0; col < def.Slots.GetLength(0); col++)
            {
                if (def.Slots[col, row] is not { Kind: 'k' or 'f' or 's', Key: { } key } slot || !key.Grounds.Any(Open)) continue;
                any = slot;
                if (key.Grounds.Distinct().Count() > 1 || key.Edges.Any(e => e is not null && files.Edge(e)?.Wildcard != true)) own = slot;
            }
        if ((own ?? any) is not { } at) return 0;
        var (x, y) = Orientation.Map(room.Orientation, at.Column, at.Row, def.Width, def.Height);
        return grid[room.X + x, room.Y + y] is { } entry ? entry.HeightOffset - at.Height : 0;
    }

    /// <summary><c>0x142468e70</c>: levels become the client's units, by the StoreyHeight of the rooms' own master.</summary>
    internal static IReadOnlyList<PlacedRoom> InUnits(IReadOnlyList<PlacedRoom> rooms, int storey) =>
        [.. rooms.Select(r => r.Floor == 0 ? r : r with { Floor = r.Floor * storey })];

    /// <summary>The world z (negative is up) of a line of the room with a fixed height, null for one on the ground: the
    /// line's own less the floor's, 7.8125 a unit (<c>0x142452e50</c>, with the floor <c>0x14245de10</c> reads).</summary>
    public static float? Fixed(this PlacedRoom room, RoomDoodad line) => line.FixedHeight - room.Floor * 7.8125f;
}
