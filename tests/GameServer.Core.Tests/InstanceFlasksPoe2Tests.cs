using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>PoE2's flasks: the starting flasks, a use's charges and recovery, the charges kills give back
/// (PORTING-POE2.md, wave 32; written without a live test).</summary>
public class InstanceFlasksPoe2Tests
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static readonly IReadOnlyList<GrantedSkillPoe2> WarriorSkills = Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior));
    static readonly byte[] PunchZombie = Convert.FromHexString("01A500000001020400FF08000010010000" + "00D2" + "000000C8");
    const uint Player = InstanceSessionPoe2.DefaultPlayerId, FlaskBar = 12;

    static readonly Poe2Items.ItemType LifeFlask = new(Poe2Items.LesserLifeFlask, 2623, "Lesser Life Flask", 2593649162, 1, 2, 1, 36521,
        ["Base", "Quality", "LocalStats", "Charges", "Mods", "Usable", "Flask"], Flask: new(1, 50, 0, 30, 60, 10));
    static readonly Poe2Items.ItemType ManaFlask = new(Poe2Items.LesserManaFlask, 2632, "Lesser Mana Flask", 2132925928, 1, 2, 1, 36530,
        ["Base", "Quality", "LocalStats", "Charges", "Mods", "Usable", "Flask"], Flask: new(2, 0, 50, 20, 60, 10));
    static readonly IReadOnlyDictionary<string, Poe2Items.ItemType> Types = new Dictionary<string, Poe2Items.ItemType> { [LifeFlask.Id] = LifeFlask, [ManaFlask.Id] = ManaFlask };

    // A level 1 Warrior (58 life, 48 mana) with a zombie at (205, 200) that swings at time 0 and every two seconds, each
    // hit landing a second after the swing.
    static InstanceSessionPoe2 InWorld(int damage = 40, IEnumerable<SavedItem>? items = null, bool startingFlasks = true)
    {
        var variety = new Poe2Monsters.Variety("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", 1736,
            [.. MonsterObjectPoe2.BaseComponents], AttackSpeed: 2000, MaximumAttackDistance: 7, MovementSpeed: 7, MaxAgroRange: 40);
        var attack = new Poe2Monsters.Attack(damage, damage, 2000, 7, 21391, 26777);
        var zombie = new Poe2Monster(variety.Id, 1736, 2, new MonsterObjectPoe2(205, 200, 20, MonsterObjectPoe2.BaseComponents), variety, null, attack);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Mana: 48, Skills: WarriorSkills),
            monsters: [zombie], random: new Random(1), itemTypes: Types, items: items, startingFlasks: startingFlasks);
        session.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        return session;
    }

    static byte[] Use(uint inventory, uint item) => Convert.FromHexString("007000" + inventory.ToString("X8") + item.ToString("X8"));

    static IEnumerable<string> Ids(IEnumerable<byte[]> messages) => messages.Select(m => Convert.ToHexString(m, 0, 2));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(18, 18)]
    [InlineData(99, 60)]
    public void Legacy_flask_charges_survive_item_rebuild_and_relogin(int stored, int expected)
    {
        var json = $$"""
            [{"InventoryId":12,"X":0,"Y":0,"TypeHash":2593649162,"Stack":1,"FlaskCharges":{{stored}}},
             {"InventoryId":12,"X":1,"Y":0,"TypeHash":2132925928,"Stack":1},
             {"InventoryId":1,"X":0,"Y":0,"TypeHash":2593649162,"Stack":1,"FlaskCharges":11}]
            """;
        for (int i = 0; i < 2; i++)
        {
            var session = InWorld(items: System.Text.Json.JsonSerializer.Deserialize<SavedItem[]>(json), startingFlasks: false);
            Assert.Equal(expected, session.Flasks.Single(f => f.X == 0).Item.Charges);
            Assert.Equal(60, session.Flasks.Single(f => f.X == 1).Item.Charges);
            Assert.Equal(11, Assert.Single(session.MainInventory).Item.Charges);
            json = System.Text.Json.JsonSerializer.Serialize(session.SavedItems);
        }
    }

    [Fact]
    public void A_flask_missing_its_charge_table_stays_in_the_save_until_the_table_returns()
    {
        var saved = new SavedItem(FlaskBar, 0, 0, LifeFlask.Hash, 1, FlaskCharges: 17);
        var partial = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Mana: 48),
            itemTypes: new Dictionary<string, Poe2Items.ItemType> { [LifeFlask.Id] = LifeFlask with { Flask = null } },
            items: [saved]);
        Assert.Empty(partial.Flasks);
        Assert.Equal(saved, Assert.Single(partial.SavedItems));
        Assert.Equal(17, Assert.Single(InWorld(items: partial.SavedItems).Flasks).Item.Charges);
    }

    [Fact]
    public void A_used_flask_keeps_the_remaining_charges()
    {
        var s = InWorld();
        s.Handle(Use(FlaskBar, s.Flasks[0].Id), 0);
        Assert.Equal(50, InWorld(items: s.SavedItems).Flasks.Single(f => f.X == 0).Item.Charges);
    }

    [Fact]
    public void An_unchanged_flask_bar_does_not_write_and_multiple_uses_flush_one_snapshot()
    {
        var saves = new List<IReadOnlyList<SavedItem>>();
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Mana: 48, Skills: WarriorSkills),
            itemTypes: Types, startingFlasks: true, onItems: saves.Add);
        s.Handle(AreaGenerated, -InstanceSessionPoe2.ArrivalSeconds);
        s.FlushFlaskCharges();
        Assert.Empty(saves);
        s.Handle(Use(FlaskBar, s.Flasks[0].Id), 0);
        s.Handle(Use(FlaskBar, s.Flasks[0].Id), 1);
        Assert.Empty(saves);
        s.FlushFlaskCharges();
        s.FlushFlaskCharges();
        Assert.Equal(40, InWorld(items: Assert.Single(saves)).Flasks.Single(f => f.X == 0).Item.Charges);
    }

    [Fact]
    public void The_use_request_is_read()
    {
        Assert.Equal(new InstanceFlasksPoe2.UseFlask(12, 7), InstanceFlasksPoe2.ReadUseFlask(Use(12, 7)));
        Assert.Null(InstanceFlasksPoe2.ReadUseFlask(Convert.FromHexString("00700000000001")));
    }

    [Fact]
    public void A_new_character_has_a_life_and_a_mana_flask_full_of_charges()
    {
        var session = InWorld();

        var flasks = session.Flasks;
        Assert.Equal([(LifeFlask.Hash, (byte)0, 60), (ManaFlask.Hash, (byte)1, 60)], flasks.Select(f => (f.Item.TypeHash, f.X, f.Item.Charges)));
        Assert.Equal(2, Ids(session.EnterWorld()).Count(id => id == "00DE"));
        Assert.Contains(session.SavedItems, s => s.InventoryId == FlaskBar && s.TypeHash == ManaFlask.Hash);
        Assert.Equal(48, session.PlayerMana);
    }

    // Build 26744644 names the flask bar slot (C→S 0x8c), live 2026-11-29: key 1 sent 008C 00 00000000.
    [Fact]
    public void The_flask_key_names_the_bar_slot()
    {
        var session = InWorld();
        session.Tick(0);
        session.Tick(1);
        var inSlot0 = session.Flasks.Single(f => f.X == 0);

        var drunk = session.Handle(Convert.FromHexString("008C0000000000"), 1);
        Assert.Equal(["0297", "00DE"], Ids(drunk).Take(2));
        Assert.Equal("0297" + "00" + LifeFlask.Hash.ToString("X8") + "000000000000000000000000", Convert.ToHexString(drunk[0]));   // its sound
        Assert.True(session.Flasks.Single(f => f.X == 0).Item.Charges < inSlot0.Item.Charges);
        Assert.Empty(session.Handle(Convert.FromHexString("008C0000000009"), 1));   // an empty slot
    }

    [Fact]
    public void A_flask_use_spends_charges_and_recovers_life_over_its_time()
    {
        var session = InWorld();
        session.FlaskRates = false;            // each whole point told
        session.Tick(0);                       // the zombie swings
        session.Tick(1);                       // and hits for 40
        Assert.Equal(18, session.PlayerLife);
        uint life = session.Flasks[0].Id;

        var reply = session.Handle(Use(FlaskBar, life), 1);

        Assert.Equal(["0297", "00DE"], Ids(reply));
        Assert.Equal(50, session.Flasks.Single(f => f.Item.TypeHash == LifeFlask.Hash).Item.Charges);
        // 50 life over 3 seconds: 16 after one second, 31 after 1.9 (before the zombie's next hit at 3).
        Assert.Contains(InstanceCombatPoe2.LifeUpdate(Player, 34), session.Tick(2));
        Assert.Equal(34, session.PlayerLife);
        Assert.Contains(InstanceCombatPoe2.LifeUpdate(Player, 49), session.Tick(2.9));
        Assert.Equal(49, session.PlayerLife);
    }

    // The bodies of the official 0x1d3 of her own flasks (28 and 29 Dec, 1.0.1): the same flasks, 50 in 3 s and 50 in 2 s.
    const string LifeOn = "048E52019BDF83E8A77D01AFF283E8", LifeOff = "048E52009BDF00A77D00AFF200",
        ManaOn = "058E52019BE085DCA41001AFF585DCC066E785DC", ManaOff = "058E52009BE000A41000AFF500C066E700";

    static List<string> StatBodies(IEnumerable<byte[]> sent) => [.. sent.Where(m => m[0] == 1 && m[1] == 0xd3).Select(m => Convert.ToHexString(m, 14, m.Length - 14))];
    static readonly Poe2Buffs FlaskBuffs = new([new Poe2Buffs.Buff("flask_effect_life", 5, false, null, 1, false, []), new Poe2Buffs.Buff("flask_effect_mana", 12, false, null, 1, false, [])]);
    static List<(int Current, float Part)> LifeTold(IEnumerable<byte[]> sent) => [.. sent.Select(InstanceCombatPoe2.ReadLifeUpdate)
        .Where(u => u is { ObjectId: Player, Pool: InstanceCombatPoe2.LifePool }).Select(u => (u!.Value.Current, u.Value.Fraction))];

    [Fact]
    public void A_flask_tells_its_rate_as_recorded_and_the_client_fills_the_globe()
    {
        var session = InWorld();
        session.Buffs = FlaskBuffs;
        session.Tick(0);
        session.Tick(1);
        Assert.Equal(18, session.PlayerLife);
        var reply = session.Handle(Use(FlaskBar, session.Flasks[0].Id), 1).ToList();
        Assert.Contains(LifeOn, StatBodies(reply));
        Assert.True(reply.FindIndex(m => m[0] == 1 && m[1] == 0xeb) is >= 0 and var buff && buff < reply.FindIndex(m => m[0] == 1 && m[1] == 0xd3));
        // No whole points on the way: the client has the rate.
        for (int k = 1; k < 59; k++)
        {
            var sent = session.Tick(1 + k / 30.0);
            Assert.Empty(LifeTold(sent));
            Assert.DoesNotContain(LifeOff, StatBodies(sent));
        }
        Assert.Equal(18 + 32, session.PlayerLife);
        // The hit at 3 s says what is left with its part of a point: 18 + 33.33 - 40.
        var (current, part) = LifeTold(session.Tick(3))[0];
        Assert.Equal(11.333, current + part, 2);
        Assert.InRange(part, 0.32, 0.35);
        // After its 3 seconds it ends.
        Assert.Contains(LifeOff, StatBodies(session.Tick(4.01)));
    }

    [Fact]
    public void A_flask_that_fills_the_pool_ends_as_recorded_and_the_full_pool_is_told()
    {
        var session = InWorld(damage: 10);
        session.Buffs = FlaskBuffs;
        session.Tick(0);
        session.Tick(1);
        Assert.Equal(48, session.PlayerLife);
        session.Handle(Use(FlaskBar, session.Flasks[0].Id), 1);
        Assert.Empty(LifeTold(session.Tick(1.5)));
        var full = session.Tick(1.7);
        Assert.Equal([(58, 0f)], LifeTold(full));
        Assert.Contains(LifeOff, StatBodies(full));
        Assert.Contains("01EC", Ids(full));
    }

    [Fact]
    public void A_mana_flask_tells_its_rate_as_recorded()
    {
        var session = InWorld(damage: 0);
        session.Buffs = FlaskBuffs;
        WornStats.Set(session, "_playerMana", 5);
        session.Tick(0);
        Assert.Contains(ManaOn, StatBodies(session.Handle(Use(FlaskBar, session.Flasks[1].Id), 0)));
        for (int k = 1; k < 30; k++) Assert.DoesNotContain("01CF", Ids(session.Tick(k / 30.0)));
        var rest = Enumerable.Range(30, 60).SelectMany(k => session.Tick(k / 30.0)).ToList();
        Assert.Contains(ManaOff, StatBodies(rest));
        Assert.Contains(InstanceCombatPoe2.LifeUpdate(Player, 48, InstanceCombatPoe2.ManaPool), rest);
    }

    [Fact]
    public void A_mana_flask_refills_the_mana_the_server_keeps()
    {
        var session = InWorld(damage: 0);
        uint mana = session.Flasks[1].Id;
        // No mana is spent yet: a use at full mana spends charges and moves nothing.
        Assert.Equal(["0297", "00DE"], Ids(session.Handle(Use(FlaskBar, mana), 0)).Take(2));
        Assert.DoesNotContain("01CF", Ids(session.Tick(3)));
        Assert.Equal(48, session.PlayerMana);
    }

    [Fact]
    public void A_flask_without_the_charges_does_nothing()
    {
        var session = InWorld(damage: 0);
        uint life = session.Flasks[0].Id;

        session.FlaskRates = false;
        for (int use = 0; use < 6; use++)
        {
            Assert.Equal(["0297", "00DE"], Ids(session.Handle(Use(FlaskBar, session.Flasks[0].Id), use)));
        }

        Assert.Equal(0, session.Flasks[0].Item.Charges);
        Assert.Empty(session.Handle(Use(FlaskBar, session.Flasks[0].Id), 7));
        Assert.Empty(session.Handle(Use(FlaskBar, life + 99), 7));
        Assert.Empty(session.Handle(Use(1, session.Flasks[0].Id), 7));
    }

    // Wave 95: a kill gives charges by the monster's Power and rarity (Poe2FlaskRules): a magic monster's Power 2 at
    // 50 + 50 % is two charges (a normal one's half a charge is kept until it makes a whole one).
    [Theory]
    [InlineData(MonsterRarity.Normal, 50, 0)]
    [InlineData(MonsterRarity.Magic, 52, 1)]
    [InlineData(MonsterRarity.Rare, 60, 1)]
    public void A_kill_gives_the_flasks_charges_by_the_monsters_power(MonsterRarity rarity, int charges, int changes)
    {
        var variety = new Poe2Monsters.Variety("Metadata/Monsters/Zombies/CourtGuardZombieUnarmed", 1736, [.. MonsterObjectPoe2.BaseComponents]);
        var zombie = new Poe2Monster(variety.Id, 1736, 2, new MonsterObjectPoe2(210, 200, 1, MonsterObjectPoe2.BaseComponents) { Rarity = rarity }, variety);
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Mana: 48, Skills: WarriorSkills),
            monsters: [zombie], random: new Random(1), itemTypes: Types, startingFlasks: true);
        session.Handle(AreaGenerated, 0);
        session.Handle(Use(FlaskBar, session.Flasks[0].Id), 0);

        session.Handle(PunchZombie, 0);
        session.Handle(InstanceCombatPoe2Tests.Release, 0);   // the client lets go at once
        var kill = session.Tick(1);

        Assert.Equal(charges, session.Flasks.Single(f => f.Item.TypeHash == LifeFlask.Hash).Item.Charges);
        Assert.Equal(60, session.Flasks.Single(f => f.Item.TypeHash == ManaFlask.Hash).Item.Charges);   // full already
        Assert.Equal(changes, Ids(kill).Count(id => id == "00DE"));
    }

    [Fact]
    public void Saved_flasks_come_back_full_in_their_cells()
    {
        var session = InWorld(items: [new SavedItem(FlaskBar, 1, 0, ManaFlask.Hash, 1)]);

        var flask = Assert.Single(session.Flasks);
        Assert.Equal((ManaFlask.Hash, (byte)1, 60), (flask.Item.TypeHash, flask.X, flask.Item.Charges));
        Assert.Empty(InWorld(startingFlasks: false).Flasks);
    }

    [Fact]
    public void A_flask_heals_the_same_in_one_tick_as_in_many()
    {
        (int Life, long Charges) Heal(params double[] ticks)
        {
            var session = InWorld(57);
            session.Tick(0);
            session.Tick(1);
            Assert.Equal(1, session.PlayerLife);
            _ = session.DamageMonsterQuietly(0, 1000, 1).Count();
            session.Handle(Use(FlaskBar, session.Flasks[0].Id), 1);
            foreach (double t in ticks) session.Tick(t);
            var after = (session.PlayerLife, (long)session.Flasks.Single(f => f.Item.TypeHash == LifeFlask.Hash).Item.Charges);
            Assert.DoesNotContain(session.Tick(ticks[^1]).Concat(session.Tick(ticks[^1] + 1)), m => m[0] == 0x01 && m[1] == 0xcf);
            Assert.Equal(after.PlayerLife, session.PlayerLife);
            return after;
        }
        var once = Heal(6);
        Assert.True(once is { Life: > 40 and < 58, Charges: 50 }, once.ToString());
        Assert.Equal(once, Heal([.. Enumerable.Range(1, 150).Select(i => 1 + i / 30.0)]));
        Assert.Equal(once, Heal(1.7, 2.9, 3.99, 6));
    }
}
