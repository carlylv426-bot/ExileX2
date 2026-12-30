using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.TestSupport;

namespace GameServer.Core.Tests;

/// <summary>Diamora in the middle of her pool, the player on the ring of ground around it (radius 42 to 62 cells): she comes to the player and fights in reach
/// (SirenAshore.cs). Skipped without the generated data.</summary>
[Collection(SharedState.Name)]
public sealed class SirenAshorePoe2Tests : SharedState
{
    const int X = 400, Y = 400, Inner = 42, Outer = 62, Life = 1_000_000;
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");

    static bool OnTheRing(int x, int y) => Apart((x, y), (X, Y)) is >= Inner and <= Outer;
    static double Apart((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    static string? Data()
    {
        string root = AppContext.BaseDirectory;
        if (Environment.GetEnvironmentVariable("Game_POE2_TEST_DATA") is { Length: > 0 } given && File.Exists(Path.Combine(given, "bosses-late.json"))) return given;
        while (root.Length > 3 && !File.Exists(Path.Combine(root, "data", "poe2", "bosses-late.json"))) root = Path.GetDirectoryName(root)!;
        return File.Exists(Path.Combine(root, "data", "poe2", "bosses-late.json")) ? Path.Combine(root, "data", "poe2") : null;
    }

    static (InstanceSessionPoe2 S, List<string> Choices)? Fight((int X, int Y) player, bool pool = true, bool own = true)
    {
        if (Data() is not { } data) return null;
        var table = TablesPoe2.Bosses(Path.Combine(data, "bosses.json"));
        var levels = Enumerable.Range(1, 100).Select(l => new Poe2Monsters.LevelStats(l, 100, 10, 10, 10, 10, 10)).ToList();
        var kind = TablesPoe2.Varieties(Path.Combine(data, "monster-varieties-later.json"))[InstanceSessionPoe2.Siren];
        var attack = new Poe2Monsters.Attack(1000, 1000, 1000, kind.MaximumAttackDistance, 1, 1);
        var boss = table.Find(InstanceSessionPoe2.Siren)!;
        var her = new Poe2Monster(InstanceSessionPoe2.Siren, 1, 10, new MonsterObjectPoe2(X, Y, Life, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"],
            SharedStates: ["boss_life_bar", "disable_life_bar", "first_aggro", "dead"], Skills: Poe2Bosses.SkillsFor(boss, 10, attack)),
            kind with { MaxAgroRange = 1000, Components = MonsterObjectPoe2.BaseComponents }, levels[9], attack);
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: player.X, GridY: player.Y, Life: 500_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: [her], random: new Random(1), walkable: pool ? OnTheRing : null)
        { BossTapers = false, AreaPushes = false, AnimationClips = TablesPoe2.Clips(Path.Combine(data, "animation-clips.json")), MonsterSkillsEnabled = true, BossTable = table, GroundEffectsEnabled = true };
        var script = InstanceSessionPoe2.LateScript(TablesPoe2.Late(Path.Combine(data, "bosses-late.json"))[InstanceSessionPoe2.Siren], levels);
        if (!own) script = script with { Phases = [.. script.Phases.Select(p => p with { Moves = [.. p.Moves.Where(m => m.Effect != InstanceSessionPoe2.SirenEmerges)] })] };
        s.OverrideBoss(InstanceSessionPoe2.Siren, script);
        var choices = new List<string>();
        s.BossChoiceLog = choices.Add;
        s.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return (s, choices);
    }

    static string Took(string choice) => choice.Split("took=")[1].Split(' ')[0];
    static (double X, double Y) Her(InstanceSessionPoe2 s, double t) => s.MonsterPosition(0, t);
    static List<byte[]> Run(InstanceSessionPoe2 s, double from, double to) { var sent = new List<byte[]>(); for (double t = from; t < to; t += 0.05) sent.AddRange(s.Tick(t)); return sent; }

    // The skill or basic action ids of her actions, in their order.
    static List<uint> Actions(IEnumerable<byte[]> sent) => [.. sent.Where(m => BinaryPrimitives.ReadUInt16BigEndian(m) == InstanceSkillsPoe2.ActionStartedId
        && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == 0x1001).Select(m => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(m.Length - 7)))];

    [Theory]
    [InlineData(50, 0)]
    [InlineData(-36, 36)]
    [InlineData(0, -58)]
    public void She_comes_out_of_her_pool_to_the_player(int x, int y)
    {
        var player = (X: X + x, Y: Y + y);
        if (Fight(player) is not var (s, choices)) return;
        var sent = Run(s, 0, 8);
        var at = Her(s, 8);
        Assert.True(OnTheRing((int)at.X, (int)at.Y), $"{at}");
        Assert.InRange(Apart(at, player), 1, 16);
        // Under water first, then up by her own skill.
        var actions = Actions(sent);
        uint under = ActorSkillsPoe2.BasicActionId(BossBasicActionsPoe2.Hash16["ChangeToStance3"]);
        Assert.Contains(under, actions);
        // And there she uses what needs the player in reach: her water spout first.
        Assert.Equal([InstanceSessionPoe2.SirenEmerges, "SirenBossWaterSpout"], choices.Take(2).Select(Took));
    }

    [Fact]
    public void Ashore_she_dives_once_and_uses_all_of_her_first_attacks()
    {
        if (Fight((X + 50, Y)) is not var (s, choices)) return;
        Run(s, 0, 40);
        var took = choices.Select(Took).ToList();
        Assert.Single(took, t => t == InstanceSessionPoe2.SirenEmerges);
        Assert.Superset(new HashSet<string> { "SirenBossWaterSpout", "EASSirenBossWaveSmash", "EDSSirenBossDoubleWaveSmash", "EDSSirenBossTripleWaveSmash" }, took.ToHashSet());
    }

    [Fact]
    public void Without_the_dive_she_stays_out_of_reach()
    {
        var player = (X: X + 50, Y);
        if (Fight(player, own: false) is not var (s, _)) return;
        Run(s, 0, 8);
        Assert.InRange(Apart(Her(s, 8), player), 38, 60);
    }

    [Fact]
    public void She_follows_a_player_who_goes_to_the_other_side()
    {
        if (Fight((X + 50, Y)) is not var (s, _)) return;
        Run(s, 0, 8);
        s.Walk.Place(X - 50, Y, 8);
        Run(s, 8, 24);
        var at = Her(s, 24);
        Assert.True(OnTheRing((int)at.X, (int)at.Y), $"{at}");
        Assert.InRange(Apart(at, (X - 50, Y)), 1, 16);
    }

    [Fact]
    public void For_the_gaze_she_is_in_the_middle_and_comes_ashore_again()
    {
        if (Fight((X + 50, Y)) is not var (s, _)) return;
        double t = 0;
        void To(double end) { for (; t < end; t += 0.05) foreach (var _ in s.Tick(t)) { } }
        To(8);
        foreach (var _ in s.DamageMonsterQuietly(0, (int)(Life * 0.5), t)) { }     // (held at each threshold)
        To(10);
        while (t < 40 && s.BossPhase(0) < 3) { foreach (var _ in s.DamageMonsterQuietly(0, Life / 50, t)) { } To(t + 0.2); }
        Assert.Equal(3, s.BossPhase(0));
        To(t + 3);
        Assert.InRange(Apart(Her(s, t), (X, Y)), 0, 1);
        To(t + 20);
        Assert.InRange(Apart(Her(s, t), (X + 50, Y)), 1, 16);
    }

    [Fact]
    public void Beside_the_player_she_does_not_dive()
    {
        if (Fight((X + 10, Y), pool: false) is not var (s, choices)) return;
        Run(s, 0, 15);
        Assert.NotEmpty(choices);
        Assert.DoesNotContain(choices, c => c.Contains($"took={InstanceSessionPoe2.SirenEmerges}", StringComparison.Ordinal));
    }
}
