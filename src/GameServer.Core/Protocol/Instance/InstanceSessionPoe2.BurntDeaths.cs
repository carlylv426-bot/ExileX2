using System.Buffers.Binary;
using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// A monster that dies ignited is given the buff visual_burnt_death (row 358): its picture (BuffVisuals row 2078, burnt_death) plays StatusAilments/Ignited_death.epk
/// on the body. Recorded on the official server (29 Dec 2026, 1.0.1): 204 of 204 monsters that died ignited, none of 1,931 others. In 142 of them the killing hit itself
/// had set them alight: the ignite stands in front of the life at 0, the burnt death behind it, both in the hit's place of the frame. No source, no time, no values.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether they are (env <c>Game_POE2_BURNT_DEATHS</c>, on unless "0").</summary>
    public static bool BurntDeaths { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_BURNT_DEATHS") != "0";

    internal const string BurntDeathBuff = "visual_burnt_death", IgnitedBuff = "ignited";

    private (int Ignited, int Burnt)? _burntRows;                            // BuffDefinitions rows
    private readonly Dictionary<uint, HashSet<ushort>> _burning = [];        // a monster: the numbers of the ignites that the client was told

    // Set while the ailments of a hit that has killed are asked for: ApplyHitAilments then only looks whether it ignites.
    private bool _killingHit;
    private Random? _burntDice;
    // Rolls of its own, so that a hit that kills moves no other roll of the session.
    internal Random BurntDice { get => _burntDice ??= ServerRandom.Create(); set => _burntDice = value; }

    private List<byte[]> OfKillingHit(Func<IEnumerable<byte[]>> ailments)
    {
        if (!BurntDeaths) return [];
        _killingHit = true;
        try { return [.. ailments()]; }
        finally { _killingHit = false; }
    }

    // The ignite of a hit that has killed: shown, and no more. It deals no damage and counts for nothing.
    private IEnumerable<byte[]> KillingIgnite(int i, double chance, double seconds, double now) =>
        MonsterIgnited(i, now) || HasBuff(MonsterId(i), IgnitedBuff, now) || BurntDice.NextDouble() >= chance ? [] : ApplyBuff(MonsterId(i), IgnitedBuff, seconds, now);

    internal IReadOnlyList<byte[]> WithBurntDeaths(IReadOnlyList<byte[]> batch)
    {
        if (!BurntDeaths || Buffs.Find(IgnitedBuff) is null || Buffs.Find(BurntDeathBuff) is null) return batch;
        var (ignited, burntRow) = _burntRows ??= (Buffs.Find(IgnitedBuff)!.Row, Buffs.Find(BurntDeathBuff)!.Row);
        List<byte[]>? sent = null;
        HashSet<byte[]> moved = new(ReferenceEqualityComparer.Instance);     // ignites that stand in front of their death now
        for (int n = 0; n < batch.Count; n++)
        {
            byte[] m = batch[n];
            if (moved.Contains(m)) continue;
            uint on = m.Length >= 13 ? BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) : 0;
            if (m.Length < 13 || MonsterSlot(on) is null)
            {
                sent?.Add(m);
                continue;
            }
            ushort id = BinaryPrimitives.ReadUInt16BigEndian(m);
            if (id is InstanceProtocolPoe2.CreateObjectId or InstanceProtocolPoe2.RemoveObjectId) _burning.Remove(on);
            else if (IsIgnite(m, on)) NoteIgnite(m, on);
            else if (id == InstanceBuffsPoe2.RemoveBuffId && m.Length >= 15) _burning.GetValueOrDefault(on)?.Remove(BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(13)));
            else if (InstanceCombatPoe2.IsDeath(m, out _))
            {
                byte[]? own = batch.Skip(n + 1).TakeWhile(a => !IsCreation(a, on)).FirstOrDefault(a => IsIgnite(a, on));
                if (own is not null || _burning.GetValueOrDefault(on) is { Count: > 0 })
                {
                    sent ??= [.. batch.Take(n)];
                    if (own is not null)
                    {
                        moved.Add(own);
                        NoteIgnite(own, on);
                        sent.Add(InPlaceOf(m, own));
                    }
                    sent.Add(m);
                    sent.Add(InPlaceOf(m, InstanceBuffsPoe2.AddBuff(on, NextBuffInstance(on), (ushort)burntRow)));
                    continue;
                }
            }
            sent?.Add(m);
        }
        return sent ?? batch;

        static byte[] InPlaceOf(byte[] death, byte[] m)
        {
            death.AsSpan(6, 7).CopyTo(m.AsSpan(6));
            return m;
        }
        static bool IsCreation(byte[] m, uint on) => m.Length >= 6 && BinaryPrimitives.ReadUInt16BigEndian(m) == InstanceProtocolPoe2.CreateObjectId
            && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == on;
        bool IsIgnite(byte[] m, uint on) => m.Length >= 17 && BinaryPrimitives.ReadUInt16BigEndian(m) == InstanceBuffsPoe2.AddBuffId
            && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == on && BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(15)) == ignited;
        void NoteIgnite(byte[] m, uint on)
        {
            if (!_burning.TryGetValue(on, out var numbers)) _burning[on] = numbers = [];
            numbers.Add(BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(13)));
        }
    }
}
