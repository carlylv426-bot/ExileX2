using GameServer.Core.Protocol.Instance;

namespace GameServer.TestSupport;

/// <summary>What every answer to an item's use begins with.</summary>
static class ItemUses
{
    /// <summary>The answer without the message its sound comes by (S→C 0x297): it is there, before all else, once, and names the item used.</summary>
    public static IReadOnlyList<byte[]> Heard(this IReadOnlyList<byte[]> reply, uint typeHash)
    {
        Assert.NotEmpty(reply);
        Assert.Equal(InstanceSessionPoe2.ItemUsed(typeHash), reply[0]);
        byte[][] rest = [.. reply.Skip(1)];
        Assert.DoesNotContain(rest, m => (m[0] << 8 | m[1]) == InstanceSessionPoe2.ItemUsedId);
        return rest;
    }
}
