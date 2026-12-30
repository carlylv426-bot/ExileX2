using System.Buffers.Binary;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// A walk that ends in the call that began it is not told (env <c>Game_POE2_UNBEGUN_WALKS=0</c> turns it off): the client gets the stop alone.
///
/// Three client crashes in a walk without a goal (1.0.1, 0x14220c533, 28 and 29 Dec 2026) came right after a tick that gave several monsters a walk (0x64), its stop and an action
/// at once. The rule about monsters that wait (<c>EndsItsWait</c>) takes away the one place that was seen to make such ticks; this one holds for every place, where the messages leave.
/// That these ticks end the client is inferred from the three logs: many others passed without a crash, and how the client comes to a walk without a goal is not known.
/// <para>The player's own walk is left as it is: its answers belong to the client's inputs.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether a walk begun and ended in one call is left out.</summary>
    public static bool UnbegunWalksLeftOut { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_UNBEGUN_WALKS") != "0";

    // The id, the object's id, the cause, the phase and the step; then the direction as two compact numbers, 0 and 0 for a stop.
    private const int DirectionAt = 2 + 4 + 4 + 1 + 2;

    private IReadOnlyList<byte[]> WithoutUnbegunWalks(IReadOnlyList<byte[]> batch)
    {
        if (!UnbegunWalksLeftOut) return batch;
        HashSet<uint>? ended = null;            // whose walk ends further on in this batch
        HashSet<int>? left = null;
        for (int k = batch.Count - 1; k >= 0; k--)
        {
            var m = batch[k];
            if (m.Length < DirectionAt + 2 || BinaryPrimitives.ReadUInt16BigEndian(m) != InstanceMovementPoe2.DirectionMoveEchoId) continue;
            uint who = BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
            if (who == PlayerId) continue;
            if (m[DirectionAt] == 0 && m[DirectionAt + 1] == 0) (ended ??= []).Add(who);
            else if (ended?.Contains(who) == true) (left ??= []).Add(k);
        }
        return left is null ? batch : [.. batch.Where((_, k) => !left.Contains(k))];
    }
}
