using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The Hooded One is not created once he has left an island of Act 4: made in that state he has no body, but his name stays on the
/// client's map (seen on Shrike Island). Matiki's cages keep their icon until the server says otherwise.</summary>
public class GoneMarksPoe2Tests
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static readonly Poe2QuestObjects.PieceMentor Mentor = Poe2QuestObjects.PieceMentors[2];
    const string ThirdTalk = "Act4HoodedMentorSummonThirdPieceConvoSeen", Freed = "KaruiElderFreed", Killed = "G4_7ScourgeKilled";
    static readonly Poe2Quests Quests = new([Mentor.Killed, Mentor.Summoned, Mentor.SeenBefore, ThirdTalk, Freed, Killed,
        .. Poe2QuestObjects.PieceMentors.Select(m => m.Killed)], [new("G1_town", 0x3f70, 1, true)]);

    static InstanceSessionPoe2 Session(params string[] flags)
    {
        string path = Path.Combine(Path.GetTempPath(), $"quest-objects-gone-{Guid.NewGuid():N}.json");
        string Row(string id, string states) => $$"""{"id":"{{id}}","components":["Positioned","BaseEvents","Animated","InteractionAction","NPC","MinimapIcon","StateMachine"],"model":null,"sharedStates":[{{states}}]}""";
        File.WriteAllText(path, $"[{Row(Mentor.Npc, "[\"spawned\",0]")},{Row(Poe2QuestObjects.ElderShrike, "[\"hidden\",0],[\"freedom\",0]")}]");
        try
        {
            var objects = Poe2ServerObjects.InArea([new(Mentor.Npc, null, null, 210, 200, 0), new(Poe2QuestObjects.ElderShrike, null, null, 220, 200, 0)],
                Poe2QuestObjects.Load(path), []);
            Assert.Equal(2, objects.Count);
            return new(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 100, Mana: 30, ClassRow: 6), walkSpeed: 10,
                levelStarts: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], serverObjects: objects, questFlags: flags, quests: Quests, area: Poe2Areas.ById("G1_town"));
        }
        finally { File.Delete(path); }
    }

    // Created, removed or given a state: whatever names the object.
    static bool Names(IEnumerable<byte[]> sent, uint id) => sent.Any(m => Convert.ToHexString(m).Contains(id.ToString("X8"), StringComparison.Ordinal));
    const uint TheMentor = 0x1001, Matiki = 0x1002;

    [Fact]
    public void The_bosss_death_brings_the_Hooded_One_while_he_has_something_to_say()
    {
        var session = Session();
        var entering = session.Handle(AreaGenerated, 0);
        Assert.False(Names(entering, TheMentor));
        Assert.True(Names(entering, Matiki));
        Assert.True(Names(session.SetQuestFlags([Mentor.Killed]).ToList(), TheMentor));
        // The talk is seen on him, and he stays for the rest of the visit as the client leaves him.
        Assert.True(Names(session.SetQuestFlags([ThirdTalk, Mentor.SeenBefore]).ToList(), TheMentor));
    }

    [Fact]
    public void He_does_not_come_once_all_his_words_are_said()
    {
        var session = Session([ThirdTalk, .. Poe2QuestObjects.PieceMentors.Where(m => m != Mentor).Select(m => m.Killed)]);
        session.Handle(AreaGenerated, 0);
        var sent = session.SetQuestFlags([Mentor.Killed]).ToList();
        Assert.Contains(Mentor.SeenBefore, session.QuestFlags);
        Assert.False(Names(sent, TheMentor));
    }

    [Fact]
    public void On_a_later_visit_he_is_not_made_and_gets_no_state()
    {
        var session = Session(Mentor.Killed, Mentor.Summoned, Mentor.SeenBefore);
        Assert.False(Names(session.Handle(AreaGenerated, 0), TheMentor));
        Assert.False(Names(session.SetQuestFlags([ThirdTalk]).ToList(), TheMentor));
    }

    // Matiki's cage on the island has only an icon, which leads to him until he is free.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_cage_on_the_island_has_its_mark_until_Matiki_is_free(bool freed)
    {
        string path = Path.Combine(Path.GetTempPath(), $"quest-objects-cage-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, $$"""[{"id":"{{Poe2QuestObjects.ElderShrikeCage}}","components":["Positioned","BaseEvents","StateMachine","Animated","InteractionAction","MinimapIcon"],"model":null,"sharedStates":[["open",1],["interactable",0],["hidden",0],["hide",0]],"questFlagStates":[["hidden",1,"KaruiElderFreed"]]}]""");
        try
        {
            var cage = Assert.Single(Poe2ServerObjects.InArea([new(Poe2QuestObjects.ElderShrikeCage, null, null, 210, 200, 0)], Poe2QuestObjects.Load(path), []))
                .ForFlags(new HashSet<string>(freed ? [Freed] : []));
            Assert.Equal(freed ? 1 : 0, cage.State("hide"));
            Assert.Equal([(byte)(freed ? 0x00 : 0x02), 0], cage.Blob()[^2..]);   // the last component, then no tasks
        }
        finally { File.Delete(path); }
        Assert.False(Poe2QuestObjects.MadeWithoutMark(Poe2QuestObjects.SummonAlvaZiggurat, _ => 1));
    }

    // The cage in the Volcanic Warrens is opened by a click once Krutog is dead.
    [Theory]
    [InlineData(0, 0, 0, false)]
    [InlineData(1, 0, 0, true)]
    [InlineData(1, 1, 0, false)]
    [InlineData(1, 0, 1, false)]
    public void The_cage_of_the_warrens_has_its_mark_only_while_it_can_be_opened(int interactable, int open, int hidden, bool shown) =>
        Assert.Equal(!shown, Poe2QuestObjects.MadeWithoutMark(Poe2QuestObjects.ElderCage,
            s => s switch { "interactable" => interactable, "open" => open, "hidden" => hidden, _ => null }));
}
