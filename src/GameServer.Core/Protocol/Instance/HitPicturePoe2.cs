using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// What an action hit (0x1cd, <see cref="InstanceSkillsPoe2.ActionHit"/>) tells the client to show and to play: the types it dealt, how strong it was and the
/// skill it came from.
/// <list type="bullet">
/// <item>flags, bits 0 to 4: the types that dealt damage (physical, cold, fire, lightning, chaos), 0x20: a critical hit;</item>
/// <item>the u16 behind the target: bits 0-2 the type that dealt most, bits 3-5 how strong that type's part was, bits 6-8 how strong the physical part was,
/// bits 9-13 which further types were strong enough for an effect of their own;</item>
/// <item>kind bit 0x80, a u32: the skill. The client (1.0.1: 0x1418d5090) takes the skill of the hit's action, and this one when the action has ended; with
/// neither it plays the hit without the skill's effect.</item>
/// </list>
/// The strength weighs the target's flinch (max(0.35, min(1, strength / 7 × 10))), the push of its body (0x1418d5870) and picks the effect and its sound
/// (0x1419c9b20). Recorded on the official server (28 and 29 Dec, 1.0.1): strength 0 is a hit that is hardly felt, 117 of the player's 3609.
/// The strength is 14 times the part's share of the target's ailment threshold, cut to a whole number and at most 7 (so half the threshold is full
/// strength); the physical one is a share of the target's maximum life. Both read from the hits of a single type, where the damage is the part.
/// </summary>
public static class HitPicturePoe2
{
    /// <summary>Whether a hit tells its types, its strength and its skill (env <c>Game_POE2_HIT_PICTURE</c>, on unless "0": strength 0, the caller's types, no skill).</summary>
    public static bool Enabled { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_HIT_PICTURE") != "0";

    /// <summary>Whether cold is told as type 1 and fire as type 2 (env <c>Game_POE2_COLD_BEFORE_FIRE</c>, on unless "0": the other way round, in the order of the
    /// names, as was guessed). Recorded (29 Dec, 1.0.1): all 3077 hits that build up freeze have the bit 0x02; a hit with that bit alone names type 1, one with
    /// 0x04 alone type 2 and never builds up freeze (222); the further types agree with the bits in every hit. The skeletons' fire casters deal 0x04 alone.</summary>
    public static bool ColdBeforeFire { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_COLD_BEFORE_FIRE") != "0";

    /// <summary>Whether a critical hit is told (env <c>Game_POE2_CRITICALS_TOLD</c>, on unless "0"). The client rolls none and shows and plays only what the flag
    /// says. Recorded (28 Dec, 1.0.1): the player's hits with it deal 2.1 times as much as those without (111 and 1855), and 22 of 420 on her have it.</summary>
    public static bool CriticalsTold { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_CRITICALS_TOLD") != "0";

    public const byte CriticalFlag = 0x20;

    /// <summary>The strength from 0 to 7 of a part of a hit against what it is measured by.</summary>
    public static int Strength(double part, double measure) => part <= 0 || measure <= 0 ? 0 : (int)Math.Clamp(Math.Floor(14 * part / measure + 1e-9), 0, 7);

    /// <summary>The number the client reads behind the hit's target.</summary>
    public static ushort Picture(DamagePoe2 dealt, double ailmentThreshold, double maximumLife)
    {
        if (dealt.Total <= 0) return 0;
        var main = DamagePoe2.Types[0];
        foreach (var type in DamagePoe2.Types) if (dealt[type] > dealt[main]) main = type;
        int picture = Bit(main) | Strength(dealt[main], ailmentThreshold) << 3 | Strength(dealt.Physical, maximumLife) << 6;
        foreach (var type in DamagePoe2.Types) if (type != main && Strength(dealt[type], ailmentThreshold) > 0) picture |= 1 << 9 + Bit(type);
        return (ushort)picture;
    }

    /// <summary>The flags' bits of the types that dealt damage.</summary>
    public static byte TypeBits(DamagePoe2 dealt)
    {
        int bits = 0;
        foreach (var type in DamagePoe2.Types) if (dealt[type] > 0) bits |= 1 << Bit(type);
        return (byte)bits;
    }

    /// <summary>The number of a type in a hit: its bit in the flags and among the further types, and the main type.</summary>
    internal static int Bit(DamageType type) => type switch
    {
        DamageType.Physical => 0, DamageType.Cold => ColdBeforeFire ? 1 : 2, DamageType.Fire => ColdBeforeFire ? 2 : 1, DamageType.Lightning => 3, _ => 4,
    };

    /// <summary>Writes the types, the strength and whether it was critical into an action hit, in place.</summary>
    internal static void Stamp(byte[] hit, DamagePoe2 dealt, double ailmentThreshold, double maximumLife, bool critical = false)
    {
        if (critical && CriticalsTold && dealt.Total > 0) hit[StunPoe2.ActionHitFlagsAt + 1] |= CriticalFlag;
        if (!Enabled || dealt.Total <= 0) return;
        ref byte types = ref hit[StunPoe2.ActionHitFlagsAt + 1];
        types = (byte)(types & 0xe0 | TypeBits(dealt));
        int at = InstanceSkillsPoe2.PictureAt(hit);
        ushort picture = Picture(dealt, ailmentThreshold, maximumLife);
        (hit[at], hit[at + 1]) = ((byte)(picture >> 8), (byte)picture);
    }

    /// <summary>The action hit with the part of its skill (kind bit 0x40, a u8; the client's strike looks for its low five bits, 1.0.1: 0x142227f30): bits 5-7 the skill's stat set, bits 0-4 how
    /// often this projectile or swing has struck before. Left out when both are 0. Recorded on the official server (28 and 29 Dec, 1.0.1, about 11,900 hits):
    /// Lightning Arrow's arrow has none, 0x01 where it struck again; its beams 0x20, those of its second contact 0x21; Lightning Rod's never.</summary>
    internal static byte[] WithPart(byte[] hit, int set, int before)
    {
        byte kind = hit[HitBuildupPoe2.KindAt];
        if (!Enabled || set is < 0 or > 7 || (set == 0 && before <= 0) || (kind & 0x10) == 0 || (kind & 0x40) != 0) return hit;
        int at = HitBuildupPoe2.KindAt + 3 + ((kind & 0x20) != 0 ? 1 : 0);
        byte[] told = [.. hit.AsSpan(0, at), (byte)(set << 5 | Math.Clamp(before, 0, 31)), .. hit.AsSpan(at)];
        told[HitBuildupPoe2.KindAt] |= 0x40;
        return told;
    }

    /// <summary>The action hit with the skill it came from.</summary>
    internal static byte[] WithSkill(byte[] hit, uint skill)
    {
        if (!Enabled || skill == 0 || (hit[HitBuildupPoe2.KindAt] & 0x80) != 0) return hit;
        byte kind = hit[HitBuildupPoe2.KindAt];
        int at = HitBuildupPoe2.KindAt + 1 + ((kind & 0x10) != 0 ? 2 : 0) + ((kind & 0x20) != 0 ? 1 : 0) + ((kind & 0x40) != 0 ? 1 : 0);
        byte[] told = [.. hit.AsSpan(0, at), (byte)(skill >> 24), (byte)(skill >> 16), (byte)(skill >> 8), (byte)skill, .. hit.AsSpan(at)];
        told[HitBuildupPoe2.KindAt] |= 0x80;
        return told;
    }
}
