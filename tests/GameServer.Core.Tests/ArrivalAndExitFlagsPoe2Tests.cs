using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>Flags of the moment, as recorded on the official server (28 Dec, 1.0.1): a new character's first steps, and the exits
/// that are off during a fight.</summary>
[Collection(SharedState.Name)]
public class ArrivalAndExitFlagsPoe2Tests : SharedState
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181"), WalkEast = Convert.FromHexString("00630080B400000000");

    static InstanceSessionPoe2 Session(string area, string[] flags, params AreaTransitionObjectPoe2[] exits) => Session(area, flags, 0, exits);

    static InstanceSessionPoe2 Session(string area, string[] flags, uint experience, params AreaTransitionObjectPoe2[] exits)
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 100, Experience: experience), walkSpeed: 10, area: Poe2Areas.ById(area), exits: exits, questFlags: flags,
            quests: new Poe2Quests(["WashedUp", "G1_1AudioStandUp", InstanceSessionPoe2.ExitsOff, "CanopyQuestBossDefeated", "CanopyQuestBossAltarSeen"], []));
        s.Handle(AreaGenerated, 0);
        return s;
    }

    [Fact]
    public void A_new_character_lies_until_her_first_act_and_then_stands_up()
    {
        // The choice of a movement type, as the official client sent it, and a walk key.
        byte[] choice = Convert.FromHexString("01B70120002909005BFF00FFFFFF12FFFFFB74")[2..];
        foreach (byte[] act in new[] { [.. BitConverter.GetBytes(InstanceSkillsPoe2.UseSkillId).Take(2).Reverse(), .. choice], WalkEast })
        {
            var s = Session("G1_1", []);
            Assert.DoesNotContain(s.Tick(30), m => m.AsSpan().StartsWith(new byte[] { 0x01, 0xc8 }));
            Assert.Empty(s.QuestFlags.Intersect(["WashedUp", "G1_1AudioStandUp"]));

            var started = Assert.Single(s.Handle(act, 31));
            Assert.Equal(InstanceSkillsPoe2.ActionStarted(s.PlayerId, 200, 200, 200, 200, 0x2000b7d9, 0), started);
            Assert.Empty(s.Handle(WalkEast, 32));                       // she does not walk yet, nor get up again
            s.Tick(32.95);
            Assert.DoesNotContain("WashedUp", s.QuestFlags);
            s.Tick(33.05);
            Assert.Superset(new HashSet<string> { "WashedUp", "G1_1AudioStandUp" }, s.QuestFlags.ToHashSet());

            byte[] over = InstanceProgressionPoe2.ComponentUpdate(s.PlayerId, InstanceProgressionPoe2.PlayerComponent, [0, 0]);
            Assert.DoesNotContain(s.Tick(37.1), m => m.AsSpan().SequenceEqual(over));
            Assert.Equal((200, 200), s.PlayerCellAt(37.1));
            Assert.Contains(s.Tick(37.25), m => m.AsSpan().SequenceEqual(over));
            Assert.True(s.PlayerCellAt(39).X > 200);                      // the key held meanwhile
        }
    }

    [Fact]
    public void Only_a_new_character_on_the_Riverbank_is_created_lying()
    {
        static byte[] Created(InstanceSessionPoe2 s) => s.EnterWorld().First(m => m.Length > 200 && m[0] == 0x02 && m[1] == 0xf7);
        static int Differs(byte[] a, byte[] b) => Assert.Single(Enumerable.Range(0, a.Length), i => a[i] != b[i]);
        var lies = Created(Session("G1_1", []));
        InstanceSessionPoe2.WashedUpArrival = false;
        var stands = Created(Session("G1_1", []));
        InstanceSessionPoe2.WashedUpArrival = true;
        int at = Differs(stands, lies);
        Assert.Equal((0, 1), (stands[at], lies[at]));
        var player = new PlayerObjectPoe2(200, 200, 100);
        // The flags, one byte of the client's own, then the input device (as recorded: 01 00 04).
        Assert.Equal(Differs(player.Blob(), (player with { WashedUp = true }).Blob()) + 2, Differs(player.Blob(), (player with { InputDevice = 4 }).Blob()));
        foreach (var old in new[] { Session("G1_1", ["WashedUp"]), Session("G1_1", ["Visited-G1_2"]), Session("G1_1", [], experience: 10), Session("G1_2", []) })
            Assert.DoesNotContain(old.Handle(WalkEast, 1).Concat(old.Tick(2)), m => Convert.ToHexString(m).Contains("2000B7D9"));
    }

    [Fact]
    public void One_who_does_not_lie_is_washed_up_with_her_first_step_and_stands_up_two_seconds_later()
    {
        var s = Session("G1_1", [], experience: 10);
        s.Tick(1);
        Assert.DoesNotContain("WashedUp", s.QuestFlags);
        s.Handle(WalkEast, 2);
        s.Tick(2.05);
        Assert.Contains("WashedUp", s.QuestFlags);
        s.Tick(4);
        Assert.DoesNotContain("G1_1AudioStandUp", s.QuestFlags);
        s.Tick(4.1);
        Assert.Contains("G1_1AudioStandUp", s.QuestFlags);

        var elsewhere = Session("G1_2", []);
        elsewhere.Handle(WalkEast, 2);
        elsewhere.Tick(2.05);
        Assert.DoesNotContain("WashedUp", elsewhere.QuestFlags);
    }

    [Fact]
    public void The_exits_are_off_until_the_King_is_dead_and_never_at_an_entry()
    {
        var s = Session("G1_12", [InstanceSessionPoe2.ExitsOff], new AreaTransitionObjectPoe2(205, 200, 0x3f70));
        Assert.DoesNotContain(InstanceSessionPoe2.ExitsOff, s.QuestFlags);
        void Click(double at)
        {
            s.Handle(Convert.FromHexString($"{InstanceSkillsPoe2.UseSkillId:X4}002000C2660408FF08{s.ExitId(0):X8}000000CD000000C8"), at);
            s.Tick(at + 2);
        }
        _ = s.SetQuestFlags([InstanceSessionPoe2.ExitsOff]).ToList();
        Click(1);
        Assert.Null(s.LeavingTo);
        _ = s.SetQuestFlags(["CanopyQuestBossDefeated"]).ToList();
        Assert.DoesNotContain(InstanceSessionPoe2.ExitsOff, s.QuestFlags);
        Click(5);
        Assert.Equal((ushort)0x3f70, s.LeavingTo);
        // Beaten a second time, in a new instance.
        var again = Session("G1_12", ["CanopyQuestBossDefeated"]);
        _ = again.SetQuestFlags([InstanceSessionPoe2.ExitsOff]).ToList();
        _ = again.SetQuestFlags(["CanopyQuestBossDefeated"]).ToList();
        Assert.DoesNotContain(InstanceSessionPoe2.ExitsOff, again.QuestFlags);
    }
}
