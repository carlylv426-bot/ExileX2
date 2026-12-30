using System.Buffers.Binary;
using System.Reflection;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Xunit.Abstractions;

namespace GameServer.Gateway.Tests;

/// <summary>The Dreadnought's two arenas in generated levels, and Jamanra's change from one to the other on them with his own data.</summary>
[Collection("Private campaign")]
public sealed class DreadnoughtArenasPoe2Tests : IClassFixture<LocalBundles>, IDisposable
{
    readonly LocalBundles bundles;
    readonly ITestOutputHelper output;
    readonly bool _extras = MonsterObjectPoe2.AllowNoDataExtras;

    public DreadnoughtArenasPoe2Tests(LocalBundles local, ITestOutputHelper to) { (bundles, output) = (local, to); MonsterObjectPoe2.AllowNoDataExtras = true; }

    public void Dispose() => MonsterObjectPoe2.AllowNoDataExtras = _extras;

    sealed class RealDataTheoryAttribute : TheoryAttribute { public RealDataTheoryAttribute() => Skip = RealWorldPoe2Tests.SkipReason; }

    static HashSet<(int X, int Y)> Ground(Func<int, int, bool> open, (int X, int Y) from)
    {
        var seen = new HashSet<(int X, int Y)> { from };
        var next = new Queue<(int X, int Y)>(seen);
        while (next.TryDequeue(out var c))
            foreach (var n in ((int X, int Y)[])[(c.X + 1, c.Y), (c.X - 1, c.Y), (c.X, c.Y + 1), (c.X, c.Y - 1)])
                if (open(n.X, n.Y) && seen.Add(n)) next.Enqueue(n);
        return seen;
    }

    static List<byte[]> Hurt(InstanceSessionPoe2 session, int damage, double now) =>
        [.. (IEnumerable<byte[]>)typeof(InstanceSessionPoe2).GetMethod("DamageMonsterQuietly", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(session, [0, damage, now])!];

    [RealDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void He_takes_her_to_the_second_arena_and_both_stand_on_its_ground(uint seed)
    {
        var level = ServerLevelsPoe2.From(bundles.Generate(Poe2SecondArena.Area, seed));
        var open = level.Walkable!;
        var (first, second) = (level.Telepads[Poe2SecondArena.Before], level.Telepads[Poe2SecondArena.Telepad]);
        var home = Assert.Single(level.Objects!, o => o.Type.EndsWith("/PerennialKingHuman", StringComparison.Ordinal));
        var ground = Ground(open, second);
        Assert.InRange(ground.Count, 10_000, 40_000);
        Assert.DoesNotContain(first, ground);     // nothing leads there but the telepad
        Assert.All(ground, c => Assert.True(Poe2SecondArena.Within(level.Telepads, Poe2SecondArena.Telepad, c)));
        Assert.False(Poe2SecondArena.Within(level.Telepads, Poe2SecondArena.Telepad, (home.X, home.Y)));
        Assert.DoesNotContain(level.Objects!, o => o.Type.EndsWith("/Checkpoint", StringComparison.Ordinal) && Poe2SecondArena.Within(level.Telepads, Poe2SecondArena.Telepad, (o.X, o.Y)));
        Assert.Empty(Poe2Bosses.LootPlaces(level.Objects!));     // his drops fall where he fell

        string Data(string file) => LocalStage.Of("data/poe2/" + file);
        var table = Poe2Bosses.Load(Data("bosses.json"));
        var kind = Poe2Monsters.Load(Data("monster-varieties-later.json"))[Poe2SecondArena.Boss];
        var stats = new Poe2Monsters.LevelStats(31, 20, 10, 10, 0, 0, 0);
        var attack = Poe2Monsters.AttackOf(kind, stats)!;
        const int life = 1_000_000;
        var boss = new Poe2Monster(Poe2SecondArena.Boss, kind.Row, 31, new MonsterObjectPoe2(home.X, home.Y, life, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"],
            SharedStates: kind.SharedStates, Skills: Poe2Bosses.SkillsFor(table.Find(Poe2SecondArena.Boss)!, 31, attack)), kind, stats, attack);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(first.X, first.Y, Life: 50_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: [boss], walkable: open, random: new Random((int)seed))
        {
            BossTapers = false, BossTable = table, AnimationClips = Poe2AnimationClips.Load(Data("animation-clips.json")), Telepads = level.Telepads, MonsterSkillsEnabled = true,
        };
        session.WalkArea = Poe2Pathfinder.Area.FromGrid(level.Cells!, level.Width, level.Height);
        session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds);
        double now = 0, moved = double.NaN, cut = double.NaN;
        bool cuts = false, hurt = false;
        for (; now < 60 && (double.IsNaN(moved) || now < moved + 12); now += 1 / 30.0)
        {
            if (!hurt && now > 2 && !session.BossUnhurt(0, now)) { hurt = true; Hurt(session, life / 2, now); }     // (after his entrance)
            foreach (var m in session.Tick(now))
            {
                int id = BinaryPrimitives.ReadUInt16BigEndian(m);
                if (id == InstanceSkillsPoe2.ActionStartedId && hurt && session.BossUnhurt(0, now) && !cuts) (cuts, cut) = (true, now);
            }
            if (double.IsNaN(moved) && session.InSecondArena(0)) moved = now;
            if (session.InSecondArena(0))
            {
                Assert.Contains(session.Walk.Cell(now), ground);
                Assert.Contains(session.MonsterCell(0, now), ground);
            }
        }
        Assert.True(cuts, "his cut is not refused (Poe2ActionStart)");
        Assert.Equal(8.757, moved - cut, 0.1);
        output.WriteLine($"seed {seed}: ground of {ground.Count} cells, cut at {cut:f2}, moved at {moved:f2}, she {session.Walk.Cell(now)}, he {session.MonsterCell(0, now)}");
    }

    // Without them the client draws nothing under the fight (seen 2026-12-29).
    [RealDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void The_deck_of_the_first_arena_is_sent(uint seed)
    {
        var level = ServerLevelsPoe2.From(bundles.Generate(Poe2SecondArena.Area, seed));
        var types = Poe2ServerObjects.Load(LocalStage.Of(Poe2QuestObjects.DefaultPath));
        var home = Assert.Single(level.Objects!, o => o.Type.EndsWith("/PerennialKingHuman", StringComparison.Ordinal));
        foreach (var (type, model) in ((string, string)[])[(Poe2SecondArena.Deck, "/BossCartSeperate.ao"), (Poe2SecondArena.DeckFront, "/BossCartSeperateFront.ao")])
        {
            var at = Assert.Single(level.QuestTiles, o => o.Type == type);
            output.WriteLine($"seed {seed}: {at}; he ({home.X}, {home.Y}), first telepad {level.Telepads[Poe2SecondArena.Before]}");
            var notes = new List<string>();
            var made = Assert.Single(Poe2ServerObjects.InArea([at], types, notes));
            Assert.Empty(notes);
            Assert.EndsWith(model, made.Model);
            Assert.Equal(0, made.State("has_exploded"));
            Assert.Equal(0, made.Height!.Value, 0.01);
            Assert.InRange(Math.Max(Math.Abs(at.X - home.X), Math.Abs(at.Y - home.Y)), 0, 250);
        }
    }

    // The area's packs stand anywhere on its ground; the second arena was some of it.
    [RealDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    public void No_pack_stands_in_the_second_arena(uint seed)
    {
        var level = ServerLevelsPoe2.From(bundles.Generate(Poe2SecondArena.Area, seed));
        var packs = Poe2MonsterPacks.Load(LocalStage.Of(Poe2MonsterPacks.LaterPath))[Poe2SecondArena.Area];
        int In(bool enabled)
        {
            bool before = Poe2SecondArena.Enabled;
            Poe2SecondArena.Enabled = enabled;
            try
            {
                return Enumerable.Range(0, 6).Sum(roll => Program.Poe2AreaPacks(packs, level, level.Telepads[Poe2SecondArena.Before], [], null, new Random(roll))
                    .Count(m => Poe2SecondArena.Within(level.Telepads, Poe2SecondArena.Telepad, (m.X, m.Y))));
            }
            finally { Poe2SecondArena.Enabled = before; }
        }
        Assert.Equal(0, In(true));
        output.WriteLine($"seed {seed}: {In(false)} monsters there in 6 rolls before");
    }
}
