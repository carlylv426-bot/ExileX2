using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.World;

/// <summary>
/// The monsters of each live PoE2 area instance across entries (wave 107, where <see cref="Poe2ProgressionRules.KeepsMonsters"/>). PoE keeps an
/// area instance for a while after its last player leaves (<see cref="AreaInstanceState.Lifetime"/>, 8 to 15 minutes): going
/// back in finds the monsters killed still dead and the same packs in the same places. Without this the Gateway rolled
/// the area's monsters again on every entry, so a monster killed came back on a re-entry.
/// <list type="bullet">
/// <item>The first entry rolls the instance's monsters (the caller's <c>roll</c>) and keeps the list.</item>
/// <item>Each entry gets the list, the killed ones marked (<see cref="Poe2Monster.Killed"/>): Resurrect at Checkpoint of a
/// living player brings them back.</item>
/// <item>After a death the next entry rolls them anew (<see cref="AnewAfterDeath"/>).</item>
/// <item>Leaving records which of them are dead; Auth alone says whether the instance still lives: one it
/// lets a player into is never forgotten here, the others once they have been empty for their own lifetime (the memory
/// they take; Auth gives a new instance another key).</item>
/// </list>
/// The survivors come back at full life where they were placed (as the player's death heals them, wave 23). Thread-safe.
/// </summary>
public sealed class Poe2InstanceMonsters(TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly Dictionary<string, Entry> _instances = new(StringComparer.Ordinal);

    /// <summary>After a death the area has new packs (env <c>Game_POE2_PACKS_AFTER_DEATH</c>, on unless "0": the same ones at the same places).
    /// Recorded on the official server, 27 to 29 Dec, 1.0.1: after each of 15 deaths she woke in a new instance of the same seed (its clock,
    /// frames and object numbers began again), with other packs elsewhere; after 41 returns from town the instance went on as it was left.</summary>
    public static bool AnewAfterDeath { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_PACKS_AFTER_DEATH") != "0";

    private sealed class Entry
    {
        public IReadOnlyList<Poe2Monster>? All;   // null: the next entry rolls them
        public int Deaths;
        public readonly HashSet<int> Dead = [];
        public TimeSpan Lifetime;
        public int Connections;
        public IReadOnlyList<(int X, int Y)> Altars = [];
        public DateTimeOffset? EmptySince;
    }

    /// <summary>One entry into an instance: its monsters, the killed ones marked.</summary>
    public sealed record Visit(string Key, IReadOnlyList<Poe2Monster> Monsters, bool Rolled, int Deaths = 0);

    /// <summary>The instances kept (live or within their lifetime).</summary>
    public int Count { get { lock (_instances) { Prune(); return _instances.Count; } } }

    /// <summary>Enters the instance <paramref name="key"/>, which Auth keeps for <paramref name="lifetime"/> once empty: its
    /// monsters, rolled by <paramref name="roll"/> on the first entry and on the one after a death.</summary>
    public Visit Enter(string key, TimeSpan lifetime, Func<IReadOnlyList<Poe2Monster>> roll)
    {
        lock (_instances)
        {
            Prune(entered: key);
            bool rolled = !_instances.TryGetValue(key, out var entry) || entry.All is null;
            if (rolled)
            {
                var all = roll();
                _instances[key] = entry ??= new Entry();
                entry.All = all;
            }
            entry!.Lifetime = lifetime;
            entry.Connections++;
            entry.EmptySince = null;
            return new Visit(key, [.. entry.All!.Select((m, i) => entry.Dead.Contains(i) && !m.Dormant ? m with { Killed = true } : m)], rolled, entry.Deaths);
        }
    }

    /// <summary>Leaves the instance: the monsters that <paramref name="dead"/> says are dead (by their position in the
    /// list) stay dead for the next entry; one killed before that is alive again no longer counts. Left by a death
    /// (<paramref name="died"/>), it forgets them all.</summary>
    public void Leave(Visit visit, Func<int, bool> dead, IReadOnlyList<(int X, int Y)>? altars = null, bool died = false)
    {
        lock (_instances)
        {
            if (!_instances.TryGetValue(visit.Key, out var entry)) return;
            entry.Altars = [.. entry.Altars.Union(altars ?? [])];
            if (died && AnewAfterDeath && visit.Deaths == entry.Deaths)
            {
                entry.All = null;
                entry.Dead.Clear();
                entry.Deaths++;
            }
            for (int i = 0; visit.Deaths == entry.Deaths && i < visit.Monsters.Count; i++)
                if (dead(i)) entry.Dead.Add(i);
                else if (visit.Monsters[i].Killed) entry.Dead.Remove(i);   // Resurrect at Checkpoint brought it back
            if (--entry.Connections <= 0) (entry.Connections, entry.EmptySince) = (0, _clock.GetUtcNow());
        }
    }

    /// <summary>The ritual altars finished in the instance so far (none for one not kept).</summary>
    public IReadOnlyList<(int X, int Y)> Altars(string key)
    {
        lock (_instances) { Prune(entered: key); return _instances.TryGetValue(key, out var entry) ? entry.Altars : []; }
    }

    /// <summary>How many deaths have made the instance's monsters anew (0 for one not kept).</summary>
    public int Deaths(string key)
    {
        lock (_instances) { Prune(entered: key); return _instances.TryGetValue(key, out var entry) ? entry.Deaths : 0; }
    }

    /// <summary>How many of the instance's monsters were killed (0 for an instance not kept).</summary>
    public int Killed(string key)
    {
        lock (_instances) return _instances.TryGetValue(key, out var entry) ? entry.Dead.Count : 0;
    }

    private void Prune(string? entered = null)
    {
        var now = _clock.GetUtcNow();
        foreach (var key in _instances.Where(e => e.Key != entered && e.Value.EmptySince is { } t && now - t >= e.Value.Lifetime).Select(e => e.Key).ToList())
            _instances.Remove(key);
    }
}
