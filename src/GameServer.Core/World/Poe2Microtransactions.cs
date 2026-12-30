using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.World;

/// <summary>
/// The microtransactions the in-game shop can sell (PORTING-POE2.md, wave 56), from data/poe2/mtx.json
/// (scripts/re/poe2/mtx.py): MtxTypes rows that have an MtxTypeGameSpecific row, by their shop id (MtxTypes column 18,
/// the id the web catalogue gives the item and a purchase, C→S 0x140, names). An owned one is sent as a record with its
/// HASH32 (S→C 0x227). Bundles and mystery boxes are not MtxTypes rows: the server does not know their contents.
/// </summary>
public sealed class Poe2Microtransactions
{
    public sealed record Mtx(string Id, int Row, uint Hash, string Name)
    {
        /// <summary>A name that marks the developers' own entry: "[DNT]", "[DNT-UNUSED]" and any other "[DNT", or "DO NOT USE".</summary>
        public bool Placeholder => Name.Contains("[DNT", StringComparison.OrdinalIgnoreCase) || Name.Contains("DO NOT USE", StringComparison.OrdinalIgnoreCase);
    }

    public const string DefaultPath = "data/poe2/mtx.json";

    readonly IReadOnlyDictionary<string, Mtx> _byId;
    readonly IReadOnlyDictionary<uint, Mtx> _byHash;

    /// <summary>The table without its placeholders (<see cref="Mtx.Placeholder"/>): what it does not hold is not sold, given or listed,
    /// also not to an account that owns it from before.</summary>
    public Poe2Microtransactions(IEnumerable<Mtx> rows)
    {
        var byId = new Dictionary<string, Mtx>(StringComparer.Ordinal);
        var byHash = new Dictionary<uint, Mtx>();
        foreach (var m in rows)
        {
            if (m.Placeholder) continue;
            if (m.Id.Length > 0) byId.TryAdd(m.Id, m);
            byHash.TryAdd(m.Hash, m);
        }
        (_byId, _byHash) = (byId, byHash);
    }

    public static readonly Poe2Microtransactions Empty = new([]);

    public int Count => _byHash.Count;

    /// <summary>Every microtransaction in the table (across global, PoE2, regional, console, and promo rows).</summary>
    public IEnumerable<Mtx> All => _byHash.Values;

    /// <summary>The microtransaction a shop item id grants, or null. A guild item ("GuildVaalCacheStashSkin") is the same
    /// microtransaction as the personal one without the prefix when MtxTypes has no row of its own for it.</summary>
    public Mtx? Find(string shopId)
    {
        if (shopId.Length == 0) return null;
        if (_byId.TryGetValue(shopId, out var exact)) return exact;
        if (!shopId.StartsWith("Guild", StringComparison.Ordinal)) return null;
        if (_byId.TryGetValue(shopId[5..], out var personal)) return personal;

        // Only this 1.0.1 guild offer spells "Masters" with a capital M. Both catalogue
        // offers name the same HASH32. Keep the general lookup ordinal and case-sensitive.
        return shopId == "GuildTheForgeMastersMapDevice" &&
            _byId.TryGetValue("TheForgemastersMapDevice", out var device) &&
            device.Hash == 3311923916u && ByHash(device.Hash) == device ? device : null;
    }

    public Mtx? ByHash(uint hash) => _byHash.GetValueOrDefault(hash);

    /// <summary>The owned record of a microtransaction: id = its MtxTypes row + 1 (the record's own key, unique per
    /// row; PoE1's MtxCatalog does the same), its HASH32, empty name and description (the client names it from its
    /// own tables).</summary>
    public static InstanceMicrotransactions.Record Record(Mtx m) => new(m.Hash, (uint)m.Row + 1);

    /// <summary>The table in <paramref name="path"/>, or <see cref="Empty"/> without the file.</summary>
    public static Poe2Microtransactions Load(string path = DefaultPath)
    {
        if (!File.Exists(path)) return Empty;
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return new([.. doc.RootElement.EnumerateArray().Select(e => new Mtx(e.GetProperty("id").GetString() ?? "",
            e.GetProperty("row").GetInt32(), e.GetProperty("hash").GetUInt32(),
            e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : ""))]);
    }
}
