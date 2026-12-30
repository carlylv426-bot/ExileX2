using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.World;

/// <summary>
/// The totem walls below the Eye of Hinekora (G4_4_1, G4_4_2, G4_4_3; WORLD-46).
/// From the client's .ot files (build 27643583):
/// <list type="bullet">
/// <item><c>TotemWall</c> (<c>Metadata/Terrain/Gallows/Act4/4_4_1/Objects/TotemWall</c>): Positioned (<c>object_size = 0</c>,
/// <c>blocking = false</c>, <c>serialise_position = true</c>), BaseEvents (<c>server_only = true</c>), Animated, StateMachine
/// (<c>epk</c>, <c>minion_count</c>, <c>disabled</c>), Preload. Client StateMachine plays <c>turn_off</c>/<c>off_idle</c>
/// at <c>epk = 1</c> and <c>spawning_burst</c>/<c>spawning_idle</c> at <c>epk = 2</c>.</item>
/// <item><c>TotemWall_Trigger</c> (<c>Metadata/Terrain/Gallows/Act4/4_4_1/Objects/TotemWall_Trigger</c>): Positioned
/// (<c>object_size = 0</c>, <c>blocking = false</c>), BaseEvents (<c>server_only = true</c>, <c>no_serialise = true</c>).
/// Never serialized to the client; server-side proximity trigger paired with its nearest <c>TotemWall</c>.</item>
/// </list>
/// </summary>
public static class Poe2TotemWalls
{
    public const string Wall = "Metadata/Terrain/Gallows/Act4/4_4_1/Objects/TotemWall";
    public const string Trigger = "Metadata/Terrain/Gallows/Act4/4_4_1/Objects/TotemWall_Trigger";

    public const string EpkState = "epk";
    public const string MinionCountState = "minion_count";
    public const string DisabledState = "disabled";

    /// <summary>Client .ot epk state values: 2 = raised/active (<c>spawning_burst</c>/<c>spawning_idle</c>),
    /// 1 = lowered/turned off (<c>turn_off</c>/<c>off_idle</c>).</summary>
    public const int EpkOff = 1, EpkActive = 2;

    /// <summary>Fallback trigger radius in grid cells when <c>TotemWall_Trigger</c>'s <c>object_size</c> is 0.</summary>
    public const int DefaultTriggerRadius = 20;

    /// <summary>One proximity trigger paired with its own totem wall.</summary>
    public sealed record TriggerZone(string Key, int X, int Y, int Radius, int WallX, int WallY);

    public static bool IsWall(string type) => string.Equals(type, Wall, StringComparison.OrdinalIgnoreCase);
    public static bool IsTrigger(string type) => string.Equals(type, Trigger, StringComparison.OrdinalIgnoreCase);

    /// <summary>Stable key for one trigger placement inside an instance.</summary>
    public static string TriggerKey(int x, int y) => $"{Trigger}@{x},{y}";

    /// <summary>Trigger radius from the type's <c>object_size</c>, falling back to <see cref="DefaultTriggerRadius"/> when 0.</summary>
    public static int RadiusOf(Poe2ServerObjects.ObjectType? triggerType) =>
        triggerType?.Interaction is { Size: > 0 } k ? k.Size : DefaultTriggerRadius;

    /// <summary>Pairs every <c>TotemWall_Trigger</c> placement with its nearest <c>TotemWall</c> object.</summary>
    public static IReadOnlyList<TriggerZone> TriggersFor(
        IReadOnlyList<(int X, int Y)> triggers,
        IReadOnlyList<ServerObjectPoe2> walls,
        int radius = DefaultTriggerRadius)
    {
        var list = new List<TriggerZone>();
        var wallObjects = walls.Where(o => IsWall(o.TypePath)).ToList();
        if (wallObjects.Count == 0) return list;
        int r = radius > 0 ? radius : DefaultTriggerRadius;
        foreach (var (tx, ty) in triggers)
        {
            ServerObjectPoe2? nearest = null;
            long bestDist2 = long.MaxValue;
            foreach (var w in wallObjects)
            {
                long dx = w.GridX - tx, dy = w.GridY - ty;
                long d2 = dx * dx + dy * dy;
                if (d2 < bestDist2) { bestDist2 = d2; nearest = w; }
            }
            if (nearest is not null)
                list.Add(new(TriggerKey(tx, ty), tx, ty, r, nearest.GridX, nearest.GridY));
        }
        return list;
    }

    /// <summary>Prepares totem walls on area entry: a wall whose paired trigger is in <paramref name="triggered"/>
    /// starts lowered (<c>epk = 1</c>, <c>disabled = 1</c>, <c>Shut = false</c>); an untriggered wall starts raised
    /// (<c>epk = 2</c>, <c>disabled = 0</c>, <c>Shut = true</c>).</summary>
    public static IReadOnlyList<ServerObjectPoe2> Served(
        IReadOnlyList<ServerObjectPoe2> objects,
        IReadOnlyList<TriggerZone> triggers,
        IReadOnlySet<string> triggered)
    {
        if (triggers.Count == 0 || !objects.Any(o => IsWall(o.TypePath))) return objects;
        var zoneByWall = triggers.GroupBy(t => (t.WallX, t.WallY)).ToDictionary(g => g.Key, g => g.ToList());
        var result = new List<ServerObjectPoe2>(objects.Count);
        foreach (var o in objects)
        {
            if (!IsWall(o.TypePath) || !zoneByWall.TryGetValue((o.GridX, o.GridY), out var zones))
            {
                result.Add(o);
                continue;
            }
            bool lowered = zones.Any(z => triggered.Contains(z.Key));
            result.Add(lowered ? Lowered(o) : Raised(o));
        }
        return result;
    }

    /// <summary>The wall in its raised/blocking state.</summary>
    public static ServerObjectPoe2 Raised(ServerObjectPoe2 wall) =>
        wall.WithState(EpkState, EpkActive).WithState(DisabledState, 0) with { Shut = true };

    /// <summary>The wall in its lowered/open state.</summary>
    public static ServerObjectPoe2 Lowered(ServerObjectPoe2 wall) =>
        wall.WithState(EpkState, EpkOff).WithState(DisabledState, 1) with { Shut = false };
}
