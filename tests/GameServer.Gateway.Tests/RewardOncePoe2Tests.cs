// Opt in with LE2_STAGE, as RealWorldPoe2Tests: reads the installed data, starts no client.
using System.Reflection;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Xunit.Abstractions;

namespace GameServer.Gateway.Tests;

/// <summary>A boss beaten a second time, in a new instance after the game was closed: he stands there again. What he gives once must not come
/// twice, nor be lost when it still lay on the ground, and the quests stand as they stood.</summary>
[Collection(SharedState.Name)]
public sealed class RewardOncePoe2Tests(ITestOutputHelper output) : SharedState
{
    sealed class RealDataFactAttribute : FactAttribute { public RealDataFactAttribute() => Skip = RealWorldPoe2Tests.SkipReason; }

    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");

    static byte[] Click(uint id) => Convert.FromHexString("01A5" + "00" + "2000C266" + "0400" + "FF" + "08" + id.ToString("X8") + "000000D2" + "000000C8");

    const BindingFlags Inner = BindingFlags.Instance | BindingFlags.NonPublic;

    sealed record World(Poe2Quests Quests, IReadOnlyDictionary<string, Poe2Items.ItemType> Types, Poe2Gems Gems, Poe2ModTable Mods, Poe2Bosses Bosses,
        IReadOnlyDictionary<string, Poe2Monsters.Variety> Varieties, IReadOnlyList<Poe2Monsters.LevelStats> Levels);

    sealed class Visit
    {
        public HashSet<string> Flags = new(StringComparer.Ordinal);
        public List<SavedItem> Bag = [];
        public string? Wrong;
        public List<uint> OneTime = [];     // the item types of the one-time rewards that fell
    }

    /// <summary>Enters a new instance with what the character has, beats the boss and, if told so, picks up what he gives once.</summary>
    static Visit Beat(World w, Poe2Areas.Area area, string boss, HashSet<uint> once, Visit before, bool take)
    {
        // As the server places him: with his skills, which take him through his fight, and with the forms he gives way to.
        var foes = Program.Poe2BossMonsters("test", area.Id, Poe2Monsters.InArea([new(boss, null, null, 212, 200, 0)], w.Varieties, area.Level, w.Levels, []), area.Level, new Random(3)).ToList();
        foes[0] = foes[0] with { Dormant = false, Object = foes[0].Object with { Rarity = MonsterRarity.Unique } };     // (the last obelisk or altar has called him)
        var forms = new List<string> { boss };
        while (InstanceSessionPoe2.BossScripts.Find(forms[^1])?.NextVariety is { } next && !forms.Contains(next)) forms.Add(next);
        var after = new Visit { Flags = [.. before.Flags] };
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 5_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            walkSpeed: 100, monsters: foes, itemTypes: w.Types, gemTable: w.Gems, mods: w.Mods, random: new Random(3), quests: w.Quests, questFlags: before.Flags, items: before.Bag,
            area: area, onQuestFlags: all => after.Flags = [.. all]) { BossTapers = false, BossTable = w.Bosses, LaterActsTravel = true };
        s.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        // Blow after blow, and each of his forms: one blow does not kill who is held at the share of his life where he changes (the Crowbell takes his bell).
        var hit = typeof(InstanceSessionPoe2).GetMethod("DamageMonsterQuietly", Inner)!;
        var waits = (bool[])typeof(InstanceSessionPoe2).GetField("_dormant", Inner)!.GetValue(s)!;
        int[] his = [.. Enumerable.Range(0, foes.Count).Where(k => forms.Contains(foes[k].VarietyId))];
        foreach (string form in forms.Where(f => !foes.Any(m => m.VarietyId == f))) after.Wrong = $"his form {form.Split('/')[^1]} is not placed";
        double t = 0.1;
        for (; t < 90 && his.Any(k => s.MonsterLife(k) > 0); t += 0.25)
        {
            foreach (int k in his.Where(k => !waits[k] && s.MonsterLife(k) > 0)) _ = ((IEnumerable<byte[]>)hit.Invoke(s, [k, 100_000_000, t])!).Count();
            s.Tick(t + 0.1);
        }
        foreach (int k in his) if (s.MonsterLife(k) > 0) after.Wrong = $"{foes[k].VarietyId.Split('/')[^1]} is not dead after {t:0} s, {s.MonsterLife(k)} life";
        for (double until = t + 30; t < until; t += 0.25) s.Tick(t);
        var marked = (Dictionary<uint, string>)typeof(InstanceSessionPoe2).GetField("_gemRewards", Inner)!.GetValue(s)!;
        var fell = s.GroundItems.Where(g => once.Contains(g.Value.Item.TypeHash) && (w.Types.Values.First(i => i.Hash == g.Value.Item.TypeHash).Id.Contains("/QuestItems/") || marked.ContainsKey(g.Key))).ToList();
        after.OneTime = [.. fell.Select(g => g.Value.Item.TypeHash)];
        if (take)
            foreach (var (id, _) in fell)
            {
                s.Handle(Click(id), t);
                for (double until = t + 8; t < until; t += 0.25) s.Tick(t);
                if (s.GroundItems.ContainsKey(id)) after.Wrong = "what he gave cannot be picked up";
            }
        after.Bag = [.. s.SavedItems];
        return after;
    }

    [RealDataFact]
    public void What_a_boss_gives_once_comes_neither_twice_nor_is_it_lost()
    {
        (bool extras, MonsterObjectPoe2.AllowNoDataExtras) = (MonsterObjectPoe2.AllowNoDataExtras, true);
        (bool bosses, Poe2Bosses.Enabled) = (Poe2Bosses.Enabled, true);     // as the server runs
        try
        {
            var w = new World(Poe2Quests.Load(LocalStage.Of(Poe2Quests.DefaultPath)), Poe2Items.Load(LocalStage.Of(Poe2Items.DefaultPath)), Poe2Gems.Load(LocalStage.Of(Poe2Gems.DefaultPath)),
                Poe2ModTable.Load(LocalStage.Of(Poe2ModTable.DefaultPath)), Poe2Bosses.Load(LocalStage.Of(Poe2Bosses.DefaultPath)),
                Poe2Monsters.Load(LocalStage.Of(Poe2Monsters.DefaultPath)), Poe2Monsters.LoadLevels(LocalStage.Of(Poe2Monsters.DefaultLevelsPath)));
            var items = new[] { Poe2Drops.BossQuestItems, Poe2LaterQuests.BossQuestItems, Poe2LaterQuests.BossRewardItems }.SelectMany(d => d).ToLookup(d => d.Key, d => d.Value, StringComparer.OrdinalIgnoreCase);
            var given = Poe2GemRewards.All.Select(r => (r.Area, r.Source)).Concat(Poe2GemRewards.Items.Where(r => r.Twin is null).Select(r => (r.Area, r.Source)))
                .Where(r => w.Varieties.ContainsKey(r.Source)).ToList();
            var places = items.Select(i => i.Key).Where(w.Varieties.ContainsKey).SelectMany(id => (w.Bosses.Find(id)?.Areas ?? []).Take(1).Select(a => (Area: a.Area, Source: id)))
                .Concat(given).Distinct().ToList();
            Assert.True(places.Count >= 30, $"only {places.Count} bosses");
            var wrong = new List<string>();
            foreach (var (areaId, boss) in places)
            {
                var area = Poe2Areas.ById(areaId) ?? new Poe2Areas.Area(areaId, 1, 40, [], Act: 4);
                var once = w.Types.Values.Where(t => items[boss].Contains(t.Id)).Select(t => t.Hash).ToHashSet();
                once.UnionWith(w.Types.Values.Where(t => given.Contains((areaId, boss)) && !t.Id.Contains("/QuestItems/")).Select(t => t.Hash));
                string at = $"{areaId} {boss.Split('/')[^1]}";
                Visit Again(Visit had, bool take)
                {
                    var now = Beat(w, area, boss, once, had, take);
                    if (now.Wrong is { } alive) wrong.Add($"{at}: {alive}");
                    return now;
                }
                string Names(Visit v) => string.Join(", ", v.OneTime.Select(h => w.Types.Values.First(t => t.Hash == h).Name));

                var taken = Again(new(), take: true);
                var second = Again(taken, take: true);
                output.WriteLine($"{at}: {Names(taken)}; again: {(second.OneTime.Count == 0 ? "nothing" : Names(second))}; {taken.Flags.Count} flags");
                if (taken.OneTime.Count == 0) wrong.Add($"{at}: gave nothing the first time");
                if (second.OneTime.Count > 0) wrong.Add($"{at}: a second {Names(second)}");
                if (!second.Flags.SetEquals(taken.Flags)) wrong.Add($"{at}: flags after the second time {string.Join(", ", second.Flags.Except(taken.Flags).Select(f => "+" + f).Concat(taken.Flags.Except(second.Flags).Select(f => "-" + f)))}");

                var left = Again(new(), take: false);
                var found = Again(left, take: true);
                if (!found.OneTime.Order().SequenceEqual(left.OneTime.Order()) && found.OneTime.Count != left.OneTime.Count) wrong.Add($"{at}: left {Names(left)}, then {Names(found)}");
                if (!found.Flags.SetEquals(taken.Flags)) wrong.Add($"{at}: flags when it was left first {string.Join(", ", found.Flags.Except(taken.Flags).Select(f => "+" + f).Concat(taken.Flags.Except(found.Flags).Select(f => "-" + f)))}");
                if (Again(found, take: false).OneTime.Count > 0) wrong.Add($"{at}: a second one after the left one was taken");

                // Used up or handed in: the bag has it no longer, the flags say so.
                var spent = new Visit { Flags = [.. taken.Flags] };
                foreach (string id in items[boss])
                    if (w.Quests.QuestItemOf(id) is { Used: { } used } q) { spent.Flags.Remove(q.Held); spent.Flags.Add(used); }
                if (Again(spent, take: false).OneTime.Count > 0) wrong.Add($"{at}: a second one after the first was used");
            }
            Assert.True(wrong.Count == 0, string.Join("; ", wrong));
        }
        finally { (MonsterObjectPoe2.AllowNoDataExtras, Poe2Bosses.Enabled) = (extras, bosses); }
    }
}
