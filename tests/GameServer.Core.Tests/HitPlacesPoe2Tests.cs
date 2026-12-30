using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>A projectile's hit and what it brings are played while the client moves that projectile (HitPlacesPoe2).</summary>
[Collection(SharedState.Name)]
public sealed class HitPlacesPoe2Tests : IDisposable
{
    readonly bool _on = HitPlacesPoe2.Enabled, _all = HitPlacesPoe2.AllHits, _bySide = InstanceSessionPoe2.DeathsBySide;
    public void Dispose() => (HitPlacesPoe2.Enabled, HitPlacesPoe2.AllHits, InstanceSessionPoe2.DeathsBySide) = (_on, _all, _bySide);

    static uint Place(byte[] m) => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(6));
    static ushort Step(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(11));
    static ushort Id(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m);

    // Recorded on the official server, 28 Dec, 1.0.1: the numbers its hits named, of arrows that were in the client's memory.
    [Theory]
    [InlineData(32912, 91, 2, 0, 0xb3360320)]
    [InlineData(32916, 91, 2, 0, 0x9728ef9b)]
    [InlineData(32918, 91, 2, 0, 0xb5fc9e96)]
    [InlineData(33014, 91, 2, 0, 0xbcf847c3)]
    public void The_client_s_number_of_its_own_projectile_is_foretold(int sequence, uint caster, byte clone, uint before, uint number) =>
        Assert.Equal(number, HitPlacesPoe2.ProjectileId((ushort)sequence, caster, clone, before));

    [Fact]
    public void What_a_placed_hit_brings_goes_with_it_and_the_rest_comes_first()
    {
        HitPlacesPoe2.Enabled = true;
        byte[] hit = HitPlacesPoe2.Placed(InstanceSkillsPoe2.ProjectileHit(1, 77, 0x20, 7, sequence: 9), 9, 1, 2), life = InstanceCombatPoe2.LifeUpdate(77, 0),
            other = InstanceCombatPoe2.LifeUpdate(78, 5), before = InstanceCombatPoe2.LifeUpdate(77, 40);
        var sent = HitPlacesPoe2.WithTheirHits(InstanceSessionPoe2.BlowsAfterDeaths([before, hit, life, other]));
        Assert.Equal([0x1cf, 0x1cf, 0x1cd, 0x1cf], sent.Select(m => (int)Id(m)));
        uint number = HitPlacesPoe2.ProjectileId(9, 1, 2, 0);
        Assert.Equal([0u, 0u, number, number], sent.Select(Place));
        Assert.Equal((before, other, hit), (sent[0], sent[1], sent[2]));
        Assert.True(Step(sent[2]) < Step(sent[3]) && InstanceCombatPoe2.IsDeath(sent[3], out uint dead) && dead == 77);

        byte[][] plain = [InstanceSkillsPoe2.ActionHit(1, 77, 0x20, 7), life];
        Assert.Same(plain, HitPlacesPoe2.WithTheirHits(plain));
        HitPlacesPoe2.Enabled = false;
        Assert.Equal(0u, Place(HitPlacesPoe2.Placed(InstanceSkillsPoe2.ProjectileHit(1, 77, 0x20, 7), 9, 1, 2)));
    }

    // Recorded on the official server, 28 and 29 Dec, 1.0.1: 0x90 waits at the attacker's 7 (a player's 5), step 2; a clone's at its 9, step 3; one of no action at the
    // target's 7, step 7; what they bring 4 steps on, behind one that waited 5; the objects of a frame in rising order; each hit of an action with its skill.
    [Fact]
    public void Every_hit_has_its_place_and_its_skill_and_the_objects_of_a_frame_rise()
    {
        (HitPlacesPoe2.Enabled, HitPlacesPoe2.AllHits) = (true, true);
        const uint player = 91;
        var skills = new HitPlacesPoe2.ActionSkills();
        IReadOnlyList<byte[]> Sent(params byte[][] batch) => HitPlacesPoe2.WithTheirHits(HitPlacesPoe2.PlaceAll(batch, player, skills), player);
        static (uint, int, int) At(byte[] m) => (Place(m), m[10], Step(m));

        Sent(InstanceSkillsPoe2.ActionStarted(50, 1, 1, 2, 2, 0x40000007, 0x80, player, 33000), InstanceSkillsPoe2.ActionStarted(player, 1, 1, 2, 2, 0x40000101, 0, null, 33001));
        byte[] swing = InstanceSkillsPoe2.ActionHit(50, player, 0x4201, 7, 33000, applyNow: false), life = InstanceCombatPoe2.LifeUpdate(player, 40),
            hers = InstanceSkillsPoe2.ActionHit(player, 40, 0x4201, 7, 33001, applyNow: false), its = InstanceCombatPoe2.LifeUpdate(40, 9),
            bare = InstanceSkillsPoe2.ActionHit(player, 60, 0x4090, 7, null), alone = InstanceCombatPoe2.LifeUpdate(61, 3),
            clone = InstanceSkillsPoe2.ActionHit(player, 45, 0x4088, 7, 33001, 9), burnt = InstanceCombatPoe2.LifeUpdate(45, 8);
        var sent = Sent(hers, its, bare, clone, burnt, swing, life, alone);
        Assert.Equal([(0u, 0, 0), (50u, 7, 2), (50u, 7, 7), (60u, 7, 7), (player, 5, 2), (player, 5, 3), (player, 5, 7), (player, 9, 3), (player, 9, 7)], sent.Select(At));
        static uint Skill(byte[] hit) => BinaryPrimitives.ReadUInt32BigEndian(hit.AsSpan(18 + ((hit[15] & 0x20) != 0 ? 1 : 0)));
        Assert.Equal((0x90, 0x40000007u, 0x90, 0x40000101u), (sent[1][15], Skill(sent[1]), sent[4][15], Skill(sent[4])));
        Assert.Equal((0x01, 0xb1, 0x40000101u), (sent[3][15], sent[7][15], Skill(sent[7])));
        // Her strike waits for her client's own and is let go one step on: 0x1ce with the sequence, part, clone, target and 1, as recorded (0x1e1 on the wire).
        Assert.Equal("01CE" + "0000005B" + "0000005B" + "05" + "0003" + "80E9" + "00" + "00" + "28" + "01", Convert.ToHexString(sent[5]));

        // One said to be played on arrival waits too when it is of an action and of no clone, whoever strikes; a projectile's and one of no action do not.
        byte[] now = InstanceSkillsPoe2.ActionHit(50, player, 0x4201, 7, 33000), wave = InstanceSkillsPoe2.ActionHit(player, 40, 0x4201, 7, 33001, 2, applyNow: false);
        sent = Sent(now, life, HitPicturePoe2.WithPart(wave, 1, 0), its);
        Assert.Equal([(50u, 7, 2), (50u, 7, 3), (50u, 7, 7), (player, 9, 3), (player, 9, 4), (player, 9, 8)], sent.Select(At));
        Assert.Equal((0x90, 0xf0), ((int)sent[0][15], (int)sent[3][15]));
        Assert.Equal("80E9" + "20" + "02" + "28" + "01", Convert.ToHexString(sent[4], 13, 6));
        HitPlacesPoe2.Releases = false;
        try { Assert.Equal([0x91], Sent((byte[])now.Clone()).Select(m => (int)m[15])); }
        finally { HitPlacesPoe2.Releases = true; }

        // A triggered action (0x1f9) tells its skill as well.
        Sent(InstanceSkillsPoe2.TriggeredAction(50, 0x40000009, 33002, 1, 1));
        byte[] shard = Sent(InstanceSkillsPoe2.ActionHit(50, player, 0x4088, 7, 33002, 2))[0];
        Assert.Equal((0xb1, 0x40000009u), (shard[15], Skill(shard)));

        // Two attackers on one target: its life goes down in the order it was hit, whatever the numbers.
        var both = Sent(InstanceSkillsPoe2.ActionHit(80, player, 0x4201, 7, 1, applyNow: false), InstanceCombatPoe2.LifeUpdate(player, 30),
            InstanceSkillsPoe2.ActionHit(50, player, 0x4201, 7, 2, applyNow: false), InstanceCombatPoe2.LifeUpdate(player, 20));
        Assert.Equal([80u, 80, 50, 50], both.Select(Place));

        HitPlacesPoe2.AllHits = false;
        byte[][] plain = [swing, life];
        Assert.Same(plain, Sent(plain));
    }

    // An object made in the frame of a hit: what is about it must not come before its creation, whatever the hits' objects are.
    [Fact]
    public void What_is_about_an_object_made_behind_a_hit_stays_behind_its_creation()
    {
        (HitPlacesPoe2.Enabled, HitPlacesPoe2.AllHits) = (true, true);
        var skills = new HitPlacesPoe2.ActionSkills();
        byte[] create = [0x02, 0xf7, 0, 0, 0, 120, 0xff, 0xff, 0xff, 0xff, 0, 0, 0, 1, 2, 3, 4], its = InstanceCombatPoe2.StatsUpdate(120, [(1u, 1)]),
            starts = InstanceSkillsPoe2.ActionStarted(120, 1, 1, 2, 2, 0x40000007, 0, null, 33000);
        var sent = HitPlacesPoe2.WithTheirHits(HitPlacesPoe2.PlaceAll([InstanceSkillsPoe2.ActionHit(80, 60, 0x4201, 7, 1), InstanceCombatPoe2.LifeUpdate(60, 9), create, its,
            InstanceSkillsPoe2.ActionHit(50, 61, 0x4201, 7, 2), InstanceCombatPoe2.LifeUpdate(61, 9), starts], 91, skills), 91);
        Assert.Equal([50u, 50, 50, 80, 80, 80, uint.MaxValue, 0, 0], sent.Select(Place));
        Assert.Equal((create, its, starts), (sent[6], sent[7], sent[8]));
    }

    // Actions that begin in the frame of a hit come before the hits, in their own order; a hit of such an action needs it.
    [Fact]
    public void An_action_begun_between_two_hits_comes_before_both_and_the_rest_behind()
    {
        (HitPlacesPoe2.Enabled, HitPlacesPoe2.AllHits) = (true, true);
        byte[] one = InstanceSkillsPoe2.TriggeredAction(50, 0x40000009, 33002, 1, 1), two = InstanceSkillsPoe2.TriggeredAction(50, 0x40000009, 33003, 1, 1), icon = InstanceTasksPoe2.AddRequirementIcon(60);
        var sent = HitPlacesPoe2.WithTheirHits(HitPlacesPoe2.PlaceAll([InstanceSkillsPoe2.ActionHit(80, 60, 0x4201, 7, 1), one, icon,
            InstanceSkillsPoe2.ActionHit(50, 61, 0x4088, 7, 33002, 2), two], 91, new()), 91);
        Assert.Equal([0u, 0, 50, 80, 80, 0], sent.Select(Place));
        Assert.Equal((one, two, icon), (sent[0], sent[1], sent[5]));
    }

    // The client counts a step at each of its sync points and plays what waits for that step at once, also inside a hit that has not written its angle yet.
    [Fact]
    public void A_monster_s_death_waits_until_the_hit_is_played_whole()
    {
        (HitPlacesPoe2.Enabled, InstanceSessionPoe2.DeathsBySide) = (true, true);
        byte[] hit = HitPlacesPoe2.Placed(InstanceSkillsPoe2.ProjectileHit(1, 77, 0x20, 7, sequence: 9), 9, 1, 2), dies = InstanceCombatPoe2.LifeUpdate(77, 0);
        Assert.Equal([3, 0xffff], HitPlacesPoe2.WithTheirHits([hit, dies]).Select(m => (int)Step(m)));
        Assert.Equal(7, Step(HitPlacesPoe2.WithTheirHits([hit, InstanceCombatPoe2.LifeUpdate(77, 5)])[1]));      // it lives: as recorded
        Assert.Equal(7, Step(HitPlacesPoe2.WithTheirHits([hit, dies], player: 77)[1]));       // the player's own death was not watched
        InstanceSessionPoe2.DeathsBySide = false;
        Assert.Equal(7, Step(HitPlacesPoe2.WithTheirHits([hit, dies])[1]));
    }

    [Theory]
    [InlineData("LightningArrowPlayer")]
    [InlineData("MeleeBowPlayer")]
    [InlineData("FireballPlayer")]
    public void A_projectile_s_killing_hit_comes_before_the_death_and_with_its_projectile(string skill)
    {
        if (!PresetWorldPoe2.Ready || PresetWorldPoe2.Gems.Gems.FirstOrDefault(g => g.Kind == Poe2Gems.SkillKind && g.Effect.Id == skill) is not { } gem) return;
        HitPlacesPoe2.Enabled = true;
        Poe2Monster[] monsters = [new("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", 1736, 1,
            new MonsterObjectPoe2(230, 200, 1, MonsterObjectPoe2.BaseComponents) { Rarity = MonsterRarity.Normal })];
        var s = PresetWorldPoe2.WithTree(CharacterClass.Ranger, [], 90, [new SavedGem(gem.Hash, 1, 0)], monsters);
        s.PlayerClips = PresetWorldPoe2.Clips;
        s.CombatRandom = new Random(1);
        s.Arrange("wear", 0.01, "Metadata/Items/Weapons/TwoHandWeapons/Bows/FourBow1");
        s.Arrange("mana", 0.01, "on");
        s.Tick(0.999);
        List<IReadOnlyList<byte[]>> batches = [s.Handle(PresetWorldPoe2.UseOn(InstanceGemsPoe2.GemSkillId(0), s.MonsterId(0), 230, 200), 1), s.Handle(Convert.FromHexString("01AC00"), 1.0001)];
        for (double t = 1.005; t < 4; t += 0.005) batches.Add(s.Tick(t));
        var start = batches.SelectMany(b => b).First(m => Id(m) == InstanceSkillsPoe2.ActionStartedId && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == s.PlayerId);
        ushort sequence = BinaryPrimitives.ReadUInt16BigEndian(start.AsSpan(start.Length - 3));
        var killing = Assert.Single(batches, b => b.Any(m => InstanceCombatPoe2.IsDeath(m, out uint dead) && dead == s.MonsterId(0))).ToList();
        int hit = killing.FindIndex(m => InstanceSkillsPoe2.PlayedNowOn(m) == s.MonsterId(0)), death = killing.FindIndex(m => InstanceCombatPoe2.IsDeath(m, out _));
        Assert.InRange(hit, 0, death - 1);
        uint number = HitPlacesPoe2.ProjectileId(sequence, s.PlayerId, 2, 0);
        Assert.Equal((number, number), (Place(killing[hit]), Place(killing[death])));
        Assert.Equal(0xffff, Step(killing[death]));
        Assert.DoesNotContain(killing.Skip(hit), m => Id(m) is 0x1c8 or 0x1cd or 0x1cf or 0x1d3 or 0x1eb && Place(m) == 0);
    }
}
