using System.Buffers.Binary;
using System.Reflection;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

// What a boss's hits name, as recorded on the official server, 28 and 29 Dec, 1.0.1 (InstanceSessionPoe2.BossHitNames.cs; each needs Game_POE2_BOSS_HITS_NAMED,
// on by default).
public partial class BossesRecordedPoe2Tests
{
    // A hit of the boss on the player, or its release: when, its place in the batch, its kind, and what it names.
    sealed record Told(double At, int Nth, bool Release, int Kind, int Sequence, int CloneNumber, uint Skill, uint Target, int Component, string Hex);

    static uint Compact(byte[] m, int at) => m[at] < 0x80 ? m[at] : (uint)((m[at] & 0x3f) << 8 | m[at + 1]);

    static Told? ToldOf(uint boss, double t, int nth, byte[] m)
    {
        ushort id = BinaryPrimitives.ReadUInt16BigEndian(m);
        if (id is not (InstanceSkillsPoe2.ActionHitId or InstanceSkillsPoe2.HitReleasedId) || BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) != boss) return null;
        if (id == InstanceSkillsPoe2.HitReleasedId)
            return new(t, nth, true, 0, BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(13)), m[16], 0, Compact(m, 17), m[10], Convert.ToHexString(m));
        int kind = m[15], at = 16;
        int sequence = (kind & 0x10) != 0 ? BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(at)) : -1;
        at += (kind & 0x10) != 0 ? 2 : 0;
        int clone = (kind & 0x20) != 0 ? m[at++] : 0;
        if ((kind & 0x40) != 0) at++;
        uint skill = (kind & 0x80) != 0 ? BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(at)) : 0;
        at += (kind & 0x80) != 0 ? 4 : 0;
        if ((kind & 0x02) != 0) at++;
        return new(t, nth, false, kind, sequence, clone, skill, Compact(m, at), m[10], Convert.ToHexString(m));
    }

    // A fight: his hits and releases, the actions and parts he was told to start (number → skill), and when the player lost life.
    static (List<Told> Told, Dictionary<int, uint> Started, List<double> Hurt, InstanceSessionPoe2 Fight)? HitsOf(string boss, BossScriptPoe2 script, double seconds, int cells,
        double from = 1, double until = 1, Action<InstanceSessionPoe2>? each = null, Func<double, double>? life = null, Func<double, (int X, int Y)>? walks = null)
    {
        List<Told> told = [];
        Dictionary<int, uint> started = [];
        InstanceSessionPoe2? fight = null;
        double last = -1; int nth = 0;
        return Fight(boss, script, seconds, cells, 1, from, until, look: (s, _, _) => { fight = s; each?.Invoke(s); }, message: (t, m) =>
        {
            nth = t == last ? nth + 1 : 0; last = t;
            if (fight is null) return;
            uint id = fight.MonsterId(0);
            ushort what = BinaryPrimitives.ReadUInt16BigEndian(m);
            if (m.Length > 12 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id)
            {
                int skill = what is InstanceSkillsPoe2.TriggeredActionId or InstanceSkillsPoe2.TriggeredAtEventId ? 13 : what == InstanceSkillsPoe2.ActionStartedId ? m.Length - 7 : -1;
                if (skill > 0) started[BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(skill + 4))] = BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(skill));
            }
            if (ToldOf(id, t, nth, m) is { } one) told.Add(one);
        }, lifeAt: life is null ? null : (_, t) => life(t), walks: walks) is { } seen ? (told, started, seen.Hurt, fight!) : null;
    }

    static BossScriptPoe2 OnlyMove(BossScriptPoe2 script, string effect) => script with
    {
        Rest = _ => 0, Phases = [new BossPhasePoe2("one") { Moves = [script.Phases.SelectMany(p => p.Moves).First(m => m.Effect == effect) with { OncePerPhase = false, CooldownSeconds = 0, MinCells = 0 }] }],
    };

    static void AllLetGo(List<Told> told, string all)
    {
        // Each waiting hit is let go in its own batch, right behind it, once.
        foreach (var hit in told.Where(h => !h.Release && (h.Kind & 1) == 0))
            Assert.True(told.Count(r => r.Release && r.At == hit.At && r.Nth == hit.Nth + 1 && (r.Sequence, r.CloneNumber, r.Target, r.Component) == (hit.Sequence, hit.CloneNumber, hit.Target, hit.Component)) == 1, all);
        Assert.Equal(told.Count(h => !h.Release && (h.Kind & 1) == 0), told.Count(h => h.Release));
    }

    // Kind 0x90 with his action for the blade and the claw, 0xb0 and clone 1 with the part for the swords and the cascade's blow; clone 2 for a shape that grows.
    [Theory]
    [InlineData(Act1BossScripts.RustKing, "RustKingMeleeWeaponSlash", "RustKingMeleeWeaponSlash", 0x90, 0, 7, 10)]
    [InlineData(Act1BossScripts.RustKing, "RustKingMeleeClawSwipe", "RustKingMeleeClawSwipe", 0x90, 0, 7, 10)]
    [InlineData(Act1BossScripts.RustKing, "RustKingSwordRainEAA", "RustKingSwordRainTriggerGS", 0xb0, 1, 7, 18)]
    [InlineData(Act1BossScripts.RustKing, "RustKingClawCascadeEAA", "RustKingClawCascadeGA", 0xb0, 1, 7, 28)]
    [InlineData(Act1BossScripts.Miller, "SwollenMillerMeleeBackhand", "SwollenMillerMeleeBackhand", 0x90, 0, 7, 10)]
    [InlineData(Act1BossScripts.Miller, "SwollenMillerSlam", "SwollenMillerSlam", 0xb0, 2, 9, 40)]
    [InlineData(Act1BossScripts.KingInTheMists, "GAVoodooKingVineSlam", "GAVoodooKingVineSlam", 0xb0, 2, 9, 14)]
    public void A_bosss_hit_names_the_action_or_the_part_it_is_of(string boss, string move, string struck, int kind, int clone, int component, int cells)
    {
        var script = boss == Act1BossScripts.RustKing ? Act1BossScripts.RustKingScript : boss == Act1BossScripts.Miller ? Act1BossScripts.MillerScript : Act1BossScripts.KingInTheMistsScript;
        if (HitsOf(boss, OnlyMove(script, move), 16, cells) is not var (told, started, hurt, _)) return;
        string all = $"{hurt.Count} hurt\n" + string.Join("\n", told.Select(h => $"{h.At:0.00} {h.Nth} {(h.Release ? "0x1ce" : "0x1cd")} {h.Hex}"));
        var hits = told.Where(h => !h.Release).ToList();
        var data = TablesPoe2.Bosses(Path.Combine(Data()!, "bosses.json")).Find(boss)!;
        uint skill = data.SkillId(struck) ?? 0;
        Assert.True(hits.Count > 0 && hurt.Count > 0 && skill != 0, all);
        Assert.True(hits.All(h => h.Kind == kind && h.CloneNumber == clone && h.Component == component && h.Skill == skill), all);
        Assert.True(hits.All(h => started.TryGetValue(h.Sequence, out uint of) && of == skill), all);
        AllLetGo(told, all);
    }

    // The hit's name changes nothing else: the same hits, when they were, for the same life; and none stays behind.
    [Theory]
    [InlineData(Act1BossScripts.RustKing, 12)]
    [InlineData(Act1BossScripts.RustKing, 30)]
    [InlineData(Act1BossScripts.Miller, 10)]
    [InlineData(Act1BossScripts.Crowbell, 14)]
    [InlineData(Act1BossScripts.Executioner, 14)]
    [InlineData(Act1BossScripts.KingInTheMists, 16)]
    public void A_bosss_hits_deal_the_same_at_the_same_time_with_their_names(string boss, int cells)
    {
        BossScriptPoe2 script = boss switch
        {
            Act1BossScripts.RustKing => Act1BossScripts.RustKingScript, Act1BossScripts.Miller => Act1BossScripts.MillerScript, Act1BossScripts.Crowbell => Act1BossScripts.CrowbellScript,
            Act1BossScripts.Executioner => Act1BossScripts.ExecutionerScript, _ => Act1BossScripts.KingInTheMistsScript,
        };
        bool before = InstanceSessionPoe2.BossHitsNamed;
        try
        {
            List<(double, int)> lifeOn = [], lifeOff = [];
            InstanceSessionPoe2.BossHitsNamed = true;
            if (HitsOf(boss, script, 45, cells, 1, 0.3, s => lifeOn.Add((0, s.PlayerLife))) is not var (told, _, hurt, _)) return;
            InstanceSessionPoe2.BossHitsNamed = false;
            var plain = HitsOf(boss, script, 45, cells, 1, 0.3, s => lifeOff.Add((0, s.PlayerLife)))!.Value;
            Assert.NotEmpty(hurt);
            Assert.Equal(plain.Hurt, hurt);
            Assert.Equal(lifeOff, lifeOn);
            Assert.Equal(plain.Told.Where(h => !h.Release).Select(h => h.At), told.Where(h => !h.Release).Select(h => h.At));
            AllLetGo(told, string.Join("\n", told.Select(h => $"{h.At:0.00} {h.Nth} {h.Release} {h.Hex}")));
            Assert.Contains(told, h => (h.Kind & 0x11) == 0x10);
        }
        finally { InstanceSessionPoe2.BossHitsNamed = before; }
    }

    // The blow that kills her is told and let go with her death, once, and nothing of it comes later.
    [Theory]
    [InlineData("RustKingMeleeWeaponSlash", 10)]
    [InlineData("RustKingSwordRainEAA", 18)]
    public void The_blow_that_kills_the_player_is_let_go_with_her_death(string move, int cells)
    {
        var life = typeof(InstanceSessionPoe2).GetField("_playerLife", BindingFlags.Instance | BindingFlags.NonPublic)!;
        if (HitsOf(Act1BossScripts.RustKing, OnlyMove(Act1BossScripts.RustKingScript, move), 12, cells,
            each: s => { if (s.PlayerLife > 1) life.SetValue(s, Convert.ChangeType(1, life.FieldType)); }) is not var (told, _, _, fight)) return;
        string all = string.Join("\n", told.Select(h => $"{h.At:0.00} {h.Nth} {h.Release} {h.Hex}"));
        Assert.True(fight.PlayerLife <= 0 && told.Count(h => !h.Release) == 1, all);
        AllLetGo(told, all);
    }

    // He dies, or she is gone, between the start of the swing and its contact: no blow is told, and none is left waiting.
    [Theory]
    [InlineData("RustKingMeleeWeaponSlash", 10, true)]
    [InlineData("RustKingMeleeWeaponSlash", 10, false)]
    [InlineData("RustKingSwordRainEAA", 18, true)]
    [InlineData("RustKingSwordRainEAA", 18, false)]
    public void A_swing_cut_off_before_its_contact_leaves_no_hit_behind(string move, int cells, bool heDies)
    {
        var script = OnlyMove(Act1BossScripts.RustKingScript, move);
        if (HitsOf(Act1BossScripts.RustKing, script, 5, cells) is not var (whole, _, _, _)) return;
        double contact = whole.First(h => !h.Release).At, cut = contact - 0.1;
        var (told, _, hurt, _) = HitsOf(Act1BossScripts.RustKing, script, contact + 1, cells, life: heDies ? t => t < cut ? 1 : 0 : null,
            walks: heDies ? null : t => (400 - (t < cut ? cells : 150), 400))!.Value;
        Assert.True(told.Count == 0 && hurt.Count == 0, string.Join("\n", told.Select(h => $"{h.At:0.00} {h.Nth} {h.Release} {h.Hex}")));
    }
}
