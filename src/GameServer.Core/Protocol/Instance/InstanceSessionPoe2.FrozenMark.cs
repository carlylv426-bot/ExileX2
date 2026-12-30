using System.Buffers.Binary;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// is_frozen, told with the buff of a freeze and taken back with it. The client (1.0.1) marks an actor as frozen by itself when a hit fills its freeze bar
/// (Actor +0x2b4, bit 2, 0x1422299c7) and drops the mark only when is_frozen goes to 0 (0x14223b2dc). While it is set the actor counts as one that cannot be frozen
/// (0x14222834f, 0x142228b8c), so without the stat a monster's freeze bar filled once and never again.
/// Recorded on the official server (29 Dec 2026, 1.0.1), 3 of 3 freezes, all of players: directly behind the 0x1eb and behind the 0x1ec, in the same place of the frame.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether it is told (env <c>Game_POE2_FROZEN_MARK</c>, on unless "0").</summary>
    public static bool FrozenMarkTold { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_FROZEN_MARK") != "0";

    /// <summary>is_frozen: its Stats row + 1.</summary>
    public const uint FrozenMarkStat = 1785;

    private int? _frozenRow;                                            // BuffDefinitions row
    private readonly Dictionary<uint, ushort> _frozenMarks = [];        // object: the number of the buff that was told to freeze it

    internal IReadOnlyList<byte[]> WithFrozenMarks(IReadOnlyList<byte[]> batch)
    {
        if (!FrozenMarkTold && _frozenMarks.Count == 0) return batch;
        List<byte[]>? sent = null;
        for (int n = 0; n < batch.Count; n++)
        {
            byte[] m = batch[n];
            sent?.Add(m);
            if (m.Length < 6) continue;
            ushort id = BinaryPrimitives.ReadUInt16BigEndian(m);
            uint on = BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
            if (id is InstanceProtocolPoe2.CreateObjectId or InstanceProtocolPoe2.RemoveObjectId) _frozenMarks.Remove(on);     // a new actor has no mark
            else if (id == InstanceBuffsPoe2.AddBuffId && FrozenMarkTold && m.Length >= 17 && IsFreeze(m))
            {
                bool marked = _frozenMarks.ContainsKey(on);
                _frozenMarks[on] = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(13));
                if (!marked) Tell(1);
            }
            else if (id == InstanceBuffsPoe2.RemoveBuffId && m.Length >= 15 && _frozenMarks.TryGetValue(on, out ushort number) && number == BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(13))
                && !batch.Skip(n + 1).Any(a => a.Length >= 17 && BinaryPrimitives.ReadUInt16BigEndian(a) == InstanceBuffsPoe2.AddBuffId && a.AsSpan(2, 4).SequenceEqual(m.AsSpan(2, 4)) && IsFreeze(a)))
            {
                _frozenMarks.Remove(on);
                Tell(0);
            }

            void Tell(int value)
            {
                byte[] told = InstanceCombatPoe2.StatsUpdate(on, [(FrozenMarkStat, value)]);
                m.AsSpan(6, 7).CopyTo(told.AsSpan(6));      // the same place of the frame
                (sent ??= [.. batch.Take(n + 1)]).Add(told);
            }
        }
        return sent ?? batch;

        bool IsFreeze(byte[] added) => (_frozenRow ??= Buffs.Find("frozen")?.Row ?? -1) == BinaryPrimitives.ReadUInt16BigEndian(added.AsSpan(15));
    }
}
