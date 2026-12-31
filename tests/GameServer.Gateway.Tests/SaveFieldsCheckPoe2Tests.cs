extern alias auth;

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using InstanceDirectory = auth::InstanceDirectory;

namespace GameServer.Gateway.Tests;

/// <summary>The Gateway's question to Auth at its start (Program.Poe2SaveFields.cs), over the real line.</summary>
public sealed class SaveFieldsCheckPoe2Tests
{
    static readonly TimeSpan Again = TimeSpan.FromMilliseconds(50);

    static (TcpListener Listener, int Port) Listen()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return (listener, ((IPEndPoint)listener.LocalEndpoint).Port);
    }

    [Fact]
    public async Task An_Auth_of_the_same_build_is_not_worth_a_line()
    {
        var (listener, port) = Listen();
        using var _ = listener;
        var serving = new InstanceDirectory(new InstanceRegistry()).ServeControlAsync(listener);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        Assert.Null(await Program.Poe2SaveFieldsCheck(port, Again, stop.Token));
    }

    // It knows no such question: it looks for the ticket first and does not find it.
    [Fact]
    public async Task An_older_Auth_is_named()
    {
        var (listener, port) = Listen();
        using var _ = listener;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var serving = Task.Run(async () =>
        {
            while (true)
            {
                using var tcp = await listener.AcceptTcpClientAsync(stop.Token);
                using var reader = new StreamReader(tcp.GetStream(), Encoding.UTF8, leaveOpen: true);
                if (await reader.ReadLineAsync(stop.Token) is not null)
                    await tcp.GetStream().WriteAsync(Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"unknown ticket 0x00000000\"}\n"), stop.Token);
            }
        });
        Assert.Contains("Auth is an OLDER BUILD", await Program.Poe2SaveFieldsCheck(port, Again, stop.Token));
    }

    [Fact]
    public async Task An_Auth_that_starts_later_is_asked_then()
    {
        var (listener, port) = Listen();
        listener.Stop();
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var check = Program.Poe2SaveFieldsCheck(port, Again, stop.Token);
        await Task.Delay(200);
        Assert.False(check.IsCompleted);
        using var later = new TcpListener(IPAddress.Loopback, port);
        later.Start();
        var serving = new InstanceDirectory(new InstanceRegistry()).ServeControlAsync(later);
        Assert.Null(await check);
    }

    [Fact]
    public async Task An_interrupted_schema_reply_retries_and_cancellation_stops_before_another_connection()
    {
        // Part 1: accept the probe, close the first schema request without an answer, then answer the retry with a matching schema.
        {
            var (listener, port) = Listen();
            using var _ = listener;
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            int requests = 0;
            var serving = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    using var tcp = await listener.AcceptTcpClientAsync(stop.Token);
                    using var reader = new StreamReader(tcp.GetStream(), Encoding.UTF8, leaveOpen: true);
                    if (await reader.ReadLineAsync(stop.Token) is null) continue;   // probe connection
                    if (Interlocked.Increment(ref requests) == 1) continue;        // close first request without an answer
                    var reply = new ControlResponse { Ok = true, Build = SaveFields.Build, SaveFields = [.. SaveFields.Known] };
                    string line = JsonSerializer.Serialize(reply, InstanceControl.Json) + "\n";
                    await tcp.GetStream().WriteAsync(Encoding.UTF8.GetBytes(line), stop.Token);
                }
            });

            Assert.Null(await Program.Poe2SaveFieldsCheck(port, Again, stop.Token));
            Assert.Equal(2, Volatile.Read(ref requests));
            stop.Cancel();
            try { await serving; } catch (OperationCanceledException) { }
        }

        // Part 2: cancel while waiting to retry after an interrupted request; no further connection is made.
        {
            var (listener, port) = Listen();
            using var _ = listener;
            using var serverStop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var checkStop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            int connections = 0, requests = 0;
            var firstInterrupted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var serving = Task.Run(async () =>
            {
                while (!serverStop.IsCancellationRequested)
                {
                    using var tcp = await listener.AcceptTcpClientAsync(serverStop.Token);
                    Interlocked.Increment(ref connections);
                    using var reader = new StreamReader(tcp.GetStream(), Encoding.UTF8, leaveOpen: true);
                    if (await reader.ReadLineAsync(serverStop.Token) is null) continue;
                    Interlocked.Increment(ref requests);
                    firstInterrupted.TrySetResult();
                }
            });

            var check = Program.Poe2SaveFieldsCheck(port, TimeSpan.FromSeconds(10), checkStop.Token);
            await firstInterrupted.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Task.Delay(50);
            checkStop.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => check);
            await Task.Delay(100);
            Assert.Equal((2, 1), (Volatile.Read(ref connections), Volatile.Read(ref requests)));
            serverStop.Cancel();
            try { await serving; } catch (OperationCanceledException) { }
        }
    }
}
