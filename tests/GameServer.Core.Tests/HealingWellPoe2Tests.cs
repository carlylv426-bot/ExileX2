using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The healing well (PORTING-POE2.md, "The healing well"): a click walks up and uses it, which fills life,
/// mana and the flask bar's charges (ClientStrings 7528: "Wells are used to replenish your Life, Mana, and refill your
/// equipped Flasks").</summary>
public class HealingWellPoe2Tests
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static readonly IReadOnlyList<GrantedSkillPoe2> WarriorSkills = Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior));
    const uint Player = InstanceSessionPoe2.DefaultPlayerId;

    static readonly Poe2Items.ItemType LifeFlask = new(Poe2Items.LesserLifeFlask, 2623, "Lesser Life Flask", 2593649162, 1, 2, 1, 36521,
        ["Base", "Quality", "LocalStats", "Charges", "Mods", "Usable", "Flask"], Flask: new(1, 50, 0, 30, 60, 10));
    static readonly Poe2Items.ItemType ManaFlask = new(Poe2Items.LesserManaFlask, 2632, "Lesser Mana Flask", 2132925928, 1, 2, 1, 36530,
        ["Base", "Quality", "LocalStats", "Charges", "Mods", "Usable", "Flask"], Flask: new(2, 0, 50, 20, 60, 10));
    static readonly IReadOnlyDictionary<string, Poe2Items.ItemType> Types =
        new Dictionary<string, Poe2Items.ItemType> { [LifeFlask.Id] = LifeFlask, [ManaFlask.Id] = ManaFlask };

    // The camp's well as the Gateway creates it (server-objects.json's components, in .ot order).
    static ServerObjectPoe2 Well(int x, int y) => new(ServerObjectPoe2.HealingWellPath, x, y,
        ["Positioned", "BaseEvents", "InteractionAction", "Animated", "MinimapIcon", "StateMachine"]);

    // The click seen live on the camp's well (gateway-ring.log, 2026-11-30), with the object id and cell of the test's.
    static byte[] Click(uint id, int x, int y) =>
        Convert.FromHexString("01A5" + "00" + "2000C266" + "0402" + "FF" + "08" + id.ToString("X8") + x.ToString("X8") + y.ToString("X8"));

    // A level 1 Warrior (58 life, 48 mana) with both flasks, hit by a zombie for 40 at time 1 (as InstanceFlasksPoe2Tests).
    static InstanceSessionPoe2 InWorld(int wellX = 203, bool town = false)
    {
        var variety = new Poe2Monsters.Variety("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", 1736,
            [.. MonsterObjectPoe2.BaseComponents], AttackSpeed: 2000, MaximumAttackDistance: 7, MovementSpeed: 7, MaxAgroRange: 40);
        var attack = new Poe2Monsters.Attack(40, 40, 2000, 7, 21391, 26777);
        var zombie = new Poe2Monster(variety.Id, 1736, 2, new MonsterObjectPoe2(205, 200, 20, MonsterObjectPoe2.BaseComponents), variety, null, attack);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Mana: 48, Skills: WarriorSkills),
            walkSpeed: 10, monsters: [zombie], random: new Random(1), itemTypes: Types, startingFlasks: true, serverObjects: [Well(wellX, 200)],
            area: new Poe2Areas.Area(town ? "G1_town" : "G1_2", 1, 1, [], Town: town));
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return session;
    }

    [Fact]
    public void The_well_is_known_by_its_type()
    {
        Assert.True(Well(0, 0).IsHealingWell);
        Assert.False(new ServerObjectPoe2(ServerObjectPoe2.StashPath, 0, 0, ["Positioned"]).IsHealingWell);
        Assert.True(ServerObjectPoe2.CanSerialize(Well(0, 0).Components));
    }

    [Fact]
    public void A_click_on_the_well_fills_life_mana_and_the_flasks()
    {
        var session = InWorld();
        session.Tick(0);                                   // the zombie swings
        session.Tick(1);                                   // and hits for 40
        Assert.Equal(18, session.PlayerLife);
        session.Handle(Convert.FromHexString("008C0000000000"), 1);   // the life flask: 10 charges
        session.Handle(Convert.FromHexString("008C0000000001"), 1);   // the mana flask
        Assert.Equal([50, 50], session.Flasks.OrderBy(f => f.X).Select(f => f.Item.Charges));
        uint well = session.ServerObjectId(0);

        var started = session.Handle(Click(well, 203, 200), 1.2);

        // The interact action (0x1c8) at once, as for an NPC or the stash; the well is within reach.
        Assert.Equal("01C8", Convert.ToHexString(Assert.Single(started), 0, 2));
        var used = session.Tick(1.3);

        Assert.Contains(InstanceCombatPoe2.LifeUpdate(Player, 58), used);
        Assert.Equal(58, session.PlayerLife);
        Assert.Equal(2, used.Count(m => m[0] == 0x00 && m[1] == 0xde));   // one per flask refilled
        AssertShown(used, well);
        Assert.Equal([60, 60], session.Flasks.OrderBy(f => f.X).Select(f => f.Item.Charges));
        Assert.Equal(48, session.PlayerMana);
        // Saved with the inventory: the flask bar's items carry their charges.
        Assert.Contains(session.SavedItems, s => s.InventoryId == InstanceFlasksPoe2.FlaskInventoryId && s.TypeHash == LifeFlask.Hash);
    }

    static readonly Poe2Items.ItemType Charm = new("Test/Charm", 10, "Charm", 0x44444444, 1, 1, 1, 5, ["Base", "Quality", "Mods", "Flask", "Charges"],
        Flask: new(Poe2Items.CharmFlaskType, 0, 0, 30, 40, 40));

    static InstanceSessionPoe2 WithCharm(int charges, ServerObjectPoe2 at, bool town)
    {
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Mana: 48, Skills: WarriorSkills), walkSpeed: 10,
            random: new Random(1), itemTypes: new Dictionary<string, Poe2Items.ItemType> { [Charm.Id] = Charm }, serverObjects: [at],
            items: [new SavedItem(InstanceFlasksPoe2.FlaskInventoryId, InstanceSessionPoe2.FirstCharmSlot, 0, Charm.Hash, 1, FlaskCharges: charges)],
            area: new Poe2Areas.Area(town ? "G1_town" : "G1_2", 1, 1, [], Town: town));
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return session;
    }

    // With life, mana and flasks full, a charm that lacks charges is filled alone.
    [Fact]
    public void A_click_on_the_well_fills_a_charm_alone()
    {
        var session = WithCharm(5, Well(203, 200), town: true);
        Assert.Equal(5, Assert.Single(session.Flasks).Item.Charges);
        uint well = session.ServerObjectId(0);
        session.Handle(Click(well, 203, 200), 0);
        var used = session.Tick(0.1);
        Assert.Equal(40, Assert.Single(session.Flasks).Item.Charges);
        Assert.Single(used, m => m[0] == 0x00 && m[1] == 0xde);
        Assert.DoesNotContain(used, m => m[0] == 0x01 && m[1] == 0xcf);
        AssertShown(used, well);
    }

    [Theory]
    [InlineData(ServerObjectPoe2.CheckpointPath)]
    [InlineData("Metadata/MiscellaneousObjects/Waypoint")]
    public void A_checkpoint_and_a_waypoint_outside_a_town_fill_a_charm_alone(string path)
    {
        var session = WithCharm(5, new ServerObjectPoe2(path, 210, 200, ["Positioned", "BaseEvents"]), town: false);
        for (int i = 1; i <= 5; i++) session.Tick(i * 0.1);
        Assert.Equal(40, Assert.Single(session.Flasks).Item.Charges);
    }

    [Fact]
    public void A_far_well_is_walked_to_first()
    {
        var session = InWorld(wellX: 240);
        session.Handle(Convert.FromHexString("008C0000000000"), 0);
        uint well = session.ServerObjectId(0);

        session.Handle(Click(well, 240, 200), 0);

        // 40 cells away, in range from 28 (1.0: 32) at 10 cells a second: there 1.2 (0.8) seconds later.
        Assert.DoesNotContain(session.Tick(0.5), m => m[0] == 0x00 && m[1] == 0xde);
        Assert.Contains(session.Tick(2.5), m => m[0] == 0x00 && m[1] == 0xde);
        Assert.Equal(60, session.Flasks.Single(f => f.X == 0).Item.Charges);
    }

    [Fact]
    public void A_full_character_s_use_is_seen_and_heard_and_fills_nothing()
    {
        var session = InWorld(town: true);
        uint well = session.ServerObjectId(0);

        session.Handle(Click(well, 203, 200), 0);

        var used = session.Tick(0.1);
        Assert.DoesNotContain(used, m => m[0] == 0x00 && m[1] == 0xde);
        Assert.DoesNotContain(used, m => m.Length > 1 && m[0] == 0x01 && m[1] == 0xcf);
        Assert.Equal((58, 48), (session.PlayerLife, session.PlayerMana));
        AssertShown(used, well);
        // And again at the next click.
        session.Handle(InstanceCombatPoe2Tests.Release, 1.9);
        session.Handle(Click(well, 203, 200), 2);
        AssertShown(session.Tick(2.1), well);
    }

    // The effect from the well to the player and the sound, in the official server's order: the effect, what it filled, its source, the sound.
    static void AssertShown(IReadOnlyList<byte[]> used, uint well)
    {
        var sent = used.ToList();
        int At(byte[] message) => sent.FindIndex(m => m.AsSpan().SequenceEqual(message));
        int effect = At(InstanceSessionPoe2.HealEffect(Player)), source = At(InstanceSessionPoe2.HealSource(Player, well));
        string path = Convert.ToHexString(System.Text.Encoding.Unicode.GetBytes(InstanceSessionPoe2.WellUseAudio));
        int sound = sent.FindIndex(m => m[0] == 0x02 && m[1] == 0xf7 && Convert.ToHexString(m).Contains(path));
        Assert.True(effect >= 0 && source > effect && sound > source);
    }

    // The two messages' own bytes as recorded from the official server (4739774100, 29 December 2026): there her well was object 35.
    [Fact]
    public void The_effect_and_its_source_carry_the_official_bytes()
    {
        Assert.EndsWith("2D87" + "000D" + "073E030000" + "0000803F" + "00000000", Convert.ToHexString(InstanceSessionPoe2.HealEffect(Player)));
        Assert.EndsWith("0C" + "01D4801A6400010123000000", Convert.ToHexString(InstanceSessionPoe2.HealSource(Player, 35)));
    }

    [Fact]
    public void A_well_ends_the_flasks_recovery_with_the_full_life()
    {
        InstanceSessionPoe2 Drink()
        {
            var session = InWorld();
            session.Tick(0);
            session.Tick(1);
            session.Handle(Convert.FromHexString("008C0000000000"), 1);
            session.Tick(1.3);
            Assert.InRange(session.PlayerLife, 19, 40);             // the recovery runs
            return session;
        }
        var control = Drink();
        int at = control.PlayerLife;
        control.Tick(1.6);
        Assert.InRange(control.PlayerLife, at + 1, 57);              // and would go on
        var s = Drink();
        s.Handle(Click(s.ServerObjectId(0), 203, 200), 1.4);
        s.Handle(InstanceCombatPoe2Tests.Release, 1.41);
        s.Tick(1.5);
        Assert.Equal(58, s.PlayerLife);
        s.Tick(2);                                                   // the next swing, which lands at 3 s, before the recovery's end at 4 s
        for (double t = 3; t < 4.9; t += 0.1)
        {
            s.Tick(t);
            Assert.Equal(18, s.PlayerLife);
        }
        Assert.Equal(60, s.Flasks.OrderBy(f => f.X).First().Item.Charges);
    }
}
