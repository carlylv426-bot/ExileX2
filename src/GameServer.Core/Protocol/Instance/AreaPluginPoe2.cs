using System.Buffers.Binary;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// What a terrain plugin of the area is told in 0x1e: the plugin's TerrainPlugins hash and its bytes. The client (1.0.1, build 27643583) reads the
/// message's last vector (+0x188, there with bit 3 of flag byte +0x2e) at 0x1421b7970: a u16 of flags, then one part for each. Bit 5 is the list of
/// plugins: a u8 count, then a u16 hash, a u16 length and the bytes for each, every number little-endian (the message's own are big-endian).
/// The other parts are never sent. All bytes must be read, else the client throws "Extra data is malformed".
/// </summary>
public sealed record AreaPluginPoe2(ushort Id, IReadOnlyList<byte> Data)
{
    const ushort PluginList = 0x20;

    /// <summary>The vector's bytes for one plugin.</summary>
    public byte[] Extra()
    {
        var b = new byte[7 + Data.Count];
        BinaryPrimitives.WriteUInt16LittleEndian(b, PluginList);
        b[2] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(3), Id);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(5), checked((ushort)Data.Count));
        for (int i = 0; i < Data.Count; i++) b[7 + i] = Data[i];
        return b;
    }
}
