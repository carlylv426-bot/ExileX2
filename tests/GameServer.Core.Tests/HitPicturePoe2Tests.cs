using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>What a hit tells the client to show and play: its types, its strength, its skill (HitPicturePoe2).</summary>
[Collection(SharedState.Name)]
public sealed class HitPicturePoe2Tests : IDisposable
{
    readonly (bool, bool, bool) _on = (HitPicturePoe2.Enabled, HitPicturePoe2.ColdBeforeFire, HitPicturePoe2.CriticalsTold);
    public void Dispose() => (HitPicturePoe2.Enabled, HitPicturePoe2.ColdBeforeFire, HitPicturePoe2.CriticalsTold) = _on;

    static ushort U16(byte[] m, int at) => BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(at));

    // Recorded on the official server, 28 and 29 Dec, 1.0.1: hits of one type alone, the life they took, the ailment threshold of the monster's level.
    [Theory]
    [InlineData(4, 144, 0)]
    [InlineData(9, 144, 0)]
    [InlineData(11, 144, 1)]
    [InlineData(16, 144, 1)]
    [InlineData(25, 144, 2)]
    [InlineData(28, 144, 2)]
    [InlineData(32, 144, 3)]
    [InlineData(39, 144, 3)]
    [InlineData(44, 144, 4)]
    [InlineData(47, 144, 4)]
    [InlineData(5, 15, 4)]
    [InlineData(6, 15, 5)]
    [InlineData(8, 15, 7)]
    [InlineData(23, 34, 7)]
    public void A_hit_is_as_strong_as_recorded(int damage, int threshold, int strength) => Assert.Equal(strength, HitPicturePoe2.Strength(damage, threshold));

    [Fact]
    public void The_picture_names_the_greatest_part_its_strength_and_the_further_types_that_are_felt()
    {
        // Recorded: 0x083b, lightning at full strength with a layer of fire.
        Assert.Equal(0x083b, HitPicturePoe2.Picture(new(0, 20, 0, 100, 0), 144, 5000));
        Assert.Equal(0x043b, HitPicturePoe2.Picture(new(0, 0, 20, 100, 0), 144, 5000));
        Assert.Equal(3 | 7 << 3, HitPicturePoe2.Picture(new(0, 0, 5, 100, 0), 144, 5000));     // too little cold to be felt
        Assert.Equal(7 << 3 | 7 << 6, HitPicturePoe2.Picture(new(100, 0, 0, 0, 0), 144, 150));  // physical, of the maximum life too
        Assert.Equal(0, HitPicturePoe2.Picture(new(0, 0, 0, 0, 0), 144, 150));
        Assert.Equal(0x0f, HitPicturePoe2.TypeBits(new(1, 1, 1, 1, 0)));
    }

    // Recorded: a hit of cold alone has the bit 0x02 and names type 1 (57 of 57), one of fire alone 0x04 and type 2 (221 of 222).
    [Fact]
    public void Cold_is_told_as_the_first_element_and_fire_as_the_second()
    {
        DamagePoe2 cold = new(0, 0, 100, 0, 0), fire = new(0, 100, 0, 0, 0);
        HitPicturePoe2.ColdBeforeFire = true;
        Assert.Equal((0x02, 1), (HitPicturePoe2.TypeBits(cold), HitPicturePoe2.Picture(cold, 144, 5000) & 7));
        Assert.Equal((0x04, 2), (HitPicturePoe2.TypeBits(fire), HitPicturePoe2.Picture(fire, 144, 5000) & 7));
        Assert.Equal((0x4082, 0x4084), (InstanceSessionPoe2.SpellHitFlags([Poe2DamageType.Cold]), InstanceSessionPoe2.SpellHitFlags([Poe2DamageType.Fire])));
        HitPicturePoe2.ColdBeforeFire = false;
        Assert.Equal((0x04, 0x02), (HitPicturePoe2.TypeBits(cold), HitPicturePoe2.TypeBits(fire)));
    }

    sealed class Always(double roll) : Random(1)
    {
        public override double NextDouble() => roll;
    }

    // The flag 0x20 stands on the player's hits exactly when the server rolled a critical one.
    [Theory]
    [InlineData("MeleeBowPlayer", 0.0, true, true)]
    [InlineData("MeleeBowPlayer", 0.9999, true, false)]
    [InlineData("MeleeBowPlayer", 0.0, false, false)]
    [InlineData("FireballPlayer", 0.0, true, true)]
    [InlineData("FireballPlayer", 0.9999, true, false)]
    public void A_critical_hit_of_the_player_is_told(string skill, double roll, bool told, bool flag)
    {
        if (!PresetWorldPoe2.Ready || PresetWorldPoe2.Gems.Gems.FirstOrDefault(g => g.Kind == Poe2Gems.SkillKind && g.Effect.Id == skill) is not { } gem) return;
        (HitPicturePoe2.Enabled, HitPicturePoe2.CriticalsTold) = (true, told);
        Assert.Equal(flag, (U16(FirstHit(gem, new Always(roll)), StunPoe2.ActionHitFlagsAt) & HitPicturePoe2.CriticalFlag) != 0);
    }

    // The order the client reads (1.0.1: 0x141c4b0f0): kind, sequence, clone, part, skill, target, picture, angle, four build-ups, knockback.
    [Fact]
    public void The_skill_stands_before_the_target_and_the_rest_stays()
    {
        HitPicturePoe2.Enabled = true;
        byte[] hit = InstanceSkillsPoe2.ProjectileHit(1, 300, InstanceSkillsPoe2.MeleeHitFlags, 7, knockback: 50, sequence: 0x8123, clone: 3), told = HitPicturePoe2.WithSkill(hit, 0x86010040);
        HitPicturePoe2.Stamp(told, new(0, 1, 1, 100, 0), 144, 5000);
        Assert.Equal("01CD" + "00000001" + "00000000" + "00" + "0000" + "4A0E" + "B9" + "8123" + "03" + "86010040" + "812C" + "003B" + "07" + "00000000" + "0032", Convert.ToHexString(told));
        Assert.Equal((300u, (byte?)7, true), (InstanceSkillsPoe2.PlayedNowOn(told), InstanceSkillsPoe2.AngleOf(told), InstanceSkillsPoe2.OfDetachedClone(told)));
        Assert.Same(told, HitPicturePoe2.WithSkill(told, 5));
        // The part between the clone and the skill, whichever is told first: the set in the upper three bits, the strikes before in the others.
        byte[] beam = HitPicturePoe2.WithSkill(HitPicturePoe2.WithPart(hit, 1, 1), 0x86000040);
        Assert.Equal("F9" + "8123" + "03" + "21" + "86000040" + "812C", Convert.ToHexString(beam, 15, 11));
        Assert.Equal(300u, InstanceSkillsPoe2.PlayedNowOn(beam));
        Assert.Equal(beam, HitPicturePoe2.WithPart(HitPicturePoe2.WithSkill(hit, 0x86000040), 1, 1));
        Assert.Same(hit, HitPicturePoe2.WithPart(hit, 0, 0));
        HitPicturePoe2.Enabled = false;
        Assert.Same(hit, HitPicturePoe2.WithSkill(hit, 0x86010040));
    }

    [Theory]
    [InlineData("LightningArrowPlayer", true)]
    [InlineData("MeleeBowPlayer", false)]
    [InlineData("FireballPlayer", false)]
    public void A_projectile_s_hit_names_its_clone_and_its_skill_and_is_felt(string skill, bool lightning)
    {
        if (!PresetWorldPoe2.Ready || PresetWorldPoe2.Gems.Gems.FirstOrDefault(g => g.Kind == Poe2Gems.SkillKind && g.Effect.Id == skill) is not { } gem) return;
        HitPicturePoe2.Enabled = true;
        var hit = FirstHit(gem);
        int flags = U16(hit, StunPoe2.ActionHitFlagsAt), kind = hit[HitBuildupPoe2.KindAt], picture = U16(hit, InstanceSkillsPoe2.PictureAt(hit));
        Assert.Equal(0xb1, kind & 0xf7);
        Assert.Equal(InstanceGemsPoe2.GemSkillId(0), BinaryPrimitives.ReadUInt32BigEndian(hit.AsSpan(HitBuildupPoe2.KindAt + 4)));
        Assert.True((picture >> 3 & 7) > 0, Convert.ToHexString(hit));
        Assert.NotEqual(0, flags & 1 << (picture & 7));       // the main type is one of those that did damage
        if (lightning) Assert.NotEqual(0, flags & 8);

        HitPicturePoe2.Enabled = false;
        hit = FirstHit(gem);
        Assert.Equal(0, U16(hit, InstanceSkillsPoe2.PictureAt(hit)));
        Assert.Equal(0, hit[HitBuildupPoe2.KindAt] & 0x80);
    }

    private static byte[] FirstHit(Poe2Gems.Gem gem, Random? rolls = null)
    {
        Poe2Monster[] monsters = [new("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", 1736, 1,
            new MonsterObjectPoe2(230, 200, 1, MonsterObjectPoe2.BaseComponents) { Rarity = MonsterRarity.Normal })];
        var s = PresetWorldPoe2.WithTree(CharacterClass.Ranger, [], 90, [new SavedGem(gem.Hash, 1, 0)], monsters);
        s.PlayerClips = PresetWorldPoe2.Clips;
        s.CombatRandom = rolls ?? new Random(1);
        if (rolls is not null) s.CombatRules = true;      // else no hit rolls whether it is critical
        s.Arrange("wear", 0.01, "Metadata/Items/Weapons/TwoHandWeapons/Bows/FourBow1");
        s.Arrange("mana", 0.01, "on");
        s.Tick(0.999);
        List<byte[]> sent = [.. s.Handle(PresetWorldPoe2.UseOn(InstanceGemsPoe2.GemSkillId(0), s.MonsterId(0), 230, 200), 1), .. s.Handle(Convert.FromHexString("01AC00"), 1.0001)];
        for (double t = 1.005; t < 4; t += 0.005) sent.AddRange(s.Tick(t));
        return sent.First(m => InstanceSkillsPoe2.PlayedNowOn(m) == s.MonsterId(0));
    }
}

/// <summary>The part of its skill that a hit tells (HitPicturePoe2.WithPart), as recorded on the official server for Lightning Arrow, 29 Dec, 1.0.1.</summary>
public class HitPartsPoe2Tests
{
    [Fact]
    public void The_beams_of_an_arrow_are_of_the_second_set_and_of_the_next_clones_and_its_own_hit_tells_no_part()
    {
        if (!PresetWorldPoe2.Ready || PresetWorldPoe2.Gems.Gems.FirstOrDefault(g => g.Kind == Poe2Gems.SkillKind && g.Effect.Id == "LightningArrowPlayer") is not { } gem) return;
        Poe2Monster At(int x, int y) => new("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", 1736, 1,
            new MonsterObjectPoe2(x, y, 1_000_000, MonsterObjectPoe2.BaseComponents) { Rarity = MonsterRarity.Normal });
        var s = PresetWorldPoe2.WithTree(CharacterClass.Ranger, [], 90, [new SavedGem(gem.Hash, 1, 0)], [At(230, 200), At(236, 206), At(236, 194)]);
        s.PlayerClips = PresetWorldPoe2.Clips;
        s.CombatRandom = new Random(1);
        s.Arrange("wear", 0.01, "Metadata/Items/Weapons/TwoHandWeapons/Bows/FourBow1");
        s.Arrange("mana", 0.01, "on");
        s.Tick(0.999);
        List<byte[]> sent = [.. s.Handle(PresetWorldPoe2.UseOn(InstanceGemsPoe2.GemSkillId(0), s.MonsterId(0), 230, 200), 1), .. s.Handle(Convert.FromHexString("01AC00"), 1.0001)];
        for (double t = 1.005; t < 3; t += 0.005) sent.AddRange(s.Tick(t));
        // Kind, clone, part.
        var hits = sent.Where(m => InstanceSkillsPoe2.TargetOf(m) is not null).Select(m => (Kind: (int)m[15], Clone: (int)m[18], Part: (m[15] & 0x40) != 0 ? (int)m[19] : -1,
            Placed: System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(6)), Phase: (int)m[10])).ToList();
        Assert.Equal((0xb1, 2, -1, 0), (hits[0].Kind, hits[0].Clone, hits[0].Part, hits[0].Phase));
        Assert.True(hits[0].Placed >> 31 == 1);
        Assert.True(hits.Count > 1, "no beam");
        Assert.All(hits.Skip(1), h => Assert.Equal((0xf1, 0x20, s.PlayerId, 9), (h.Kind, h.Part, h.Placed, h.Phase)));
        Assert.Equal(Enumerable.Range(3, hits.Count - 1), hits.Skip(1).Select(h => h.Clone));
    }
}

/// <summary>For the tests that look at a hit's other fields.</summary>
static class HitBytes
{
    /// <summary>The message with its place in the client's frame: the object, its component and the step.</summary>
    public static byte[] At(byte[] message, uint updating, byte component, ushort step) => InstanceSessionPoe2.InFrame(message, updating, component, step);

    /// <summary>What a hit brings its target: the hit's object and component, 4 steps on, behind one that waits for its contact 5 (official server, 28 and
    /// 29 Dec, 1.0.1).</summary>
    public static byte[] Behind(byte[] hit, byte[] message)
    {
        uint place = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hit.AsSpan(6));
        Assert.NotEqual(0u, place);
        return At(message, place, hit[10], (ushort)((hit[11] << 8 | hit[12]) + ((hit[HitBuildupPoe2.KindAt] & 1) != 0 ? 4 : 5)));
    }

    /// <summary>The hit without its skill and its picture, with the types a plain swing or spell of the server names.</summary>
    public static byte[] Plain(byte[] hit, ushort? flags = null)
    {
        byte[] plain = [.. hit];
        if ((plain[HitBuildupPoe2.KindAt] & 0x80) != 0)
        {
            byte kind = plain[HitBuildupPoe2.KindAt];
            int at = HitBuildupPoe2.KindAt + 1 + ((kind & 0x10) != 0 ? 2 : 0) + ((kind & 0x20) != 0 ? 1 : 0) + ((kind & 0x40) != 0 ? 1 : 0);
            plain = [.. plain[..at], .. plain[(at + 4)..]];
            plain[HitBuildupPoe2.KindAt] &= 0x7f;
        }
        int picture = InstanceSkillsPoe2.PictureAt(plain);
        plain[picture] = plain[picture + 1] = 0;
        if (flags is { } told) (plain[StunPoe2.ActionHitFlagsAt], plain[StunPoe2.ActionHitFlagsAt + 1]) = ((byte)(told >> 8), (byte)told);
        return plain;
    }

    /// <summary>What lets a waiting hit go in its own frame: 0x1ce, one step on (official server, 28 and 29 Dec, 1.0.1; HitPlacesPoe2.Releases).</summary>
    public static byte[] Released(byte[] hit) => At(InstanceSkillsPoe2.HitReleased(hit), System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hit.AsSpan(6)),
        hit[10], (ushort)((hit[11] << 8 | hit[12]) + 1));
}
