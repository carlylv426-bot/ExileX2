using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>A monster is heard when it goes for her (InstanceSessionPoe2.MonsterCries.cs), as recorded on the official server (29 Dec 2026, 1.0.1).</summary>
[Collection(SharedState.Name)]
public sealed class MonsterCriesPoe2Tests : SharedState
{
    const string Kind = "Metadata/Monsters/Test/Hound";

    static Poe2MonsterCries Table(double chance, double share = 0, int lines = 0) =>
        new(new Dictionary<string, Poe2MonsterCries.Cry> { [Kind] = new(143, chance, share, lines) });

    static InstanceSessionPoe2 World(Poe2MonsterCries cries, int count = 1, int far = 60, int notices = 100)
    {
        var kind = new Poe2Monsters.Variety(Kind, 1736, [.. MonsterObjectPoe2.BaseComponents], AttackSpeed: 1000, MaximumAttackDistance: 7, MovementSpeed: 20,
            MaxAgroRange: 200, MinAgroRange: notices, ObjectSize: 3);
        var monsters = Enumerable.Range(0, count).Select(k => new Poe2Monster(Kind, 1736, 2, new MonsterObjectPoe2(200 + far + 5 * (k / 12), 200 + 5 * (k % 12 - Math.Min(count, 12) / 2), 100_000, MonsterObjectPoe2.BaseComponents),
            kind, null, new Poe2Monsters.Attack(1, 1, 1000, 7, 21391, 26777))).ToList();
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 1_000_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            walkable: (_, _) => true, monsters: monsters, random: new Random(1)) { BossTable = Poe2Bosses.Empty, AnimationClips = Poe2AnimationClips.Empty, ChaseByOrder = true, MonsterCries = cries };
        s.WalkArea = new Poe2Pathfinder.Area(700, 700, (_, _) => 255);
        s.CryRandom = new Random(5);
        s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds);
        return s;
    }

    static List<byte[]> Run(InstanceSessionPoe2 s, double from, double to)
    {
        var sent = new List<byte[]>();
        for (double t = from; t < to; t += 0.033) sent.AddRange(s.Tick(t));
        return sent;
    }

    static bool IsCry(byte[] m) => m is [0x03, 0x5e, ..];

    [Fact]
    public void It_cries_once_right_before_its_first_order()
    {
        var s = World(Table(1));
        var sent = Run(s, 0, 2);
        Assert.Equal("035E" + "00" + "008F" + "FF" + s.MonsterId(0).ToString("X8"), Convert.ToHexString(Assert.Single(sent, IsCry)));
        var next = sent[sent.FindIndex(IsCry) + 1];
        Assert.Equal([0x01, 0xc8], next[..2]);
        Assert.Equal(sent.FindIndex(IsCry) + 1, sent.FindIndex(m => m is [0x01, 0xc8, ..]));
    }

    [Fact]
    public void Who_has_not_noticed_her_and_who_has_no_row_is_silent()
    {
        Assert.DoesNotContain(Run(World(Table(1), notices: 20), 0, 2), IsCry);
        Assert.DoesNotContain(Run(World(Poe2MonsterCries.Empty), 0, 2), IsCry);
    }

    [Fact]
    public void As_many_cry_as_their_row_says()
    {
        Assert.InRange(Run(World(Table(0.5), 60), 0, 1).Count(IsCry), 20, 40);
        Assert.DoesNotContain(Run(World(Table(0), 60), 0, 1), IsCry);
    }

    // The client throws at a line the row does not have.
    [Fact]
    public void A_cry_is_one_of_the_rows_lines_as_often_as_it_says()
    {
        var said = Run(World(Table(1, 0.5, 3), 60), 0, 1).Where(IsCry).Select(m => (sbyte)m[5]).ToList();
        Assert.InRange(said.Count(l => l == -1), 15, 45);
        Assert.Equal([-1, 0, 1, 2], said.Distinct().Order().Select(l => (int)l));
    }

    [Fact]
    public void Its_first_hurt_on_the_way_makes_it_cry_again()
    {
        var s = World(Table(1), far: 90);
        Run(s, 0, 1);
        Assert.Single(s.DamageMonster(0, 10, 1).ToList(), IsCry);
        Assert.DoesNotContain(s.DamageMonster(0, 10, 1.1).ToList(), IsCry);
    }

    [Fact]
    public void Hurt_in_its_swing_it_does_not()
    {
        var s = World(Table(1), far: 5);
        double t = 0;
        while (!s.Tick(t).Any(m => m is [0x01, 0xca, ..])) Assert.True((t += 0.033) < 3);
        Assert.DoesNotContain(s.DamageMonster(0, 10, t + 0.05).ToList(), IsCry);
    }

    [Fact]
    public void Switched_off_nobody_cries()
    {
        InstanceSessionPoe2.MonsterCriesEnabled = false;
        try { Assert.DoesNotContain(Run(World(Table(1)), 0, 2), IsCry); }
        finally { InstanceSessionPoe2.MonsterCriesEnabled = true; }
    }

    [Fact]
    public void The_recorded_ones_have_their_rows()
    {
        string path = PresetWorldPoe2.Table("monster-cries.json");
        if (!File.Exists(path)) return;
        var table = Poe2MonsterCries.Load(path);
        Assert.Equal(new(143, 0.5, 0.5, 0), table.Of("Metadata/Monsters/CaveDweller/CaveDweller"));
        Assert.Null(table.Of("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed"));
    }
}
