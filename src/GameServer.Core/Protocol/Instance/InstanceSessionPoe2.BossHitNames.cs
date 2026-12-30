using System.Buffers.Binary;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// What a boss's hit on the player (S→C 0x1cd) names. The client plays a hit with the effect of its skill, and one that names no action has none: a white burst
/// in place of the Rust King's red cut. Recorded on the official server, 28 and 29 Dec, 1.0.1, 409 hits of 21 bosses: none without an action. Three kinds, by
/// the skill alone (projectiles are <see cref="MonsterProjectileHit"/>'s):
/// <list type="bullet">
/// <item>his own action whose blow falls at once (melee, a charge, a GeometryAttack row without a growth): the action, no clone;</item>
/// <item>a part of it that the server tells (0x1f9, 0x1fa), whose row does not grow: the part's own number, clone 1;</item>
/// <item>either with a row that grows (ExpandMs): clone 2.</item>
/// </list>
/// All of them wait and are let go in the same frame (0x1ce), whatever the client's own strike does; the damage never waits (<see cref="HitPlacesPoe2.Releases"/>).
/// <para>Still without an action: a blow whose shape is the script's own (a circle, a cone or a line where the data has none the server tests), and one of a
/// part that is not told.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Env <c>Game_POE2_BOSS_HITS_NAMED</c>, on unless "0": only a boss's projectiles name their action, as before.</summary>
    public static bool BossHitsNamed { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_BOSS_HITS_NAMED") != "0";

    /// <summary>The action a hit is of: its number and the clone of it that strikes, 0 for the action itself.</summary>
    internal readonly record struct StrikingAction(ushort Sequence, byte CloneNumber);

    // The number of the part told last, by boss and skill.
    private readonly Dictionary<(int Boss, string Skill), ushort> _partsTold = [];

    private byte[] NotePart(int i, string effect, byte[] told)
    {
        _partsTold[(i, effect)] = PartSequence(told);
        return told;
    }

    // Where 0x1f9 and 0x1fa both have it, behind the skill.
    internal static ushort PartSequence(byte[] told) => BinaryPrimitives.ReadUInt16BigEndian(told.AsSpan(17));

    /// <summary>What a blow of <paramref name="skill"/> names: the cast's own action when it is that skill's, else the part <paramref name="told"/> or, without
    /// one, the last told of that skill; null when there is none.</summary>
    internal StrikingAction? ActionOf(int i, World.Poe2Bosses.Skill? skill, BossMoveCastPoe2? cast, ushort? told = null)
    {
        if (!BossHitsNamed || !HitPlacesPoe2.CanWait || skill is null) return null;
        bool own = told is null && cast?.Move.Effect == skill.Id;
        ushort? sequence = own ? cast!.Sequence : told ?? (_partsTold.TryGetValue((i, skill.Id), out ushort last) ? last : null);
        if (sequence is not { } s || s == NoActionSequence) return null;
        return new(s, skill.Geometry is { ExpandMs: > 0 } ? (byte)2 : own ? (byte)0 : (byte)1);
    }

    // The hit itself, waiting. One of the action itself waits by HitPlacesPoe2, as every melee hit that is sent at its contact.
    private byte[] NamedBossHit(int i, StrikingAction of, byte angle) =>
        InstanceSkillsPoe2.ActionHit(MonsterId(i), PlayerId, MonsterShotHitFlags, angle, of.Sequence, of.CloneNumber, applyNow: of.CloneNumber == 0);
}
