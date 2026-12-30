using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using GameServer.Data.Terrain.Generation;
using Xunit;

namespace GameServer.Gateway.Tests;

/// <summary>For a change of the level generator: writes what every area's level is, to compare before and after with
/// scripts/re/levelgen/compare_levels.py (Agents/docs/re/011-level-generation.md, "Comparing before and after").</summary>
[Collection("Private campaign")]
public sealed class LevelComparisonPoe2Tests(LocalBundles bundles) : IClassFixture<LocalBundles>
{
    const string Out = "LE2_LEVELS_OUT";

    sealed class ComparisonFactAttribute : FactAttribute
    {
        public ComparisonFactAttribute() => Skip = RealWorldPoe2Tests.SkipReason
            ?? (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Out)) ? $"Set {Out} to a file to write every area's level." : null);
    }

    static string Hash(byte[]? b) => b is null ? "-" : Convert.ToHexString(SHA256.HashData(b))[..16];
    static string Hash(IEnumerable<string> lines) => Hash(Encoding.UTF8.GetBytes(string.Join('\n', lines)));

    // The campaign's areas on seeds 1 to 3, every other one on seed 1. A level that stops is written too.
    [ComparisonFact]
    public void Write_every_areas_level()
    {
        var areas = new RawDat(bundles.File("Data/Balance/WorldAreas.datc64") ?? bundles.File("Data/WorldAreas.datc64")!);
        using var w = new StreamWriter(Environment.GetEnvironmentVariable(Out)!);
        w.WriteLine("L\tarea\tseed\tsize\ttile hash\twalk\tprojectile\tground\tobjects\tpoints\trooms\tdoodads\thulls");
        for (int r = 0; r < areas.Count; r++)
        {
            string id = areas.String(r, 0);
            for (uint seed = 1; seed <= (id.StartsWith('G') ? 3u : 1u); seed++)
                try
                {
                    var l = bundles.Generate(id, seed);
                    List<Poe2PlacedObject> all = [.. l.Objects ?? [], .. l.TileNpcs, .. l.TileChests, .. l.TileSpawners, .. l.QuestTiles];
                    w.WriteLine(string.Join('\t', "L", id, seed, $"{l.Width}x{l.Height}", l.TileHash, Hash(l.Walk), Hash(l.Projectile),
                        Hash(l.Heights is { } ground ? MemoryMarshal.AsBytes(ground.AsSpan()).ToArray() : null),
                        Hash(all.Select(o => $"{o.Type}|{o.Model}|{o.Room}|{o.X}|{o.Y}|{o.Rotation}|{o.Height is null}")),
                        Hash(l.Points.Select(p => p.ToString())), Hash(l.Rooms.Select(o => o.ToString())), l.Doodads, l.Hulls.Count));
                    foreach (var o in all.Where(o => o.Height is not null)) w.WriteLine(string.Join('\t', "H", id, seed, o.Type, o.Room, o.X, o.Y, o.Height));
                }
                catch (Exception e) { w.WriteLine(string.Join('\t', "L", id, seed, $"stops: {e.GetType().Name} {Hash([e.Message])}")); }
        }
    }
}
