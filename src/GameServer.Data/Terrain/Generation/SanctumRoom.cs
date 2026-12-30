namespace GameServer.Data.Terrain.Generation;

/// <summary>A room of SanctumRooms: its row, its .arm's tag (by which the generator picks it), its size in room units, and the unit of its side
/// where its way to the other room of a pair is (+0x48).</summary>
internal sealed record SanctumRoom(int Row, string Tag, int Width, int Height, int Way);

/// <summary>
/// A part of a floor of the Trial of the Sekhemas as SanctumPlugin builds it (1.0.1, build 27643583; made at 0x14219e9c0, vtable 0x143ab2f78). The
/// server names its rooms in 0x1e by their SanctumRooms rows. The plugin runs only in an area of SanctumAirlocks (the foyers) and adds, for each
/// entry of the server's list, the rooms' floor (SanctumRooms, SanctumFloors, WorldAreas) as a sub-area of that level (0x1422a84b0): a subgraph beside
/// the foyer, of the rooms' own size.
/// </summary>
/// <param name="Floor">The floor's world area (Sanctum_1 to Sanctum_4).</param>
/// <param name="First">The encounter.</param>
/// <param name="Second">The room to its right, into which the first one's way out leads (the official treasure rooms); a guardian's room has none.</param>
internal sealed record SanctumEntry(string Floor, SanctumRoom First, SanctumRoom? Second = null)
{
    // 0x1422a8880: side by side, one of them moved along y so that the ways meet.
    int FirstY => Second is null ? 0 : Math.Max(0, Second.Way - First.Way);
    int SecondY => Second is null ? 0 : Math.Max(0, First.Way - Second.Way);

    /// <summary>The subgraph's size in room units.</summary>
    public int Width => First.Width + (Second?.Width ?? 0);
    public int Height => Math.Max(First.Height + FirstY, (Second?.Height ?? 0) + SecondY);

    /// <summary><c>0x1422a8250</c>: the floor's graph emptied, of the rooms' size, with a node for each room and no way between them.</summary>
    public void Graph(TileGraph graph)
    {
        const int cell = 23;
        graph.Edges.Clear();
        graph.Nodes = [new GraphNode { Y = FirstY * cell, Tag = First.Tag, Orientation = 0 }];
        if (Second is not null) graph.Nodes.Add(new GraphNode { X = First.Width * cell, Y = SecondY * cell, Tag = Second.Tag, Orientation = 0 });
        (graph.Width, graph.Height) = (Width, Height);
    }

    /// <summary>The plugin's bytes in 0x1e (read at 0x142b847c0): a u8 count, then for each entry the SanctumRooms rows of its first and
    /// its second room, little-endian. A number past the table is no room.</summary>
    public static byte[] Data(IReadOnlyList<SanctumEntry> entries) =>
        [checked((byte)entries.Count), .. entries.SelectMany(e => new[] { e.First.Row, e.Second?.Row ?? 0xffff }).SelectMany(r => new[] { (byte)r, (byte)(r >> 8) })];
}
