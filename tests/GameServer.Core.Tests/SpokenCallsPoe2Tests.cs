using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Login;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The client Functions with a sound that the server calls (InstanceSessionPoe2.SpokenCalls.cs, the Putrid Wolf's poem), as recorded
/// on the official server (29 Dec 2026, 1.0.1).</summary>
[Collection(SharedState.Name)]
public sealed class SpokenCallsPoe2Tests : SharedState
{
    const string Guard = "Metadata/Monsters/Conquerors/Encounters/CourtGuardsClearfell", Wolf = Act1BossScripts.PutridWolf, Count = Act1BossScripts.Geonor;
    static readonly string[] Parts = ["Positioned", "BaseEvents", "Animated", "InteractionAction", "NPC", "StateMachine", "Functions"];

    static InstanceSessionPoe2 World(IReadOnlyList<Poe2Monster>? monsters = null, ServerObjectPoe2[]? objects = null, string[]? flags = null,
        ChestObjectPoe2[]? chests = null, IReadOnlyList<Poe2QuestObjects.Trigger>? triggers = null, Poe2Bosses? bosses = null, BossScriptPoe2? script = null)
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 1_000_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            walkable: (_, _) => true, monsters: monsters ?? [], serverObjects: objects, questFlags: flags, chests: chests, random: new Random(1))
        { BossTable = bosses ?? Poe2Bosses.Empty, AnimationClips = Poe2AnimationClips.Empty, QuestTriggers = triggers ?? [] };
        if (script is not null) s.OverrideBoss(Wolf, script);
        s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds);
        return s;
    }

    static List<(double T, byte[] M)> Run(InstanceSessionPoe2 s, double from, double to)
    {
        var sent = new List<(double, byte[])>();
        for (double t = from; t < to; t += 0.02) sent.AddRange(s.Tick(t).Select(m => (t, m)));
        return sent;
    }

    static List<double> Calls(IEnumerable<(double T, byte[] M)> sent, byte[] call) => [.. sent.Where(x => x.M.SequenceEqual(call)).Select(x => x.T)];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_supplies_are_heard_right_after_their_chest_opens(bool on)
    {
        InstanceSessionPoe2.SuppliesSound = on;
        try
        {
            var chest = new ChestObjectPoe2(Poe2SupplyCamps.ChestType, 205, 200, ["Positioned", "BaseEvents", "Animated", "Chest", "Stats", "ObjectMagicProperties", "InteractionAction", "StateMachine", "MinimapIcon", "TriggerableBlockage"])
                { States = [("unlocked", 1), ("opened", 0)] };
            var s = World(chests: [chest]);
            s.Handle(Convert.FromHexString("01A5" + "00" + "2000C266" + "0400" + "FF" + "08" + s.ChestId(0).ToString("X8") + 205.ToString("X8") + 200.ToString("X8")), 0);
            var sent = Run(s, 0, 3).Select(x => x.M).ToList();
            int opened = sent.FindIndex(m => m is [0x01, 0xe4, ..]), called = sent.FindIndex(m => m.SequenceEqual(InstanceGealPoe2.CallFunction(s.ChestId(0), "GetSuppliesAudio")));
            Assert.True(opened >= 0);
            Assert.Equal(on ? opened + 1 : -1, called);
        }
        finally { InstanceSessionPoe2.SuppliesSound = true; }
    }

    static InstanceSessionPoe2 Bridge(params string[] flags)
    {
        var kind = new Poe2Monsters.Variety(Guard, 1736, [.. MonsterObjectPoe2.BaseComponents], AttackSpeed: 1000, MaximumAttackDistance: 7, MovementSpeed: 20, MaxAgroRange: 200, MinAgroRange: 100, ObjectSize: 3);
        return World([.. Enumerable.Range(0, 3).Select(k => new Poe2Monster(Guard, 1736, 2, new MonsterObjectPoe2(230, 190 + 10 * k, 100, MonsterObjectPoe2.BaseComponents), kind, null,
            new Poe2Monsters.Attack(1, 1, 1000, 7, 21391, 26777)))], [new ServerObjectPoe2(Poe2ClientFunctions.VarekTutorial, 240, 200, Parts, SharedStates: [0, 0, 0])
            { StateDefaults = [("targetable", 0), ("encounter_complete", 0), ("hide", 0)] }], flags);
    }

    static byte[] Varek(InstanceSessionPoe2 s, string name) => InstanceGealPoe2.CallFunction(s.ServerObjectId(0), name);

    [Fact]
    public void Varek_speaks_as_his_guards_turn_and_die()
    {
        var s = Bridge();
        Assert.Single(Calls(Run(s, 0, 2), Varek(s, "say_fight_callout")));
        // One dies with two left, then both: one left, none left.
        s.DamageMonster(0, 1000, 2).ToList();
        Assert.Equal(2, Calls(Run(s, 2, 3), Varek(s, "say_kill_enemy")).Count);
        s.DamageMonster(1, 1000, 3).ToList();
        s.DamageMonster(2, 1000, 3).ToList();
        var last = Run(s, 3, 10);
        Assert.Single(Calls(last, Varek(s, "say_kill_enemy")));
        Assert.Empty(Calls(last, Varek(s, "say_fight_callout")));
        Assert.InRange(Assert.Single(Calls(last, Varek(s, "say_intro_a1"))), 3.98, 4.08);
        Assert.InRange(Assert.Single(Calls(last, Varek(s, "say_intro_a2"))), 8.42, 8.52);
    }

    // The recorded frames, 3.53 and 7.09 s after the last death: his clips, then the state that lets the client target him (the byte
    // after each state is ours, 2; recorded 0).
    [Fact]
    public void Varek_can_be_spoken_to_after_the_fight()
    {
        var s = Bridge();
        Run(s, 0, 2);
        uint id = s.ServerObjectId(0);
        byte machine = (byte)Array.IndexOf(Parts, "StateMachine");
        byte[] State(byte complete) => InstanceProgressionPoe2.ComponentUpdate(id, machine, [3, 0, 0, 2, complete, 2, 0, 2]);
        Assert.Empty(Calls(Run(s, 2, 2.1), State(2)));
        for (int i = 0; i < 3; i++) s.DamageMonster(i, 1000, 2.1).ToList();
        var last = Run(s, 2.1, 12);
        Assert.InRange(Assert.Single(Calls(last, State(1))), 5.6, 5.7);
        Assert.InRange(Assert.Single(Calls(last, State(2))), 9.16, 9.26);
        Assert.Equal([ChestObjectPoe2.PlayClip(id, 3), ChestObjectPoe2.PlayClip(id, 4, queued: true), ChestObjectPoe2.PlayClip(id, 4)],
            last.Select(x => x.M).Where(m => m is [0x01, 0xd2, ..] && m[5] == (byte)id));
    }

    [Fact]
    public void Switched_off_Varek_is_silent()
    {
        InstanceSessionPoe2.VarekCalls = false;
        try
        {
            var s = Bridge();
            Assert.Empty(Calls(Run(s, 0, 2), Varek(s, "say_fight_callout")));
        }
        finally { InstanceSessionPoe2.VarekCalls = true; }
    }

    static byte[] WalkWest()
    {
        var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
        InstanceProtocol.CompactInt(w, -180); InstanceProtocol.CompactInt(w, 0);
        InstanceProtocol.CompactInt(w, 0); InstanceProtocol.CompactInt(w, 0);
        return w.U8(0).ToArray();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Varek_in_the_Grelwood_calls_her_and_sends_her_off_once_he_was_heard(bool heard)
    {
        string[] flags = heard ? [Poe2ClientFunctions.VarekGrelwoodHeard] : [];
        InstanceSessionPoe2 At(int x) => World(objects: [new ServerObjectPoe2(Poe2ClientFunctions.VarekGrelwood, x, 200, Parts)], flags: flags);
        var s = At(238);
        byte[] callout = InstanceGealPoe2.CallFunction(s.ServerObjectId(0), "GrelwoodCallout", InstanceGealPoe2.Value.Object(s.PlayerId)),
            moving = InstanceGealPoe2.CallFunction(s.ServerObjectId(0), "GrelwoodGetMoving", InstanceGealPoe2.Value.Object(s.PlayerId));
        var near = Run(s, 0, 1);
        Assert.Single(Calls(near, callout));
        Assert.Empty(Calls(near, moving));
        s.Handle(WalkWest(), 1);
        var off = Run(s, 1, 3);
        Assert.Equal(heard ? 1 : 0, Calls(off, moving).Count);
        Assert.Empty(Calls(off, callout));
        Assert.Empty(Calls(Run(At(240), 0, 1), callout));
    }

    static InstanceSessionPoe2 Sighted(string marker, int far, int sitting = 1)
    {
        string[] states = ["sitting"];
        var kind = new Poe2Monsters.Variety(Count, 1618, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"], SharedStates: states, AttackSpeed: 1000, MaximumAttackDistance: 7, MovementSpeed: 20, MaxAgroRange: 5, MinAgroRange: 5, ObjectSize: 3);
        var table = Poe2Bosses.Parse(Boss(Count, 1618, ""));
        var s = World([new Poe2Monster(Count, 1618, 15, new MonsterObjectPoe2(400, 200, 1000, kind.Components, SharedStates: states), kind, null, new Poe2Monsters.Attack(1, 1, 1000, 7, 21391, 26777))],
            triggers: [.. Poe2QuestMarkers.Triggers([new("Metadata/Terrain/Gallows/Act1/1_15/Objects/" + marker, null, null, 200 + far, 200, 0)])], bosses: table);
        s.SetMonsterState(0, "sitting", sitting);
        return s;
    }

    static string Boss(string id, int row, string skills) =>
        $"{{\"bosses\":[{{\"id\":\"{id}\",\"row\":{row},\"name\":\"B\",\"areas\":[{{\"area\":\"G1_15\",\"level\":15}}],\"killFlag\":null,\"bar\":true,\"skills\":[{skills}]}}]}}";

    [Theory]
    [InlineData("CountFirstSighting", "first_encounter", 50)]
    [InlineData("CountSecondSighting", "second_encounter", 87)]
    [InlineData("CountThirdSighting", "third_encounter", 87)]
    public void The_Count_speaks_once_as_she_reaches_a_marker_while_he_sits(string marker, string function, int radius)
    {
        var s = Sighted(marker, radius);
        var call = InstanceGealPoe2.CallFunction(s.MonsterId(0), function);
        Assert.Single(Calls(Run(s, 0, 1), call));
        Assert.Empty(Calls(Run(Sighted(marker, radius + 1), 0, 1), call));
        Assert.Empty(Calls(Run(Sighted(marker, radius, sitting: 0), 0, 1), call));
        Poe2QuestMarkers.CountSpeaks = false;
        try { Assert.Empty(Calls(Run(Sighted(marker, radius), 0, 1), call)); }
        finally { Poe2QuestMarkers.CountSpeaks = true; }
    }

    static InstanceSessionPoe2 WolfHowls()
    {
        string[] states = ["faded", "moonlight", "poem_selector"];
        var kind = new Poe2Monsters.Variety(Wolf, 1622, [.. MonsterObjectPoe2.BaseComponents, "StateMachine"], SharedStates: states, AttackSpeed: 1000, MaximumAttackDistance: 7, MovementSpeed: 20, MaxAgroRange: 100, MinAgroRange: 100, ObjectSize: 3);
        var table = Poe2Bosses.Parse(Boss(Wolf, 1622, "{\"effect\":4949,\"id\":\"" + Act1BossScripts.FogFade + "\",\"active\":\"empty_action_spell\",\"castMs\":1000,\"levels\":[[1,0,0]]}"));
        var howl = Act1BossScripts.PutridWolfScript.Phases[0].Moves.First(m => m.Effect == Act1BossScripts.FogFade) with { FirstAfterSeconds = 0, CooldownSeconds = 40, FollowUp = null };
        return World([new Poe2Monster(Wolf, 1622, 15, new MonsterObjectPoe2(215, 200, 1_000_000, kind.Components, SharedStates: states, Skills: Poe2Bosses.SkillsFor(table.Find(Wolf)!, 15, new Poe2Monsters.Attack(1, 1, 1000, 7, 21391, 26777))),
            kind, null, new Poe2Monsters.Attack(1, 1, 1000, 7, 21391, 26777))], bosses: table, script: new BossScriptPoe2 { Phases = [new BossPhasePoe2("one") { Moves = [howl] }] });
    }

    [Fact]
    public void The_Putrid_Wolf_says_the_next_poem_at_each_howl()
    {
        var s = WolfHowls();
        var sent = Run(s, 0, 140);
        List<(double T, int N, int At)> poems = [.. sent.SelectMany((x, at) => Enumerable.Range(1, 4).Where(n => x.M.SequenceEqual(InstanceGealPoe2.CallFunction(s.MonsterId(0), $"fog_poem_{n}"))).Select(n => (x.T, n, at)))];
        Assert.True(poems.Count >= 3, $"{poems.Count}");
        Assert.All(poems.Zip(poems.Skip(1)), p => Assert.Equal(p.First.N % 4 + 1, p.Second.N));
        Assert.All(poems, p => Assert.True(sent[p.At + 1].M is [0x02, 0xf9, ..] && sent[p.At + 1].T == p.T));   // poem_selector with it
        double howl = sent.First(x => x.M is [0x01, 0xc8, ..] or [0x01, 0xca, ..]).T;
        Assert.InRange(poems[0].T - howl, 3.3, 3.4);
        Assert.Equal(poems[^1].N, s.BossStateValue(0, "poem_selector"));
    }

    [Fact]
    public void Without_the_switch_there_is_no_poem()
    {
        Act1BossScripts.FogPoems = false;
        try { Assert.DoesNotContain(Run(WolfHowls(), 0, 10), x => x.M is [0x02, 0xba, ..]); }
        finally { Act1BossScripts.FogPoems = true; }
    }
}
