using GameServer.Core.Protocol.Instance;

// Tracks active sessions standing in each shared town instance (PARTY-06).
// Entering creates the new character in every existing peer and every existing peer in the new session;
// leaving or disconnecting removes the character once from every remaining peer.
internal sealed class Poe2SharedTowns
{
    internal sealed record Entry(string InstanceKey, string Character, InstanceSessionPoe2 Session);

    private readonly Dictionary<string, List<Entry>> _towns = new(StringComparer.Ordinal);

    public Entry Join(string instanceKey, InstanceSessionPoe2 session)
    {
        var snapshot = session.RemotePlayerState();
        var entry = new Entry(instanceKey, snapshot.Name, session);
        List<Entry> peers;
        lock (_towns)
        {
            if (!_towns.TryGetValue(instanceKey, out var list)) _towns[instanceKey] = list = [];
            peers = [.. list];
            list.Add(entry);
        }
        foreach (var peer in peers)
        {
            peer.Session.AddRemotePlayer(snapshot);
            session.AddRemotePlayer(peer.Session.RemotePlayerState());
        }
        return entry;
    }

    public void Leave(Entry? entry)
    {
        if (entry is null) return;
        List<Entry> peers;
        lock (_towns)
        {
            if (!_towns.TryGetValue(entry.InstanceKey, out var list) || !list.Remove(entry)) return;
            peers = [.. list];
            if (list.Count == 0) _towns.Remove(entry.InstanceKey);
        }
        foreach (var peer in peers) peer.Session.RemoveRemotePlayer(entry.Character);
    }
}
