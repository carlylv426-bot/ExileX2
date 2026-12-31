using System.Net;
using System.Net.Sockets;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;
using GameServer.Core.World;

namespace GameServer.Gateway.Tests;

public sealed partial class Poe2InventorySavesTestsOverlap
{
    // The way through both servers: Auth refuses an Atlas without the session's number, which would close every session
    // of a character with a node to save.
    [Fact]
    public async Task The_gateway_saves_the_atlas_as_the_session_that_loaded_the_character()
    {
        ServeMaps();
        string key = _accounts.FindCharacter("First")!.Id.ToString("N");
        var state = Poe2Endgame.StateOf(key, name: "First")!;
        int node = state.Runnable[0].Id;
        Assert.NotNull(state.Complete(node));   // the write of it was lost with the last session
        uint ticket = await Login("Shared", 0);
        using var stop = new CancellationTokenSource();
        var answered = new TaskCompletionSource<ControlResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        ControlResponse? Answer(ControlRequest request)
        {
            if (request.Op != "set_atlas") return null;
            var reply = _directory.Handle(request);
            answered.TrySetResult(reply);
            return reply;
        }
        await ServeGateway(async () =>
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using var client = new TcpClient();
            await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint);
            var peer = await listener.AcceptTcpClientAsync();
            var opening = new LoginWriter();
            opening.U16(Poe2Build.Opening(InstanceProtocol.TicketId));
            opening.U32(ticket);
            opening.U16(Poe2Build.Opening(InstanceProtocol.HelloId));
            await client.GetStream().WriteAsync((byte[])[.. opening.ToArray(), .. new byte[21]]);

            var session = GatewayCall("HandlePoe2Async", peer, InstanceKeyring.Random(), stop.Token);
            var reply = await answered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            stop.Cancel();
            await session;

            Assert.True(reply.Ok, reply.Error);
            Assert.Contains(node, _accounts.FindCharacter("First")!.Poe2Atlas!.Completed);
        }, Answer);
    }

    // The items and the Atlas wait in queues of their own; Auth takes no number behind a later one.
    [Fact]
    public async Task A_sessions_saves_from_two_queues_reach_Auth_one_at_a_time_in_order()
    {
        var first = new TaskCompletionSource();
        var got = new List<(string Op, ulong Session, ulong Order)>();
        var send = Poe2InventorySaves.InSession(42, async (request, _) =>
        {
            got.Add((request.Op, request.Session, request.Order));
            if (got.Count == 1) await first.Task;
            return new() { Ok = true };
        });
        var items = send(new() { Op = "set_items" }, CancellationToken.None);
        var atlas = send(new() { Op = "set_atlas" }, CancellationToken.None);
        Assert.Single(got);
        first.SetResult();
        await Task.WhenAll(items, atlas);
        Assert.Equal([("set_items", 42ul, 1ul), ("set_atlas", 42ul, 2ul)], got);
    }

    [Fact]
    public async Task A_cancelled_waiter_consumes_no_order_and_a_throwing_sender_consumes_its_order_and_releases_the_next()
    {
        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var got = new List<(string Op, ulong Session, ulong Order)>();
        var send = Poe2InventorySaves.InSession(42, async (request, _) =>
        {
            got.Add((request.Op, request.Session, request.Order));
            if (got.Count == 1) await first.Task;
            if (request.Op == "throw_op") throw new InvalidOperationException("sender failed");
            return new() { Ok = true };
        });

        var held = send(new() { Op = "set_items" }, CancellationToken.None);
        Assert.Equal([("set_items", 42ul, 1ul)], got);

        using var cancelAtlas = new CancellationTokenSource();
        var cancelledAtlas = send(new() { Op = "set_atlas" }, cancelAtlas.Token);
        cancelAtlas.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelledAtlas);
        Assert.Single(got);

        var next = send(new() { Op = "set_progress" }, CancellationToken.None);
        first.SetResult();
        await Task.WhenAll(held, next);
        Assert.Equal([("set_items", 42ul, 1ul), ("set_progress", 42ul, 2ul)], got);

        await Assert.ThrowsAsync<InvalidOperationException>(() => send(new() { Op = "throw_op" }, CancellationToken.None));
        var afterThrow = await send(new() { Op = "set_items" }, CancellationToken.None);
        Assert.True(afterThrow.Ok);
        Assert.Equal([
            ("set_items", 42ul, 1ul),
            ("set_progress", 42ul, 2ul),
            ("throw_op", 42ul, 3ul),
            ("set_items", 42ul, 4ul),
        ], got);
    }
}
