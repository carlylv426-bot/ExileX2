using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

// PoE2 progression rules (wave 107, Game_POE2_PROGRESSION_RULES=1): the area instance keeps its monsters across entries
// (Poe2InstanceMonsters), so a monster killed stays dead until the instance expires; an endgame map's does so without the
// switch too. The death penalty and the level 95+ penalty are the session's (InstanceSessionPoe2.Experience.cs).
partial class Program
{
    static readonly Poe2InstanceMonsters Poe2InstanceMemory = new();

    // The quest flags that stay with an instance (Poe2InstanceFlags).
    static readonly Poe2InstanceFlags Poe2FlagsOfInstances = new();

    // The items left on the ground, whatever the rules: a character's own (ours; no client says what another one finds).
    static readonly Poe2InstanceItems Poe2GroundItems = new();

    static async Task Poe2LayGroundItems(string remote, Poe2InstanceItems.Visit visit, TimeSpan lifetime, InstanceSessionPoe2 session)
    {
        var items = await Poe2GroundItems.Enter(visit, lifetime);
        session.LayGroundItems(items);
        if (items.Count > 0) Console.WriteLine($"[gateway] {remote} instance {visit.Key}: {items.Count} items still on the ground");
    }

    /// <summary>The instance's monsters for this entry: its kept list with the killed ones marked (rolled by
    /// <paramref name="roll"/> on its first entry); rolled each time, and the visit null, in an area that keeps none
    /// (<see cref="Poe2ProgressionRules.KeepsMonsters"/>), except that a prepared waystone encounter (<paramref name="keepForMap"/>)
    /// must preserve its kills across portals.</summary>
    internal static (IReadOnlyList<Poe2Monster> Monsters, Poe2InstanceMonsters.Visit? Visit) Poe2InstanceMonstersFor(string remote, Poe2Areas.Area? area,
        string key, TimeSpan lifetime, Func<IReadOnlyList<Poe2Monster>> roll, bool keepForMap = false)
    {
        if (!keepForMap && !Poe2ProgressionRules.KeepsMonsters(area)) return (roll(), null);
        var visit = Poe2InstanceMemory.Enter(key, lifetime, roll);
        if (!visit.Rolled)
            Console.WriteLine($"[gateway] {remote} instance {key}: {visit.Monsters.Count(m => !m.Killed)} monsters left, {Poe2InstanceMemory.Killed(key)} killed before");
        return (visit.Monsters, visit);
    }

    /// <summary>The key of what is drawn with an instance's monsters (the essences): another one after each death.</summary>
    internal static string Poe2PopulationKey(string key) => Poe2InstanceMemory.Deaths(key) is > 0 and var deaths ? $"{key}|{deaths}" : key;

    /// <summary>After a death the groups of the level's own monsters whose nearest member stands within <see cref="Poe2MonsterPacks.DeadNearWaking"/>
    /// cells of where she wakes are dead at first sight, whole. Recorded: one group with its nearest at 37 to 63 cells and its farthest at 80 lay dead,
    /// 11 of 11; one with its nearest at 107 lived, 2 of 2. So the limit lies between 63 and 107, and that the nearest decides is ours. A group is what
    /// stands within <see cref="Poe2MonsterPacks.GroupGap"/> cells of another member. One with a rare or a boss, and what waits to emerge, stay (not recorded).</summary>
    internal static IReadOnlyList<Poe2Monster> Poe2DeadNearWaking(IReadOnlyList<Poe2Monster> monsters, Func<int, bool> ofLevel, (int X, int Y) wakes)
    {
        static double Between((int X, int Y) a, MonsterObjectPoe2 b) => Math.Sqrt(Math.Pow(a.X - b.GridX, 2) + Math.Pow(a.Y - b.GridY, 2));
        var left = Enumerable.Range(0, monsters.Count).Where(i => ofLevel(i) && !monsters[i].Dormant && monsters[i].Emerge is not { Emerges: true }).ToList();
        var dead = new HashSet<int>();
        while (left.Count > 0)
        {
            var group = new List<int> { left[0] };
            left.RemoveAt(0);
            for (int k = 0; k < group.Count; k++)
            {
                var at = (monsters[group[k]].Object.GridX, monsters[group[k]].Object.GridY);
                group.AddRange(left.Where(i => Between(at, monsters[i].Object) <= Poe2MonsterPacks.GroupGap));
                left.RemoveAll(group.Contains);
            }
            if (group.All(i => monsters[i].Object.Rarity is MonsterRarity.Normal or MonsterRarity.Magic)
                && group.Min(i => Between(wakes, monsters[i].Object)) <= Poe2MonsterPacks.DeadNearWaking) dead.UnionWith(group);
        }
        return dead.Count == 0 ? monsters : [.. monsters.Select((m, i) => dead.Contains(i) ? m with { Object = m.Object with { Dead = true } } : m)];
    }

    /// <summary>The connection leaves the instance: the monsters it killed and the bosses it beat stay gone in it.</summary>
    internal static void Poe2LeaveInstance(Poe2InstanceMonsters.Visit? visit, InstanceSessionPoe2 session)
    {
        if (visit is null) return;
        Poe2InstanceMemory.Leave(visit, session.MonsterBeaten, session.FinishedRitualAltars, session.LeavingByDeath);
    }
}
