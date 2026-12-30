using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Core.Accounts;

namespace GameServer.Core.Tests;

/// <summary>After a change of stance a monster's clips, their lengths and their events are those its ACT has for that stance
/// (Poe2AnimationClips.InStance, InstanceSessionPoe2.Stances.cs). Recorded 2026-12-27 (our client): the Crowbell with his bell
/// played bell_combo_01 for 4 s, the server reckoned with the 2.5 s of attack_combo_01.</summary>
[Collection(SharedState.Name)]
public class StanceClipsPoe2Tests
{
    const string Boss = "Metadata/Monsters/Test/Ringer";

    static Poe2AnimationClips Clips(string acts = ""","stanceActs":{"stance1":{"Idle":null},"stance3":{"Melee":{"pool":[{"clip":"bell"}]},"Slam":{"pool":[{"clip":"smash"}]},"Taunt":null,"ChangeToStance1":{"pool":[{"clip":"away"}]}}}""") =>
        Poe2AnimationClips.Parse("""
        {"animations":{"Melee":[1,false]},"fallbacks":{},"gaps":[],"rigs":{"b.ao":{"amd":"b.amd","clips":{
          "swing":{"length":1000,"events":{"contact":[400]}},"wave":{"length":700},"rest":{"length":500},"rise":{"length":3000},
          "bell":{"length":4000,"events":{"contact":[1800]}},
          "smash":{"length":4000,"events":{"geotrigger":[900,1500]},"at":{"geotrigger":[[0,-255.5],null]}},"away":{"length":1200}}}},
         "varieties":{"
        """.TrimEnd() + Boss + """
        ":{"aos":["b.ao"],"skills":{},"stance":"stance2","slowToIdle":false,"usesAnimationLength":true,"acts":{"Melee":{"pool":[{"clip":"swing"}]},
          "Taunt":{"pool":[{"clip":"wave"}]},"Idle":{"pool":[{"clip":"rest"}]},"ChangeToStance1":{"pool":[{"clip":"rise"}]}}
        """.TrimEnd() + acts + "}}}");

    [Fact]
    public void A_stance_plays_its_own_clips_and_the_others_as_before()
    {
        var clips = Clips();
        string bell = clips.InStance(Boss, "stance3");
        Assert.Equal((1000, 4000), (clips.KeyLengthMs(Boss, "Melee"), clips.KeyLengthMs(bell, "Melee")));
        Assert.Equal([1800], clips.KeyEventMs(bell, "Melee", "contact")!);
        Assert.Equal(1.8, clips.Swing(bell, "Melee", 0, null, (0, 1), (0, 5), 1, melee: true).Timing!.ContactSeconds, 3);
        Assert.Equal(["smash"], clips.ClipNames(bell, "Slam"));          // one it adds
        Assert.Null(clips.KeyLengthMs(bell, "Taunt"));                   // one it has not
        Assert.Equal(500, clips.KeyLengthMs(bell, "Idle"));              // one it shares
        Assert.Null(clips.KeyLengthMs(clips.InStance(Boss, "stance1"), "Idle"));
        Assert.Equal([new StrikePlace(0, -255.5f), null], clips.KeyEventPlaces(bell, "Slam", "geotrigger")!);
        Assert.Equal((Boss, bell), (Poe2AnimationClips.WithoutStance(bell), clips.InStance(Boss.ToLowerInvariant(), "stance3").Replace(Boss.ToLowerInvariant(), Boss)));
    }

    [Theory]
    [InlineData(null)]          // none yet
    [InlineData("stance2")]     // the one it is created in
    [InlineData("stance7")]     // one that plays nothing otherwise
    public void Without_another_stance_it_is_the_variety_itself(string? stance) => Assert.Equal(Boss, Clips().InStance(Boss, stance));

    [Fact]
    public void A_file_from_before_the_stances_is_read_as_before() => Assert.Equal((Boss, 1000), (Clips("").InStance(Boss, "stance3"), Clips("").KeyLengthMs(Clips("").InStance(Boss, "stance3"), "Melee")));

    static InstanceSessionPoe2 Session()
    {
        var v = new Poe2Monsters.Variety(Boss, 1, MonsterObjectPoe2.BaseComponents);
        return new(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 1000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: [new Poe2Monster(Boss, 1, 5, new MonsterObjectPoe2(215, 200, 1000, v.Components), v)]) { AnimationClips = Clips() };
    }

    [Fact]
    public void A_monster_s_times_follow_its_changes()
    {
        var s = Session();
        int? Length(string key) => s.AnimationClips.KeyLengthMs(s.Stanced(0, key), key);
        Assert.Equal((null, 1000, 3000), (s.StanceOf(0), Length("Melee"), Length("ChangeToStance1")));
        s.NoteStance(0, "ChangeToStance1");
        Assert.Equal(3000, Length("ChangeToStance1"));       // the clip of the change that runs is of the stance it leaves
        s.NoteStance(0, "change_to_stance3");
        s.NoteStance(0, "melee");                            // no change
        Assert.Equal(("stance3", 4000, 1200), (s.StanceOf(0), Length("Melee"), Length("ChangeToStance1")));
        s.NoteStance(0, "ChangeToStance1Immediate");
        Assert.Equal((1000, 1200), (Length("Melee"), Length("ChangeToStance1")));
    }

    [Fact]
    public void Switched_off_the_times_stay_those_of_the_creation()
    {
        bool before = InstanceSessionPoe2.StanceClips;
        try
        {
            InstanceSessionPoe2.StanceClips = false;
            var s = Session();
            s.NoteStance(0, "ChangeToStance3");
            Assert.Equal(Boss, s.Stanced(0, "Melee"));
        }
        finally { InstanceSessionPoe2.StanceClips = before; }
    }

    [Fact]
    public void The_Crowbell_with_his_bell_plays_the_bell_s_clips()
    {
        if (!File.Exists(PresetWorldPoe2.Table("animation-clips.json"))) return;
        const string crow = "Metadata/Monsters/CrowBell/CrowBellBoss_";
        var clips = Poe2AnimationClips.Load(PresetWorldPoe2.Table("animation-clips.json"));
        if (clips.VarietyOf(crow)?.StanceActs is null) return;       // an older file
        string bell = clips.InStance(crow, "stance3");
        Assert.Equal((2500, 4000), (clips.KeyLengthMs(crow, "Flurry"), clips.KeyLengthMs(bell, "Flurry")));
        Assert.Equal([1804], clips.KeyEventMs(bell, "Flurry", "geotrigger")!);
        Assert.Equal([827], clips.KeyEventMs(bell, "OffMelee", "contact")!);
        Assert.Equal([900], clips.KeyEventMs(bell, "GroundSlam", "geotrigger")!);
        Assert.InRange(Assert.Single(clips.KeyEventPlaces(bell, "GroundSlam", "geotrigger")!)!.Value.Y, -256, -255);
    }

    /// <summary>A monster created in a stance whose own number is not told is sent with no weapon state (-1). With 0 and no number the client drops every attack it is told, without a word
    /// (seen in the 1.0.1 client, 2026-12-28).</summary>
    [Fact]
    public void A_creation_stance_comes_with_no_weapon_state()
    {
        var plain = new MonsterObjectPoe2(200, 200, 33, MonsterObjectPoe2.BaseComponents);
        byte[] without = plain.Blob(), with = (plain with { Stance = 2 }).Blob();
        int flags = Enumerable.Range(0, without.Length).First(k => with[k] != without[k]);
        // The flags' bit 4; 13 bytes on, the stance, -1 and the state's two timers. Nothing else differs.
        Assert.Equal((0, 4), (without[flags], with[flags]));
        Assert.Equal(new byte[] { 2, 0xff, 0, 0, 0, 0, 0, 0, 0, 0 }, with[(flags + 14)..(flags + 24)]);
        Assert.Equal(without[(flags + 1)..], with[(flags + 1)..(flags + 14)].Concat(with[(flags + 24)..]).ToArray());
    }

    /// <summary>With STANCE_AT_REST it is sent as the official server does (29 Dec 2026, 1.0.1, a Fungal Zombie: 0c 00 00, its number, seven zeros, 02 00, two timers):
    /// the weapon at rest and its own number behind the flags. Without a stance, or without its number, nothing changes.</summary>
    [Fact]
    public void At_rest_a_creation_stance_comes_with_the_monster_s_own_number()
    {
        bool before = MonsterObjectPoe2.StanceAtRest;
        try
        {
            var plain = new MonsterObjectPoe2(200, 200, 33, MonsterObjectPoe2.BaseComponents) { OwnId = 0x1116 };
            var stands = plain with { Stance = 2 };
            MonsterObjectPoe2.StanceAtRest = false;
            byte[] old = stands.Blob(), none = plain.Blob(), unnamed = (stands with { OwnId = null }).Blob();
            MonsterObjectPoe2.StanceAtRest = true;
            byte[] with = stands.Blob();
            Assert.Equal(old, unnamed);
            Assert.Equal(none, plain.Blob());
            Assert.Equal(unnamed, (stands with { OwnId = null }).Blob());
            int flags = Enumerable.Range(0, none.Length).First(k => with[k] != none[k]);
            Assert.Equal(new byte[] { 4, 0, 0, 0x16, 0x11, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, with[flags..(flags + 24)]);
            Assert.Equal(old[(flags + 24)..], with[(flags + 24)..]);
        }
        finally { MonsterObjectPoe2.StanceAtRest = before; }
    }

    /// <summary>And a session's monsters tell theirs, and still attack: the bytes change what the client is told, not what the monster does.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Fungal_Zombie_in_its_stance_is_created_so_and_attacks(bool rests)
    {
        if (!File.Exists(PresetWorldPoe2.Table("animation-clips.json"))) return;
        const string Zombie = "Metadata/Monsters/FungusZombie/FungusZombieMedium";
        bool before = MonsterObjectPoe2.StanceAtRest;
        try
        {
            MonsterObjectPoe2.StanceAtRest = rests;
            var levels = Enumerable.Range(1, 100).Select(l => new Poe2Monsters.LevelStats(l, 100 + l * 10, 1, 0, 0, 0, 0)).ToArray();
            var made = Poe2Monsters.InArea([new(Zombie, null, null, 206, 200, 0)], Poe2Monsters.Load(PresetWorldPoe2.Table("monster-varieties.json")), 10, levels, []).Single();
            var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 5_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
                monsters: [made with { Dormant = true, Emerge = null }], random: new Random(1)) { AnimationClips = Poe2AnimationClips.Load(PresetWorldPoe2.Table("animation-clips.json")) };
            s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds);
            var sent = s.WakeDormant(0, (206, 200), 1).ToList();
            byte[] create = sent.Single(m => m[0] == 0x02 && m[1] == 0xf7);
            byte[] id = [.. create[2..6].Reverse()];
            byte[] block = [4, 0, 0, .. rests ? id : new byte[4], .. new byte[7], 2, (byte)(rests ? 0 : 0xff), .. new byte[8]];
            Assert.True(create.AsSpan().IndexOf(block) >= 0, Convert.ToHexString(create));
            bool strikes = false;
            for (double t = 1.03; t < 8 && !strikes; t += 0.03) strikes = s.Tick(t).Any(m => m[0] == 0x01 && m[1] == 0xcd);
            Assert.True(strikes);
        }
        finally { MonsterObjectPoe2.StanceAtRest = before; }
    }
}
