using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>Totem walls below the Eye of Hinekora (<see cref="Poe2TotemWalls"/>; WORLD-46): entering a
/// <c>TotemWall_Trigger</c> lowers its own <c>TotemWall</c> once and opens its walk grid cells.</summary>
public sealed partial class InstanceSessionPoe2
{
    private readonly HashSet<string> _totemWallsTriggered = new(StringComparer.Ordinal);

    /// <summary>The area's <c>TotemWall_Trigger</c> zones paired with their <c>TotemWall</c> coordinates.</summary>
    public IReadOnlyList<Poe2TotemWalls.TriggerZone> TotemWallTriggers { get; init; } = [];

    /// <summary>Triggers already fired in this instance before this visit (re-entry keeps them lowered).</summary>
    public IEnumerable<string> TotemWallsTriggeredBefore { init => _totemWallsTriggered.UnionWith(value); }

    /// <summary>Called once when a <c>TotemWall_Trigger</c> fires so the instance remembers it on re-entry.</summary>
    public Action<string>? OnTotemWallTriggered { get; init; }

    private IEnumerable<byte[]> TotemWallTick(double now)
    {
        if (TotemWallTriggers.Count == 0) yield break;
        var p = Walk.Cell(now);
        foreach (var zone in TotemWallTriggers)
        {
            if (_totemWallsTriggered.Contains(zone.Key)) continue;
            long dx = p.X - zone.X, dy = p.Y - zone.Y;
            if (dx * dx + dy * dy > (long)zone.Radius * zone.Radius) continue;

            _totemWallsTriggered.Add(zone.Key);
            OnTotemWallTriggered?.Invoke(zone.Key);

            for (int d = 0; d < _objects.Length; d++)
            {
                var wall = _objects[d];
                if (!Poe2TotemWalls.IsWall(wall.TypePath) || wall.GridX != zone.WallX || wall.GridY != zone.WallY)
                    continue;
                _objects[d] = Poe2TotemWalls.Lowered(wall);
                foreach (var m in InPlaceUpdates(d, wall, _objects[d])) yield return m;
            }
            foreach (var ground in DoorGrounds)
            {
                if (Poe2TotemWalls.IsWall(ground.Door) && ground.At == (zone.WallX, zone.WallY))
                    ground.Open();
            }
        }
    }
}
