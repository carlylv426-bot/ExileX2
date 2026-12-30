using System.Text.Json;

namespace GameServer.Core.World;

/// <summary>How a monster cries out when it goes for the player (data/poe2/monster-cries.json, scripts/re/poe2/monster_cries.py: MonsterVarieties'
/// AggroAudio and its row of MonsterAggroAudio).</summary>
public sealed class Poe2MonsterCries(IReadOnlyDictionary<string, Poe2MonsterCries.Cry> cries)
{
    public const string DefaultPath = "data/poe2/monster-cries.json";

    /// <summary><paramref name="Row"/> of MonsterAggroAudio; <paramref name="Chance"/> that it cries; <paramref name="LineShare"/>: how often a cry is one of
    /// its spoken <paramref name="Lines"/>, not its sound.</summary>
    public sealed record Cry(ushort Row, double Chance, double LineShare, int Lines);

    sealed record File_(Dictionary<string, double[]>? Varieties);

    public static readonly Poe2MonsterCries Empty = new(new Dictionary<string, Cry>());

    public Cry? Of(string variety) => cries.GetValueOrDefault(variety);

    static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static Poe2MonsterCries Parse(string json) => JsonSerializer.Deserialize<File_>(json, Options) is { Varieties: { } all }
        ? new(all.ToDictionary(p => p.Key, p => new Cry((ushort)p.Value[0], p.Value[1], p.Value[2], (int)p.Value[3]), StringComparer.OrdinalIgnoreCase)) : Empty;

    public static Poe2MonsterCries Load(string path = DefaultPath) => File.Exists(path) ? Parse(File.ReadAllText(path)) : Empty;

    static readonly Lazy<Poe2MonsterCries> Shared = new(() => Load());

    /// <summary>The table at <see cref="DefaultPath"/>, loaded once.</summary>
    public static Poe2MonsterCries Default => Shared.Value;
}
