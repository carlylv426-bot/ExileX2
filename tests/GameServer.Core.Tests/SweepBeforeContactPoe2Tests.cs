using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>A melee swing whose clip has a "contact" event and a damage pattern lands by the pattern (<see cref="Poe2AnimationClips.SweepBeforeContact"/>).</summary>
[Collection(SharedState.Name)]
public class SweepBeforeContactPoe2Tests : SharedState
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    const string Cretin = "Metadata/Monsters/BloodMonsters/BloodCretin1";

    // Excerpt of data/poe2/animation-clips.json (1.0.1): the Blood Cretin's two swings.
    static Poe2AnimationClips Clips(string shape = "Circle") => Poe2AnimationClips.Parse("""
    {"build":"1.0.1","animations":{"Melee":[1,false]},
     "rigs":{"c.ao":{"amd":"x","clips":{
      "attack_01":{"length":1200,"events":{"contact":[340]},"patterns":[{"shape":"Rectangle","direction":"Forward","rotation":0.7853981852531433,"angle":1.8849601745605469,"length":87.66600036621094,
        "width":33.05799865722656,"xScale":0.35199999809265137,"offset":[6.0,-41.0],"localOffset":[-47.0,-17.0],"keys":[[0.40112999081611633,0.0],[0.5038759708404541,1.0]]}]},
      "attack_02":{"length":1200,"events":{"contact":[364]},"patterns":[{"shape":"SHAPE","direction":"Right","rotation":0.0,"angle":1.8151400089263916,"length":88.6500015258789,
        "width":0.0,"xScale":0.5239999890327454,"offset":[0.0,0.0],"localOffset":[-4.0,0.0],"keys":[[0.451977014541626,0.0],[0.5348837375640869,1.0]]}]}}}},
     "varieties":{"Metadata/Monsters/BloodMonsters/BloodCretin1":{"aos":["c.ao"],"skills":{},"slowToIdle":false,"usesAnimationLength":true,
        "acts":{"Melee":{"pool":[{"clip":"attack_01"}]},"OffMelee":{"pool":[{"clip":"attack_02"}]}}}}}
    """.Replace("SHAPE", shape));

    static Poe2AnimationClips.SwingTiming TimingOf(string key, bool sweeps, string shape = "Circle") =>
        Clips(shape).Swing(Cretin, key, 0x8001, null, (-6, 0), (-6, 0), 1.2, melee: true, near: true, sweeps: sweeps).Timing!;

    [Theory]
    [InlineData("Melee", 0.481, 0.605, 0.340)]
    [InlineData("OffMelee", 0.542, 0.642, 0.364)]        // recorded: 591 ms from the begin to the hit, the median of 31
    public void The_pattern_times_the_hit_not_the_contact_event(string key, double from, double to, double contact)
    {
        var swept = TimingOf(key, sweeps: true);
        Assert.Contains(swept.Source, new[] { "sweep", "near" });
        Assert.InRange(swept.ContactSeconds, from - 0.001, to + 0.001);
        // Another action's pattern is not swept: its hit is the clip's event.
        var other = TimingOf(key, sweeps: false);
        Assert.Equal(("contact", contact), (other.Source, other.ContactSeconds));
    }

    [Fact]
    public void The_contact_event_stays_for_a_pattern_that_cannot_be_timed_and_with_the_switch_off()
    {
        Assert.Equal("contact", TimingOf("OffMelee", sweeps: true, shape: "Crescent").Source);
        bool on = Poe2AnimationClips.SweepBeforeContact;
        Poe2AnimationClips.SweepBeforeContact = false;
        try { Assert.Equal("contact", TimingOf("OffMelee", sweeps: true).Source); }
        finally { Poe2AnimationClips.SweepBeforeContact = on; }
    }

    [Fact]
    public void A_monster_told_to_swing_strikes_her_as_its_pattern_reaches_her()
    {
        if (!Poe2AnimationClips.Enabled || !InstanceSessionPoe2.ActionSequences || !InstanceSessionPoe2.MonsterHitSync) return;
        var variety = new Poe2Monsters.Variety(Cretin, 600, [.. MonsterObjectPoe2.BaseComponents], AttackSpeed: 1200, MaximumAttackDistance: 9,
            MovementSpeed: 7, MaxAgroRange: 40, AttackEffect: 1195, ContactMs: 340);
        var monster = new Poe2Monster(variety.Id, 600, 4, new MonsterObjectPoe2(206, 200, 20, MonsterObjectPoe2.BaseComponents), variety, null,
            new Poe2Monsters.Attack(10, 10, 1200, 9, 21391, 26777) with { ContactMs = 340 });
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58,
            Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))), monsters: [monster], random: new Random(1)) { AnimationClips = Clips() };
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        session.Tick(0);
        double? hit = null;
        for (int f = 1; hit is null && f < 36; f++) if (session.Tick(f / 30.0).Any(m => m[0] == 0x01 && m[1] == 0xcd)) hit = f / 30.0;
        Assert.NotNull(hit);
        // Told up to two frames before the pattern's own time; the contact event's would be told at 0.27 to 0.31.
        Assert.InRange(hit.Value, 0.481 - InstanceSessionPoe2.QueuedHitLeadSeconds, 0.605 + 1 / 30.0);
    }
}
