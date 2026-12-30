using System.Diagnostics;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;

namespace GameServer.Gateway.Tests;

/// <summary>What the client sends waits for the beat (InstanceSessionPoe2.AnswersInBeat; Agents/docs/poe2-hit-latency.md): every message is answered, in its order,
/// in the one frame the beat ends.</summary>
[Collection(SharedState.Name)]
public class AnswersInBeatPoe2Tests : SharedState
{
    static InstanceSessionPoe2 InWorld()
    {
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 100,
            Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))));
        session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        return session;
    }

    static byte[] Move(int dx, int dy)
    {
        var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
        foreach (int v in new[] { dx, dy, 0, 0 }) InstanceProtocol.CompactInt(w, v);
        return w.U8(0).ToArray();
    }

    static readonly byte[] KeyDown = Convert.FromHexString("02E60001"), KeyUp = Convert.FromHexString("02E60000"),
        Roll = Convert.FromHexString("01A500000001030400FF000000001000000007");

    static int Id(byte[] message) => message[0] << 8 | message[1];

    static IReadOnlyList<byte[]> Beat(InstanceSessionPoe2 session, double now, params byte[][] sent)
    {
        var frames = new Program.Poe2Frames();
        foreach (var message in sent) frames.Wait(at => session.AnswerInBeat(message, at));
        var made = frames.Beat(session, now);
        Assert.DoesNotContain(frames.Beat(session, now), m => Id(m) is InstanceMovementPoe2.DirectionMoveEchoId or InstanceSkillsPoe2.ActionStartedId);   // once
        return made;
    }

    static byte[] Echo(InstanceSessionPoe2 session, int dx, int dy) => InstanceMovementPoe2.DirectionMoveEcho(session.PlayerId, dx, dy, 200, 200);

    [Fact]
    public void A_beat_gives_her_the_newest_order_alone()
    {
        var session = InWorld();
        IEnumerable<byte[]> Orders(double now, params byte[][] sent) => Beat(session, now, sent).Where(m => Id(m) == InstanceMovementPoe2.DirectionMoveEchoId);
        Assert.Equal([Echo(session, 0, 0)], Orders(1, Move(180, 0), Move(0, 180), Move(0, 0)));
        Assert.False(session.Walk.Walking);
        // As at 807 s of 29 Dec: a key let go, the other 8 ms later.
        Assert.Equal([Echo(session, 0, 0)], Orders(1.033, Move(-127, 127), Move(0, 0)));
        Assert.Equal([Echo(session, 0, 180)], Orders(1.066, Move(0, 0), Move(0, 180)));
        Assert.True(session.Walk.Walking);
    }

    [Fact]
    public void An_order_before_her_teleport_and_other_objects_orders_stay()
    {
        var session = InWorld();
        byte[] teleport = InstanceMovementPoe2.Teleport(session.PlayerId, 300, 300), others = InstanceMovementPoe2.DirectionMoveEcho(session.PlayerId + 1, 180, 0, 5, 5);
        List<byte[]> beat = [Echo(session, 180, 0), Echo(session, 0, 0), others, teleport, Echo(session, 0, 180), others, Echo(session, 180, 0)];
        session.KeepNewestOrder(beat);
        Assert.Equal([Echo(session, 0, 0), others, teleport, others, Echo(session, 180, 0)], beat);
    }

    [Fact]
    public void A_key_pressed_and_let_go_in_one_beat_is_told_down_and_up()
    {
        var session = InWorld();
        session.Handle([0, 0x62, 0, 1], 0);          // names an input mode (WASD): the client is told of the key
        var made = Beat(session, 1, Move(180, 0), KeyDown, Roll, KeyUp).ToList();
        int down = made.FindIndex(m => m.SequenceEqual(InstanceSessionPoe2.SprintState(session.PlayerId, true)));
        int rolled = made.FindIndex(m => Id(m) == InstanceSkillsPoe2.ActionStartedId);
        Assert.InRange(down, 0, rolled - 1);
        Assert.Single(made, m => Id(m) == InstanceSkillsPoe2.ActionStartedId);
        Assert.False(session.Sprinting);
        for (double t = 1.033; t < 2.5; t += 0.033) session.Tick(t);
        Assert.False(session.Sprinting);        // let go: the roll becomes no sprint
    }

    [Fact]
    public void A_turn_and_an_action_in_one_beat_go_the_turned_way()
    {
        var session = InWorld();
        session.Handle(Move(180, 0), 0.9);
        var made = Beat(session, 1, Move(0, 180), Roll).ToList();
        int turned = made.FindIndex(m => Id(m) == InstanceMovementPoe2.DirectionMoveEchoId), rolled = made.FindIndex(m => Id(m) == InstanceSkillsPoe2.ActionStartedId);
        Assert.InRange(turned, rolled + 1, made.Count);     // as recorded: before it the client's roll out of an attack went a third of the way
        var from = session.Walk.Cell(1);
        for (double t = 1.033; t < 1.8; t += 0.033) session.Tick(t);
        Assert.Equal(from.X, session.Walk.Cell(1.8).X);
        Assert.InRange(session.Walk.Cell(1.8).Y - from.Y, 20, 50);
    }

    // The loop itself: the answer leaves with the beat's one frame end behind it, and no frame ends in between.
    [Fact]
    public async Task An_answer_leaves_directly_before_the_beats_frame_end()
    {
        var session = InWorld();
        var clock = Stopwatch.StartNew();
        var frames = new Program.Poe2Frames();
        var deliveries = new List<List<int>>();
        using var stop = new CancellationTokenSource();
        var loop = Program.RunPoe2PreciseFrames(build =>
        {
            lock (deliveries) deliveries.Add([.. build().Select(m => Id(m.Message)).Where(id => id != InstanceProtocolPoe2.FrameLengthId)]);
            return Task.CompletedTask;
        }, session, clock, frames, "answers in the beat", stop.Token);
        await Task.Delay(100);
        frames.Wait(now => session.AnswerInBeat(Move(180, 0), now));
        frames.Poke();
        await Task.Delay(200);
        stop.Cancel();
        await loop;
        Assert.All(deliveries, d => Assert.Equal([InstanceProtocolPoe2.FrameEndId], d.Where(id => id == InstanceProtocolPoe2.FrameEndId)));
        Assert.All(deliveries, d => Assert.Equal(InstanceProtocolPoe2.FrameEndId, d[^1]));
        Assert.Single(deliveries, d => d.Contains(InstanceMovementPoe2.DirectionMoveEchoId));
    }
}
