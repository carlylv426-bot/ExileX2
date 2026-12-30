using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.TestSupport;

namespace GameServer.Core.Tests;

/// <summary>A boss whose type the client creates undrawn is told to be drawn as his fight starts (InstanceSessionPoe2.UndrawnBosses.cs). Skipped without
/// the generated data.</summary>
[Collection(SharedState.Name)]
public sealed class UndrawnBossesPoe2Tests : SharedState
{
    const string Shark = "Metadata/Monsters/GreatWhiteOne/GreatWhiteOne", Diamora = "Metadata/Monsters/SirenMonster/SirenBoss";
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");

    static string? Data()
    {
        string root = AppContext.BaseDirectory;
        if (Environment.GetEnvironmentVariable("Game_POE2_TEST_DATA") is { Length: > 0 } given && File.Exists(Path.Combine(given, "bosses-late.json"))) return given;
        while (root.Length > 3 && !File.Exists(Path.Combine(root, "data", "poe2", "bosses-late.json"))) root = Path.GetDirectoryName(root)!;
        return File.Exists(Path.Combine(root, "data", "poe2", "bosses-late.json")) ? Path.Combine(root, "data", "poe2") : null;
    }

    // A boss that many cells from the player.
    static InstanceSessionPoe2? Fight(string id, int away)
    {
        if (Data() is not { } data) return null;
        var table = TablesPoe2.Bosses(Path.Combine(data, "bosses.json"));
        var levels = Enumerable.Range(1, 100).Select(l => new Poe2Monsters.LevelStats(l, 100, 10, 10, 10, 10, 10)).ToList();
        var kind = TablesPoe2.Varieties(Path.Combine(data, "monster-varieties-later.json"))[id];
        var attack = new Poe2Monsters.Attack(1000, 1000, 1000, kind.MaximumAttackDistance, 1, 1);
        var boss = new Poe2Monster(id, 1, 46, new MonsterObjectPoe2(400, 400, 1_000_000, id == Shark ? kind.Components : [.. MonsterObjectPoe2.BaseComponents, "StateMachine"],
            SharedStates: kind.SharedStates, Skills: Poe2Bosses.SkillsFor(table.Find(id)!, 46, attack)), id == Shark ? kind : kind with { Components = MonsterObjectPoe2.BaseComponents }, levels[45], attack);
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 400 + away, GridY: 400, Life: 500_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: [boss], random: new Random(1))
        { BossTapers = false, AreaPushes = false, AnimationClips = TablesPoe2.Clips(Path.Combine(data, "animation-clips.json")), MonsterSkillsEnabled = true, BossTable = table, GroundEffectsEnabled = true };
        s.OverrideBoss(id, InstanceSessionPoe2.LateScript(TablesPoe2.Late(Path.Combine(data, "bosses-late.json"))[id], levels));
        s.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return s;
    }

    static List<byte[]> Run(InstanceSessionPoe2 s, double from, double to) { var sent = new List<byte[]>(); for (double t = from; t < to; t += 0.05) sent.AddRange(s.Tick(t)); return sent; }

    // The message that tells his states.
    static byte[]? Drawn(InstanceSessionPoe2 s) => s.CurrentObject(0) is var o && o.State("visible") == 1
        ? InstanceProgressionPoe2.ComponentUpdate(0x1001, (byte)o.ComponentIndex("StateMachine"), o.StateMachineData()) : null;

    [Fact]
    public void The_Great_White_One_is_drawn_from_the_start_of_his_fight()
    {
        if (Fight(Shark, 12) is not { } s) return;
        Assert.Equal(0, s.CurrentObject(0).State("visible"));       // as his .ot creates him: DisableRendering
        var sent = Run(s, 0, 3);
        Assert.Equal(1, s.CurrentObject(0).State("visible"));
        // The state is told before the action that brings him out of the sand.
        int state = sent.FindIndex(m => Drawn(s) is { } whole && m.AsSpan(0, 7).SequenceEqual(whole.AsSpan(0, 7)));
        int rises = sent.FindIndex(m => m[0] == InstanceSkillsPoe2.ActionStartedId >> 8 && m[1] == (InstanceSkillsPoe2.ActionStartedId & 0xff));
        Assert.True(state >= 0 && state < rises, $"state {state}, entrance {rises}");
        // And he stays so through his dives.
        Run(s, 3, 60);
        Assert.Equal(1, s.CurrentObject(0).State("visible"));
    }

    [Fact]
    public void One_who_has_not_met_the_player_waits_undrawn()
    {
        if (Fight(Shark, 300) is not { } s) return;
        Run(s, 0, 5);
        Assert.Equal(0, s.CurrentObject(0).State("visible"));
    }

    [Fact]
    public void A_boss_without_the_state_is_told_nothing_of_it()
    {
        if (Fight(Diamora, 12) is not { } s) return;
        Run(s, 0, 3);
        Assert.Null(s.CurrentObject(0).State("visible"));
    }
}
