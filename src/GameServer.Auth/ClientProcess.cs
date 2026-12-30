using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;

/// <summary>The program at the other end of a login connection. Auth only listens on loopback, so it runs on this machine and Windows knows it. Nothing read in
/// the login's messages tells a started client from one that logs in again: the machine ids stay, the key is new for each connection, the Steam token is not read.</summary>
sealed record ClientProcess(int Id, DateTime Started, string Name)
{
    /// <summary>Whether it is the game itself. Behind a relay it would be the relay, which says nothing about the game.</summary>
    public bool IsGame => Name.StartsWith("PathOfExile", StringComparison.OrdinalIgnoreCase);

    /// <summary>The program that owns the connection from <paramref name="client"/> to <paramref name="server"/>, or null when it cannot be told.</summary>
    public static ClientProcess? Of(EndPoint? client, EndPoint? server)
    {
        if (!OperatingSystem.IsWindows() || client is not IPEndPoint from || server is not IPEndPoint to) return null;
        try
        {
            int size = 0;
            byte[] table = [];
            uint result;
            // The table may grow between the two calls.
            while ((result = GetExtendedTcpTable(table, ref size, false, InterNetwork, OwnerPidConnections, 0)) == InsufficientBuffer) table = new byte[size + 1024];
            if (result != 0) return null;
            int rows = BinaryPrimitives.ReadInt32LittleEndian(table);
            for (int i = 0; i < rows; i++)
            {
                // MIB_TCPROW_OWNER_PID: state, local address and port, remote address and port, process id
                var row = table.AsSpan(4 + i * 24, 24);
                if (!Is(row[4..], from) || !Is(row[12..], to)) continue;
                using var process = Process.GetProcessById(BinaryPrimitives.ReadInt32LittleEndian(row[20..]));
                return new(process.Id, process.StartTime.ToUniversalTime(), process.ProcessName);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }   // ended, or not ours to look at
        return null;
    }

    private static bool Is(ReadOnlySpan<byte> row, IPEndPoint end) =>
        new IPAddress(row[..4]).Equals(end.Address.MapToIPv4()) && BinaryPrimitives.ReadUInt16BigEndian(row[4..]) == end.Port;

    private const int InterNetwork = 2, OwnerPidConnections = 4;
    private const uint InsufficientBuffer = 122;

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(byte[] table, ref int size, bool order, int family, int tableClass, uint reserved);
}
