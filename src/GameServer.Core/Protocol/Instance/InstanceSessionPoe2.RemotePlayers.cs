namespace GameServer.Core.Protocol.Instance;

/// <summary>Remote players standing in the same shared town instance (PARTY-06): each peer is created with its name,
/// class and visible gear under a fresh unused object id in this session and removed once when it leaves or disconnects.</summary>
public sealed partial class InstanceSessionPoe2
{
    public sealed record RemotePlayerSnapshot(string Name, string ObjectType, PlayerObjectPoe2 Actor);

    private readonly Dictionary<string, uint> _remotePlayers = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<byte[]> _remotePlayerMessages = [];

    /// <summary>This session's local player formatted as a remote actor snapshot (name, class, visible gear, position).</summary>
    public RemotePlayerSnapshot RemotePlayerState()
    {
        lock (_lock)
        {
            var at = Walk.Cell(observationTime);
            var actor = _player with
            {
                GridX = at.X,
                GridY = at.Y,
                Skills = [],
                QuestFlags = null,
                LeagueQuestFlags = null,
                Life = Math.Max(1u, _player.Life),
            };
            return new(_player.Name, _objectType, actor);
        }
    }

    /// <summary>The object id assigned in this session to the remote player <paramref name="name"/>, or null if absent.</summary>
    public uint? RemotePlayerId(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        lock (_lock) return _remotePlayers.TryGetValue(name, out uint id) ? id : null;
    }

    /// <summary>Registers a remote player in this session under a fresh unused object id and queues its CreateObject (0x2f7).</summary>
    public uint? AddRemotePlayer(RemotePlayerSnapshot other)
    {
        if (string.IsNullOrWhiteSpace(other.Name)) return null;
        lock (_lock)
        {
            if (string.Equals(other.Name, _player.Name, StringComparison.OrdinalIgnoreCase)) return null;
            if (_remotePlayers.ContainsKey(other.Name)) return null;
            uint id = _nextItemId++;
            _remotePlayers[other.Name] = id;
            _remotePlayerMessages.Add(InstanceProtocolPoe2.CreateObject(id, InstanceEntities.ObjectTypeHash(other.ObjectType), other.Actor.Blob()));
            return id;
        }
    }

    /// <summary>Removes a remote player from this session and queues exactly one RemoveWorldObject (0x2f8).</summary>
    public bool RemoveRemotePlayer(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        lock (_lock)
        {
            if (!_remotePlayers.Remove(name, out uint id)) return false;
            _remotePlayerMessages.Add(RemoveWorldObject(id));
            return true;
        }
    }

    private IReadOnlyList<byte[]> RemotePlayersTick()
    {
        if (_remotePlayerMessages.Count == 0) return [];
        var outbox = _remotePlayerMessages.ToArray();
        _remotePlayerMessages.Clear();
        return outbox;
    }
}
