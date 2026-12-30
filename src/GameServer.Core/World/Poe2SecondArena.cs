using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.World;

/// <summary>
/// The Dreadnought's second arena (G2_12, room Boss_Phase2.arm): ground of its own, which only telepad 2 leads to and which holds no checkpoint and no way
/// out. Off with <c>Game_POE2_SECOND_ARENA=0</c>: Jamanra, the Abomination is fought to the end on the first, as before.
/// </summary>
public static class Poe2SecondArena
{
    public static bool Enabled { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_SECOND_ARENA") != "0";

    public const string Area = "G2_12", Boss = "Metadata/Monsters/PerennialKingStage2/PerennialKing",
        Middle = "Metadata/Terrain/Gallows/Act2/2_12_2/Objects/PerennialKingArena2Mid";
    public const int Before = 1, Telepad = 2;

    /// <summary>The deck of the first arena, which two tiles place (DreadnoughtArena_02 and _03.tmd): its aft and its fore half. Both are server_only and the
    /// ground's own tiles hold no mesh there (DreadnoughtArena_01.tgt), so without them the fight is over bare sand.</summary>
    public const string Deck = "Metadata/Terrain/Gallows/Act2/2_12_2/Objects/ArenaCart", DeckFront = "Metadata/Terrain/Gallows/Act2/2_12_2/Objects/ArenaCartFront";

    // Its ground lies within 118 cells of the telepad (seeds 1 to 4); the first arena is over 1200 away.
    const double Cells = 200;

    public static bool Within(IReadOnlyDictionary<int, (int X, int Y)> telepads, int telepad, (int X, int Y) cell) =>
        telepads.TryGetValue(telepad, out var pad) && Math.Max(Math.Abs(pad.X - cell.X), Math.Abs(pad.Y - cell.Y)) <= Cells;

    /// <summary>Where a player who comes back into the area appears: through a town portal opened in the second arena, while he lives, before the first.
    /// His fight starts over there, and nothing leads out of the second.</summary>
    public static (int X, int Y) Entry(string? area, (int X, int Y) arrives, IReadOnlyDictionary<int, (int X, int Y)> telepads, IEnumerable<Poe2Monster> monsters) =>
        area == Area && Within(telepads, Telepad, arrives) && telepads.TryGetValue(Before, out var before)
        && monsters.Any(m => !m.Killed && string.Equals(m.VarietyId, Boss, StringComparison.OrdinalIgnoreCase)) ? before : arrives;
}
