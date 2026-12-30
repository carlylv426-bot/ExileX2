using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.TestSupport;

namespace GameServer.Core.Tests;

/// <summary>What a boss brings without an action of his: recorded on the official server, 29 Dec 2026, 1.0.1, the Risen King's 30 Volatile Scarabs, one every half second,
/// no order of their skill among his 284, and he on one cell for all of it.</summary>
[Collection(SharedState.Name)]
public class CallsWithoutActionPoe2Tests : IDisposable
{
    const string King = "Metadata/Monsters/PerennialKingHumanBoss", Scarab = "Metadata/Monsters/EtchedBeetles/MediumEtchedBeetleSummon", Call = "GTPerennialKingVolatileBeetles";
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    readonly bool _before = InstanceSessionPoe2.CallsWithoutAction;
    public void Dispose() => InstanceSessionPoe2.CallsWithoutAction = _before;

    static string? Data()
    {
        string root = AppContext.BaseDirectory;
        while (root.Length > 3 && !File.Exists(Path.Combine(root, "data", "poe2", "bosses.json"))) root = Path.GetDirectoryName(root)!;
        return File.Exists(Path.Combine(root, "data", "poe2", "animation-clips.json")) ? Path.Combine(root, "data", "poe2") : null;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_Risen_King_calls_his_scarabs_without_an_action(bool on)
    {
        if (Data() is not { } data) return;
        InstanceSessionPoe2.CallsWithoutAction = on;
        var boss = TablesPoe2.Bosses(Path.Combine(data, "bosses.json")).Find(King)!;
        var kinds = new Dictionary<string, Poe2Monsters.Variety>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in (string[])["monster-varieties.json", "monster-varieties-later.json"])
            if (File.Exists(Path.Combine(data, name)))
                foreach (var (id, v) in TablesPoe2.Varieties(Path.Combine(data, name))) kinds.TryAdd(id, v);
        var level = new Poe2Monsters.LevelStats(20, 100, 10, 10, 10, 10, 10);
        var attack = new Poe2Monsters.Attack(1000, 1000, 1000, kinds[King].MaximumAttackDistance, 1, 1);
        Poe2Monster Made(string id, bool dormant) => new(id, 1, 20, new MonsterObjectPoe2(400, 400, 100_000, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"],
            SharedStates: ["boss_life_bar", "disable_life_bar", "first_aggro", "dead"], Skills: id == King ? Poe2Bosses.SkillsFor(boss, 20, attack) : null),
            kinds[id] with { MaxAgroRange = 1000, Components = MonsterObjectPoe2.BaseComponents, SharedStates = null }, level, attack) { Dormant = dormant };
        var script = InstanceSessionPoe2.BossScripts.Find(King)!;
        var call = script.Phases.SelectMany(p => p.Moves).First(m => m.Effect == Call);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 370, GridY: 400, Life: 5_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: [Made(King, false), .. Enumerable.Range(0, 30).Select(_ => Made(Scarab, true))], random: new Random(1))
            { AnimationClips = TablesPoe2.Clips(Path.Combine(data, "animation-clips.json")), MonsterSkillsEnabled = true, BossTable = TablesPoe2.Bosses(Path.Combine(data, "bosses.json")) };
        session.OverrideBoss(King, script with { Phases = [new BossPhasePoe2("one") { Moves = [call with { CooldownSeconds = 1000 }] }], OnAggro = null, Intro = null });
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        int orders = 0, scarabs = 0;
        for (double t = 0; t < 22; t += 1 / 30.0)
            foreach (var m in session.Tick(t))
            {
                ushort id = BinaryPrimitives.ReadUInt16BigEndian(m);
                if (id == InstanceSkillsPoe2.ActionStartedId && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(m.Length - 7)) == boss.SkillId(Call)) orders++;
                if (id == 0x2f7) scarabs++;
            }
        Assert.Equal(on ? 0 : 1, orders);
        Assert.True(scarabs >= 30, $"{scarabs}");
    }
}
