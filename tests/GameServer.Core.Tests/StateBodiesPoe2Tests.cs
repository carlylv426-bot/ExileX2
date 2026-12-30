using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>She walks past one of each kind of monster the client gives no body, or a body by its states: through it or round it, as the client
/// (PORTING-POE2.md, "Bodies in the player's way").</summary>
[Collection(SharedState.Name)]
public sealed class StateBodiesPoe2Tests : IDisposable
{
    const string Scarab = "Metadata/Monsters/EtchedBeetles/MediumEtchedBeetleSummon", Plain = "Metadata/Monsters/Zombies/CourtGuardZombieUnarmed";

    // As monster_bodies.py writes them: VolatileBeetle.ot, Rathbreaker's, LandmarkRareBase.ot, a boss of the Maraketh trial, the Owl, one whose handler
    // runs at the change alone, and one that starts unseen by its own values.
    static readonly Poe2MonsterBodies Table = Poe2MonsterBodies.Parse("""
        {"Metadata/Monsters/EtchedBeetles/MediumEtchedBeetleSummon": {"states": [["collidable", 1, "body", true, "both"], ["collidable", 0, "body", false, "both"],
            ["visible", 0, "drawn", false, "both"], ["visible", 1, "drawn", true, "both"]]},
         "Flying": {"blocking": false},
         "Landmark": {"states": [["lr_collidable", 0, "body", false, "both"], ["lr_collidable", 1, "body", true, "both"]], "starts": {"lr_collidable": 1}},
         "Gone": {"states": [["non_collidable", 1, "body", false, "both"], ["non_collidable", 0, "body", true, "both"]]},
         "Change": {"states": [["no_collision", 1, "body", false, "both"], ["no_collision", 0, "body", true, "change"], ["floating", 0, "body", false, "change"]]},
         "Unseen": {"states": [["invis", 0, "body", true, "both"], ["invis", 1, "body", false, "both"], ["invis", 1, "drawn", false, "both"]], "starts": {"invis": 1}}}
        """);

    readonly bool _extras = MonsterObjectPoe2.AllowNoDataExtras, _fades = InstanceSessionPoe2.SummonsFadeIn, _bodies = InstanceSessionPoe2.StateBodies;
    public StateBodiesPoe2Tests() => (MonsterObjectPoe2.AllowNoDataExtras, InstanceSessionPoe2.SummonsFadeIn, InstanceSessionPoe2.StateBodies) = (true, true, true);
    public void Dispose() => (MonsterObjectPoe2.AllowNoDataExtras, InstanceSessionPoe2.SummonsFadeIn, InstanceSessionPoe2.StateBodies) = (_extras, _fades, _bodies);

    // The Warrior at (200, 200) on open ground and one monster at (215, 200) that stands.
    static InstanceSessionPoe2 InWorld(string id, bool dormant, params string[] states)
    {
        string[] components = [.. MonsterObjectPoe2.BaseComponents, .. states.Length > 0 ? ["StateMachine"] : Array.Empty<string>()];
        var variety = new Poe2Monsters.Variety(id, 2350, components, AttackSpeed: 1500, MaximumAttackDistance: 8, MovementSpeed: dormant ? 47 : 0,
            MaxAgroRange: dormant ? 105 : 0, ObjectSize: 2, SecondarySize: 3);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 5_000_000,
                Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))), walkable: (_, _) => true,
            monsters: [new Poe2Monster(id, 2350, 2, new MonsterObjectPoe2(215, 200, 20, components, SharedStates: states.Length > 0 ? states : null), variety, null,
                dormant ? new Poe2Monsters.Attack(1, 2, 1500, 8, 1, 1) : null)
                { Dormant = dormant }]) { PlayerBodiesEnabled = true, WalkArea = new(460, 460, (_, _) => 255), MonsterBodies = Table };
        session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds);
        return session;
    }

    static byte[] Right()
    {
        var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
        InstanceProtocol.CompactInt(w, 180); InstanceProtocol.CompactInt(w, 0); InstanceProtocol.CompactInt(w, 0); InstanceProtocol.CompactInt(w, 0);
        return w.U8(0).ToArray();
    }

    static List<(double At, byte[] Message)> Ticks(InstanceSessionPoe2 session, double from, double until)
    {
        var sent = new List<(double, byte[])>();
        for (double t = from; t <= until; t += 0.011) foreach (var m in session.Tick(t)) sent.Add((t, m));
        return sent;
    }

    // Walks her past the monster's cell; whether she went through it, straight on.
    static bool WalksThrough(InstanceSessionPoe2 session, double from)
    {
        session.Handle(Right(), from);
        double aside = 0;
        for (double t = from; t <= from + 1; t += 0.011) { session.Tick(t); aside = Math.Max(aside, Math.Abs(session.Walk.Cell(t).Y - 200)); }
        Assert.True(session.Walk.Cell(from + 1).X > 222, $"{session.Walk.Cell(from + 1)}");
        return aside == 0;
    }

    [Theory]
    [InlineData(Plain, "", 0, false)]
    [InlineData("Flying", "", 0, true)]
    [InlineData("Landmark", "lr_collidable", 1, false)]     // its type's own value, sent as such
    [InlineData("Gone", "non_collidable", 0, false)]
    [InlineData("Change", "no_collision floating", 0, false)]      // floating 0 takes the body when it becomes 0, not at the creation
    [InlineData("Unseen", "invis", 0, false)]       // drawn by the zero that is sent, not by its type
    public void She_goes_through_what_has_no_body_and_round_what_has_one(string id, string states, int sent, bool through)
    {
        var session = InWorld(id, false, states.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (states.Length > 0) Assert.Equal(sent, session.CurrentObject(0).State(states.Split(' ')[0]));
        Assert.Equal(through, WalksThrough(session, 0.1));
    }

    [Theory]
    [InlineData("Landmark", "lr_collidable", 0, true)]
    [InlineData("Gone", "non_collidable", 1, true)]
    [InlineData("Change", "no_collision", 1, true)]
    [InlineData("Unseen", "invis", 1, true)]
    public void A_state_that_changes_takes_the_body_and_gives_it_back(string id, string state, int without, bool through)
    {
        var session = InWorld(id, false, state);
        Assert.NotEmpty(session.SetMonsterState(0, state, without));
        Assert.Equal(through, WalksThrough(session, 0.1));

        session = InWorld(id, false, state);
        session.SetMonsterState(0, state, without);
        Ticks(session, 0.1, 0.2);
        Assert.NotEmpty(session.SetMonsterState(0, state, 1 - without));
        Assert.False(WalksThrough(session, 0.3));
    }

    [Fact]
    public void Switched_off_every_living_one_is_in_the_way()
    {
        InstanceSessionPoe2.StateBodies = false;
        Assert.False(WalksThrough(InWorld("Flying", false), 0.1));
    }

    // Its state messages: S→C 0x2f9 whose last six bytes are two states and no timer.
    static List<(double At, string States)> States(List<(double At, byte[] Message)> sent) =>
        [.. sent.Where(s => s.Message[0] == 0x02 && s.Message[1] == 0xf9).Select(s => (s.At, Convert.ToHexString(s.Message[^6..])))];

    static InstanceSessionPoe2 Summoned()
    {
        var session = InWorld(Scarab, true, "visible", "collidable");
        Assert.Contains(session.WakeDormant(0, (215, 200), 1).ToList(), m => m[0] == 0x02 && m[1] == 0xf7);
        return session;
    }

    [Fact]
    public void A_summoned_scarab_is_shown_and_then_in_the_way_with_the_recorded_bytes_and_times()
    {
        var states = States(Ticks(Summoned(), 1, 4));
        Assert.Equal(["020001000000", "020001000100"], states.Select(s => s.States));
        Assert.InRange(states[0].At - 1, 0.058, 0.080);      // 58 to 72 ms, and a tick of the test
        Assert.InRange(states[1].At - 1, 1.476, 1.500);
    }

    [Fact]
    public void She_walks_through_a_scarab_before_and_round_it_after()
    {
        Assert.True(WalksThrough(Summoned(), 1));
        var session = Summoned();
        Ticks(session, 1, 2.5);
        Assert.False(WalksThrough(session, 2.5));
    }

    [Fact]
    public void A_scarab_does_nothing_before_the_recorded_first_action()
    {
        var first = Ticks(Summoned(), 1, 5).Where(s => s.Message[0] == 0x00 && s.Message[1] == 0x64 || s.Message[0] == 0x01 && s.Message[1] == 0xc8).Select(s => s.At - 1);
        Assert.InRange(first.FirstOrDefault(-1), 2.56, 2.9);
    }

    [Fact]
    public void One_summoned_again_begins_unseen()
    {
        var session = Summoned();
        Ticks(session, 1, 2.6);
        Assert.Equal((1, 1), (session.CurrentObject(0).State("visible"), session.CurrentObject(0).State("collidable")));
        session._dormant[0] = true;
        _ = session.WakeDormant(0, (215, 200), 3).ToList();
        Assert.Equal((0, 0), (session.CurrentObject(0).State("visible"), session.CurrentObject(0).State("collidable")));
        Assert.True(WalksThrough(session, 3));
    }
}
