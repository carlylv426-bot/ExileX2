using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The worn cosmetics drawn (PORTING-POE2.md, wave 94; static, not seen live, Game_POE2_MTX_DRAW=1): skins and
/// attachments in the model's records, weapon effects, the cosmetic-only visual slots, the character screen's preview,
/// the cosmetics' stats and the pets.</summary>
[Collection(SharedState.Name)]
public class CosmeticLooksPoe2Tests : SharedState
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");

    // MicrotransactionSlot rows as mtx_looks.py writes them (Id, name, _7 visual slot, _11 group).
    static readonly Poe2CosmeticLooks.Slot WeaponSkin = new(1, "Weapon Skin", 0, 1, false);
    static readonly Poe2CosmeticLooks.Slot WeaponEffect = new(2, "Weapon Effect", 0, 2, true);
    static readonly Poe2CosmeticLooks.Slot HelmetAttachment = new(8, "Helmet Attachment", 20, 5, false);
    static readonly Poe2CosmeticLooks.Slot BodySkin = new(9, "Body Armour Skin", 6, 6, false);
    static readonly Poe2CosmeticLooks.Slot BackAttachment = new(10, "Back Attachment", 7, 7, false);
    static readonly Poe2CosmeticLooks.Slot Footprints = new(13, "Footprints", 19, 10, false);
    static readonly Poe2CosmeticLooks.Slot Pet1 = new(18, "Pet", null, 15, false);
    static readonly Poe2CosmeticLooks.Slot Pet2 = new(19, "Pet", null, 15, false);
    static readonly Poe2CosmeticLooks.Slot SkillEffect = new(55, "Skill Gem Effect", null, 28, false);

    static readonly Poe2CosmeticLooks.PetType Otter = new(477, "Metadata/Pet/OtterPet/WhiteOtter",
        ["Positioned", "Stats", "Pathfinding", "Buffs", "Life", "Animated", "Actor", "PetAi", "Functions", "StateMachine", "InteractionAction"],
        "Metadata/Pet/OtterPet/WhiteOtter.ao", [("Interactable", 0)]);
    static readonly Poe2CosmeticLooks.PetType Kiwi = new(0, "Metadata/Pet/Kiwi/Basic",
        ["Positioned", "Stats", "Pathfinding", "Buffs", "Life", "Animated", "Actor", "PetAi", "Functions"], "Metadata/Pet/Kiwi/Basic.ao", []);
    static readonly Poe2CosmeticLooks.PetType Bracketed = Kiwi with { Type = "Metadata/Pet/Odd/One", Components = [.. Kiwi.Components, "Sector"] };

    const uint ArmourSkin = 0x11111111, MaceSkin = 0x22222222, Flames = 0x33333333, Wings = 0x44444444, Horns = 725186138,
        Steps = 0x55555555, OtterHash = 1386726148, KiwiHash = 0x66666666, OddHash = 0x77777777, Fireball = 0x88888888, OldArmour = 0x99999999;

    static readonly Poe2CosmeticLooks Table = new(
        [WeaponSkin, WeaponEffect, HelmetAttachment, BodySkin, BackAttachment, Footprints, Pet1, Pet2, SkillEffect],
        [
            new(ArmourSkin, 0x0a01, 0, [6], []),
            new(MaceSkin, 0x0b02, 0, [1], []),
            new(Flames, 0, 0x0c03, [2], []),
            new(Wings, 0x0d04, 0, [7], [(5001, 1)]),
            new(Horns, 0x0e05, 0, [5], []),
            new(Steps, 0, 0x0f06, [10], [(4000, 3)]),
            new(Fireball, 0, 0, [28], [(4100, 7)]),
            new(OldArmour, 0x0a09, 0, [6], [], Unsupported: true),
            new(OtterHash, 0, 0, [], [], Otter),
            new(KiwiHash, 0, 0, [], [], Kiwi),
            new(OddHash, 0, 0, [], [], Bracketed),
        ]);

    static readonly VisibleItem Mace = new(0, 52869, 0xff, 13);
    static readonly VisibleItem Cuirass = new(6, 45422, 0xff, 25);

    [Fact]
    public void A_skin_goes_in_the_items_first_reference_and_a_weapon_effect_in_its_second()
    {
        var dressed = Table.Dress([Mace, Cuirass], [(9, ArmourSkin), (1, MaceSkin), (2, Flames)]);

        Assert.Equal(Cuirass with { SkinVisual = 0x0a01, SkinHash = ArmourSkin }, dressed.Single(v => v.Slot == 6));
        Assert.Equal(Mace with { SkinVisual = 0x0b02, SkinHash = MaceSkin, EffectVisual = 0x0c03, EffectHash = Flames },
            dressed.Single(v => v.Slot == 0));
        Assert.Equal(2, dressed.Count);
    }

    [Fact]
    public void A_cosmetic_only_slot_gets_a_record_of_its_own_and_a_skin_needs_an_item()
    {
        // Wings on the back (visual slot 7), horns on the helmet (20); a body skin with no body armour draws nothing.
        var dressed = Table.Dress([Mace], [(10, Wings), (8, Horns), (9, ArmourSkin)]);

        Assert.Equal([0, 7, 20], dressed.Select(v => (int)v.Slot));
        Assert.Equal(new VisibleItem(7, 0x0d04) { SkinVisual = 0x0d04, SkinHash = Wings }, dressed[1]);
        Assert.Equal(Mace, dressed[0]);
        Assert.Equal(new HashSet<byte> { 7, 20 }, Table.CosmeticSlotsFilled([(10, Wings), (8, Horns), (9, ArmourSkin)]));
    }

    [Fact]
    public void A_cosmetic_in_a_slot_it_does_not_fit_or_unknown_draws_nothing()
    {
        // The armour skin's group (6) is not the back attachment's (7); an unknown hash, an unknown slot.
        var dressed = Table.Dress([Mace, Cuirass], [(10, ArmourSkin), (9, 0x12345678), (60, ArmourSkin), (2, MaceSkin)]);

        Assert.Equal([Mace, Cuirass], dressed);
    }

    [Fact]
    public void An_update_empties_the_cosmetic_only_slots_no_longer_worn()
    {
        var dressed = Table.Dress([Mace], [(8, Horns)], emptied: [7, 20, 6]);

        // Slot 7 empty (the wings came off), 20 still the horns; 6 is an item's slot, not emptied here.
        Assert.Equal([0, 7, 20], dressed.Select(v => (int)v.Slot));
        Assert.Equal(VisibleItem.Empty(7), dressed[1]);
        Assert.Equal(0x0e05, dressed[2].SkinVisual);
    }

    [Fact]
    public void The_record_carries_the_skin_and_the_effect_as_the_client_reads_them()
    {
        var w = new BlobWriter();
        CharacterPreviewPoe2.Record(w, Mace with { SkinVisual = 0x0b02, SkinHash = MaceSkin, EffectVisual = 0x0c03, EffectHash = Flames });

        // Type, (u16 ItemVisualIdentity, u32 MTXTypeGameSpecific HASH32, u8) skin, (u16 ItemVisualEffect, u32, u8) effect,
        // stance, the item's own art, three u8s (0x1426d6940 â†’ 0x1426d6520 / 0x1426d66f0).
        Assert.Equal("0D" + "020B" + "22222222" + "00" + "030C" + "33333333" + "00" + "FF" + "85CE" + "000000",
            Convert.ToHexString(w.ToArray()));
    }

    [Fact]
    public void The_stats_are_summed_without_a_skill_effects()
    {
        Assert.Equal([(4000u, 3), (5001u, 1)], Table.Stats([(13, Steps), (10, Wings), (55, Fireball)]));
        Assert.Empty(Table.Stats([(55, Fireball)]));
    }

    [Fact]
    public void The_pets_are_the_pet_slots_with_a_known_type()
    {
        Assert.Equal([((byte)18, Otter), ((byte)19, Kiwi)], Table.Pets([(19, KiwiHash), (18, OtterHash), (9, ArmourSkin)]));
        Assert.Empty(Table.Pets([(9, OtterHash)]));
    }

    [Fact]
    public void A_pets_blob_ends_with_PetAi_naming_its_owner()
    {
        Assert.True(PetObjectPoe2.CanSerialize(Kiwi.Components));
        Assert.True(PetObjectPoe2.CanSerialize(Otter.Components));
        Assert.False(PetObjectPoe2.CanSerialize(Bracketed.Components));
        Assert.False(PetObjectPoe2.CanSerialize(["Positioned", "Stats"]));   // no PetAi: not a pet

        var kiwi = new PetObjectPoe2(10, 20, 0x0102, Kiwi.Components).Blob();
        // ... Actor, PetAi (u32 owner, u32 0), Functions (nothing), the tasks byte.
        Assert.Equal("02010000" + "00000000" + "00", Convert.ToHexString(kiwi[^9..]));
        Assert.Equal(0x02, kiwi[0]);
        Assert.Equal(10, BinaryPrimitives.ReadInt32LittleEndian(kiwi.AsSpan(2)));

        // The otter adds its StateMachine (one state, no timers) and InteractionAction after PetAi.
        var otter = new PetObjectPoe2(10, 20, 0x0102, Otter.Components, SharedStates: [0]).Blob();
        Assert.Equal("02010000" + "00000000" + "0100" + "0000" + "01" + "00", Convert.ToHexString(otter[^14..]));

        // One with a shared timer (the Pet Rocks) sends its count and a u32 and a u8 for it.
        var rock = new PetObjectPoe2(10, 20, 0x0102, Otter.Components, SharedStates: [0], SharedTimers: 1).Blob();
        Assert.Equal("02010000" + "00000000" + "0101" + "0000" + "0000000000" + "01" + "00", Convert.ToHexString(rock[^19..]));
    }

    [Fact]
    public void The_preview_is_dressed_only_when_drawing_is_on()
    {
        IReadOnlyList<VisibleItem> preview = [Mace, Cuirass];
        SavedCosmeticPoe2[] worn = [new(9, ArmourSkin), new(10, Wings)];
        bool was = Poe2CosmeticLooks.Enabled;
        try
        {
            Poe2CosmeticLooks.Enabled = false;
            Assert.Same(preview, Poe2CosmeticLooks.DressPreview(preview, worn));
            var dressed = Poe2CosmeticLooks.DressPreview(preview, worn, Table);
            Assert.Equal(ArmourSkin, dressed.Single(v => v.Slot == 6).SkinHash);
            // Wings in visual slot 7 of the 31: the blob still has every slot, 7 filled.
            Assert.Equal(Wings, dressed.Single(v => v.Slot == 7).SkinHash);
            Assert.NotEmpty(CharacterPreviewPoe2.Blob(dressed));
            Assert.Same(preview, Poe2CosmeticLooks.DressPreview(preview, null, Table));
        }
        finally { Poe2CosmeticLooks.Enabled = was; }
    }

    [Fact]
    public void The_table_loads_from_its_json()
    {
        string path = Path.Combine(Path.GetTempPath(), $"mtx-looks-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, """
            {"slots": [
             {"id":9,"name":"Body Armour Skin","model":6,"group":6,"weaponEffect":false},
             {"id":18,"name":"Pet","model":null,"group":15,"weaponEffect":false}
            ],
            "looks": [
             {"hash":286331153,"visual":2561,"effect":0,"groups":[6],"stats":[[4000,3]]},
             {"hash":1386726148,"visual":0,"effect":0,"groups":[],"stats":[],"pet":{"row":477,"type":"Metadata/Pet/OtterPet/WhiteOtter","components":["Positioned","PetAi"],"model":"Metadata/Pet/OtterPet/WhiteOtter.ao","sharedStates":[["Interactable",0]],"sharedTimers":0}}
            ]}
            """);
        try
        {
            var table = Poe2CosmeticLooks.Load(path);
            Assert.Equal(2, table.Count);
            Assert.Equal(new Poe2CosmeticLooks.Slot(9, "Body Armour Skin", 6, 6, false), table.SlotOf(9));
            Assert.Null(table.SlotOf(18)!.Model);
            var skin = table.Of(ArmourSkin)!;
            Assert.Equal((ushort)2561, skin.Visual);
            Assert.Equal([(4000u, 3)], skin.Stats);
            var pet = table.Of(OtterHash)!.Pet!;
            Assert.Equal(("Metadata/Pet/OtterPet/WhiteOtter", 477), (pet.Type, pet.Row));
            Assert.Equal([("Interactable", 0)], pet.SharedStates);
            Assert.Same(Poe2CosmeticLooks.Empty, Poe2CosmeticLooks.Load(path + ".missing"));
        }
        finally { File.Delete(path); }
    }

    // A session in the world with the club in hand (the Gateway's starting weapon), owning and wearing the cosmetics.
    static readonly Poe2Items.ItemType WoodenClub = new("Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/FourOneHandMace1",
        2040, "Wooden Club", 1886603766, 2, 3, 1, 52869,
        ["Base", "LocalStats", "Mods", "AttributeRequirements", "Wieldable", "Weapon", "Quality", "Sockets"],
        ItemClass: 12, Weapon: new(6, 10, 690, 13, 500), StartingClasses: [6], Attack: new(400, 400), Wieldable: 5, ClassName: "One Hand Mace");

    static readonly Poe2Microtransactions Shop = new([
        new("ClubSkin", 10, MaceSkin, ""), new("Flames", 11, Flames, ""), new("Wings", 12, Wings, ""),
        new("Steps", 13, Steps, ""), new("BanditOtterPet", 6215, OtterHash, ""), new("Kiwi", 14, KiwiHash, ""),
        new("Odd", 15, OddHash, ""), new("Horns", 16, Horns, ""), new("OldArmour", 17, OldArmour, "")]);

    static (InstanceSessionPoe2 Session, IReadOnlyList<byte[]> Entered) Enter(IEnumerable<SavedCosmeticPoe2> worn, bool draw = true, double walkSpeed = DirectionWalk.DefaultSpeed,
        Poe2CosmeticLooks? table = null, uint playerId = InstanceSessionPoe2.DefaultPlayerId, Action<IReadOnlyList<SavedCosmeticPoe2>>? onWorn = null)
    {
        var classRow = Poe2Classes.Of(CharacterClass.Warrior);
        var player = new PlayerObjectPoe2(200, 200, 58, ClassRow: classRow.Index,
            Skills: Poe2StartingSkills.For(classRow, WoodenClub), Visible: [Poe2Items.Visible(WoodenClub)]);
        var session = new InstanceSessionPoe2(player, itemTypes: new Dictionary<string, Poe2Items.ItemType> { [WoodenClub.Id] = WoodenClub },
            weapon: WoodenClub, walkSpeed: walkSpeed, playerId: playerId) { SendEquipmentLook = true, SendHandLooks = true };
        session.SetUpShop(0, [MaceSkin, Flames, Wings, Steps, OtterHash, KiwiHash, OddHash, Horns, OldArmour], Shop, null);
        session.SetUpCosmetics(worn, onWorn);
        if (draw) session.CosmeticLooks = table ?? Table;
        return (session, session.Handle(AreaGenerated, 0));
    }

    static ushort Id(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m);

    static bool IsLook(byte[] m) => Id(m) == 0x2f9 && m[14] == InstanceEquipmentPoe2.InventoriesComponent;

    // The Inventories update's records: (visual slot, skin u16, skin hash, effect u16, effect hash, art), art 0 for empty.
    static List<(byte Slot, ushort Skin, uint SkinHash, ushort Effect, uint EffectHash, ushort Art)> Looks(byte[] m)
    {
        int at = m[13] < 0x80 ? 15 : 16;
        var list = new List<(byte, ushort, uint, ushort, uint, ushort)>();
        int n = m[at++];
        for (int i = 0; i < n; i++)
        {
            byte slot = m[at++], type = m[at++];
            if (type == 0) { list.Add((slot, 0, 0, 0, 0, 0)); continue; }
            ushort skin = BinaryPrimitives.ReadUInt16LittleEndian(m.AsSpan(at)); uint skinHash = BinaryPrimitives.ReadUInt32LittleEndian(m.AsSpan(at + 2));
            ushort effect = BinaryPrimitives.ReadUInt16LittleEndian(m.AsSpan(at + 7)); uint effectHash = BinaryPrimitives.ReadUInt32LittleEndian(m.AsSpan(at + 9));
            ushort art = BinaryPrimitives.ReadUInt16LittleEndian(m.AsSpan(at + 15));
            list.Add((slot, skin, skinHash, effect, effectHash, art));
            at += 20;
        }
        return list;
    }

    static byte[] Pick(byte slot, uint record) =>
        new LoginWriter().U16(InstanceShopPoe2.PickCosmeticId).U8(0).U8(slot).U32(record).U8(0).ToArray();

    [Fact]
    public void Entering_draws_the_worn_skin_effect_and_attachment_on_the_model()
    {
        var (_, entered) = Enter([new(1, MaceSkin), new(2, Flames), new(10, Wings)]);

        var looks = Looks(entered.Last(IsLook));
        Assert.Contains(((byte)0, (ushort)0x0b02, MaceSkin, (ushort)0x0c03, Flames, (ushort)52869), looks);
        Assert.Contains(((byte)7, (ushort)0x0d04, Wings, (ushort)0, 0u, (ushort)0x0d04), looks);
        // After the worn table, which the client needs first for its own slots.
        Assert.True(entered.ToList().FindIndex(m => Id(m) == InstanceShopPoe2.WornId) < entered.ToList().FindLastIndex(IsLook));
        // The wings' stat in the player's stats.
        Assert.Contains(entered, m => Id(m) == InstanceCombatPoe2.StatsUpdateId);
    }

    [Fact]
    public void Without_the_table_entering_draws_nothing_more()
    {
        var (_, drawn) = Enter([new(1, MaceSkin), new(18, OtterHash)]);
        var (_, plain) = Enter([new(1, MaceSkin), new(18, OtterHash)], draw: false);

        Assert.DoesNotContain(plain, m => Id(m) == 0x2f7 && m.Length > 17 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(13)) == InstanceEntities.ObjectTypeHash(Otter.Type));
        Assert.Contains(drawn, m => Id(m) == 0x2f7 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(13)) == InstanceEntities.ObjectTypeHash(Otter.Type));
        Assert.True(drawn.Count > plain.Count);
        Assert.DoesNotContain(plain, m => IsLook(m) && Looks(m).Any(l => l.SkinHash != 0));
    }

    [Fact]
    public void A_worn_pet_is_created_beside_the_player_and_owned_by_it()
    {
        var (session, entered) = Enter([new(18, OtterHash), new(19, OddHash)]);

        // The odd pet's Brackets cannot be written: only the otter.
        var (id, slot, type) = Assert.Single(session.Pets);
        Assert.Equal(((byte)18, Otter.Type), (slot, type));
        var create = entered.Single(m => Id(m) == 0x2f7 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id);
        Assert.Equal(InstanceProtocolPoe2.CreateObject(id, InstanceEntities.ObjectTypeHash(Otter.Type),
            new PetObjectPoe2(200 + InstanceSessionPoe2.PetDistance, 200 + InstanceSessionPoe2.PetDistance / 2, session.PlayerId,
                Otter.Components, SharedStates: [0]).Blob()), create);
    }

    [Fact]
    public void A_pet_follows_a_faster_player_at_the_speed_the_client_walks_it()
    {
        // Live 2026-12-01 (Game_POE2_MOVE_SPEED=100, the player at 74 cells/s): the estimate ran at 74 × 1.15 = 85.1 while
        // the client walked the pet at Pet.ot's base_speed 37, so the gap grew until a 0x64 came 46 cells or more from the
        // client's pet and the client hard-set it (a teleport). The estimate now walks at the client's 37.
        var (session, _) = Enter([new(18, KiwiHash)], walkSpeed: 2 * DirectionWalk.DefaultSpeed);
        var moves = new List<string>();
        session.MonsterTrace = moves.Add;
        uint pet = Assert.Single(session.Pets).Id;
        var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
        InstanceProtocol.CompactInt(w, 180); InstanceProtocol.CompactInt(w, 0);
        InstanceProtocol.CompactInt(w, 0); InstanceProtocol.CompactInt(w, 0);
        session.Handle(w.U8(0).ToArray(), 10);
        for (double t = 10; t < 13; t += 1 / 30.0) session.Tick(t);

        var petMoves = moves.Where(m => m.StartsWith($"move {pet} ")).ToList();
        Assert.Contains(petMoves, m => !m.Contains(" 0,0 at "));
        Assert.All(petMoves, m => Assert.EndsWith($"speed {PetObjectPoe2.Speed}", m[..m.LastIndexOf(" in ")]));
    }

    /// <summary>From leg to leg without a stop, as a chasing monster (ChaseCadencePoe2Tests), behind one who runs in circles of 17.5 cells.</summary>
    [Fact]
    public void A_pet_goes_on_from_leg_to_leg_behind_a_running_player()
    {
        var lines = new List<string> { "herSpeed\tstops\tnow\tstarts\tnow\tmessages\tnow\tfar\tnow\tbehind\tnow" };
        double before = 0, now = 0;
        foreach (double her in new[] { 25.0, DirectionWalk.DefaultSpeed, 50 })
        {
            ChaseCadencePoe2Tests.Told Run(bool join)
            {
                var (session, _) = Enter([new(18, KiwiHash)]);
                session.ChaseLegsJoin = join;
                uint pet = Assert.Single(session.Pets).Id;
                return ChaseCadencePoe2Tests.Follow(session, t => ((int)Math.Round(182.5 + 17.5 * Math.Cos((t - 1) * her / 17.5)), (int)Math.Round(200 + 17.5 * Math.Sin((t - 1) * her / 17.5))),
                    20, [(pet, session.FollowerWalkOf(pet), 0)], 3, begin: 1);
            }
            var (a, b) = (Run(false), Run(true));
            (before, now) = (before + a.Starts, now + b.Starts);
            lines.Add(FormattableString.Invariant($"{her}\t{a.Stops:0.00}\t{b.Stops:0.00}\t{a.Starts:0.00}\t{b.Starts:0.00}\t{a.Messages:0.00}\t{b.Messages:0.00}\t{a.Far:0.000}\t{b.Far:0.000}\t{a.Behind:0.0}\t{b.Behind:0.0}"));
        }
        if (Environment.GetEnvironmentVariable("LE2_CHASE_PETS") is { Length: > 0 } path) File.WriteAllLines(path, lines);
        Assert.True(now <= before, string.Join('\n', lines));
    }

    [Fact]
    public void A_pet_left_46_cells_behind_is_put_beside_its_owner_and_follows_again()
    {
        var (session, _) = Enter([new(18, KiwiHash)], walkSpeed: 2 * DirectionWalk.DefaultSpeed);
        uint pet = Assert.Single(session.Pets).Id;
        var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
        InstanceProtocol.CompactInt(w, 180); InstanceProtocol.CompactInt(w, 0);
        InstanceProtocol.CompactInt(w, 0); InstanceProtocol.CompactInt(w, 0);
        session.Handle(w.U8(0).ToArray(), 10);
        var sent = new List<(double T, byte[] M)>();
        for (double t = 10; t < 14; t += 1 / 30.0) sent.AddRange(session.Tick(t).Select(m => (t, m)));

        var forPet = sent.Where(s => BinaryPrimitives.ReadUInt16BigEndian(s.M) is InstanceMovementPoe2.DirectionMoveEchoId or InstanceMovementPoe2.TeleportId
            && BinaryPrimitives.ReadUInt32BigEndian(s.M.AsSpan(2)) == pet).ToList();
        var teleports = forPet.Where(s => BinaryPrimitives.ReadUInt16BigEndian(s.M) == InstanceMovementPoe2.TeleportId).ToList();
        Assert.NotEmpty(teleports);
        foreach (var (t, m) in teleports)
        {
            // Beside the player (its spot), never 46 cells off: the player walks +x from (200, 200) at 74 cells/s.
            int x = (int)BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(13)), y = (int)BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(17));
            Assert.Equal(200 + InstanceSessionPoe2.PetDistance / 2, y);
            Assert.InRange(x - 200 - 2 * DirectionWalk.DefaultSpeed * (t - 10), InstanceSessionPoe2.PetDistance - 2, InstanceSessionPoe2.PetDistance + 2);
            // The walk was stopped right before it, then the pet follows again.
            int i = forPet.FindIndex(s => s.M == m);
            Assert.Equal(InstanceMovementPoe2.DirectionMoveEcho(pet, 0, 0, 0, 0)[..13], forPet[i - 1].M[..13]);
            Assert.Equal(0, forPet[i - 1].M[13] | forPet[i - 1].M[14]);
        }
        Assert.Contains(forPet, s => s.T > teleports[0].T && BinaryPrimitives.ReadUInt16BigEndian(s.M) == InstanceMovementPoe2.DirectionMoveEchoId
            && (s.M[13] | s.M[14]) != 0);
        // No shaking: at most the stop and the teleport in a frame, and at least a second between teleports.
        Assert.All(forPet.GroupBy(s => s.T), g => Assert.True(g.Count() <= 2));
        for (int i = 1; i < teleports.Count; i++) Assert.True(teleports[i].T - teleports[i - 1].T > 1);
    }

    [Theory]
    [InlineData(1, 6216)]
    [InlineData(1, 13)]
    [InlineData(18, 11)]
    public void An_owned_cosmetic_cannot_replace_an_unrelated_slot(byte slot, uint record)
    {
        var (session, _) = Enter([new(1, MaceSkin), new(18, KiwiHash)]);
        var before = session.WornCosmetics.ToArray();
        int writes = 0;
        session.SetUpCosmetics(before, _ => writes++);
        var reply = session.Handle(Pick(slot, record), 1);
        Assert.Equal(before, session.WornCosmetics);
        Assert.Equal(0, writes);
        Assert.Equal(InstanceShopPoe2.WornId, Id(Assert.Single(reply)));
        Assert.Equal(Kiwi.Type, Assert.Single(session.Pets).Type);
    }

    [Fact]
    public void Misplaced_legacy_cosmetics_are_preserved_but_not_advertised_as_worn()
    {
        var (session, entered) = Enter([new(1, OtterHash), new(18, MaceSkin)]);
        Assert.Equal(2, session.WornCosmetics.Count);
        Assert.DoesNotContain(entered, m => Id(m) == InstanceShopPoe2.WornId);
        Assert.Empty(session.Pets);
    }

    [Fact]
    public void Slot_rules_work_even_with_model_updates_disabled()
    {
        var (session, _) = Enter([], draw: false);
        session.CosmeticSlotRules = Table;
        session.Handle(Pick(1, 6216), 1);
        Assert.Empty(session.WornCosmetics);
        session.Handle(Pick(19, 6216), 2);
        Assert.Equal(OtterHash, Assert.Single(session.WornCosmetics).Hash);
        Assert.Empty(session.Pets);
        Assert.True(Table.CanWear(8, 0x12345678));
    }

    [Fact]
    public void Picking_a_pet_replaces_the_old_one_and_a_skin_is_drawn_at_once()
    {
        var (session, _) = Enter([new(18, KiwiHash)]);
        uint kiwi = Assert.Single(session.Pets).Id;

        var picked = session.Handle(Pick(18, 6216), 1);

        Assert.Equal(InstanceShopPoe2.WornId, Id(picked[0]));
        Assert.Contains(InstanceProtocolPoe2.RemoveObject(kiwi), picked);
        Assert.Equal(Otter.Type, Assert.Single(session.Pets).Type);

        // A skin: the look again with it, no pet touched.
        var skin = session.Handle(Pick(1, 11), 2);
        Assert.Contains(Looks(skin.Single(IsLook)), l => l.Slot == 0 && l.SkinHash == MaceSkin);
        Assert.DoesNotContain(skin, m => Id(m) is 0x2f7 or 0x2fa);

        // Taken off: the club's own art again; emptied the pet slot removes the otter.
        var off = session.Handle(Pick(1, 0), 3);
        Assert.Contains(Looks(off.Single(IsLook)), l => l.Slot == 0 && l.SkinHash == 0 && l.Skin == 52869);
        uint otter = session.Pets[0].Id;
        Assert.Contains(InstanceProtocolPoe2.RemoveObject(otter), session.Handle(Pick(18, 0), 4));
        Assert.Empty(session.Pets);
    }

    [Theory]
    [InlineData((byte)1, 11u, MaceSkin)]     // a weapon skin
    [InlineData((byte)2, 12u, Flames)]       // a weapon effect
    [InlineData((byte)10, 13u, Wings)]       // a back attachment
    public void Taking_the_last_cosmetic_off_sends_the_items_own_look_again(byte slot, uint record, uint hash)
    {
        // Live 2026-12-25: with nothing else worn, only the empty worn table went out and the model kept the skin.
        var (session, _) = Enter([]);
        Assert.Contains(Looks(session.Handle(Pick(slot, record), 1).Single(IsLook)), l => l.SkinHash == hash || l.EffectHash == hash);

        var off = session.Handle(Pick(slot, 0), 2);

        Assert.Equal(InstanceShopPoe2.WornId, Id(off[0]));
        var looks = Looks(off.Single(IsLook));
        Assert.Contains(((byte)0, (ushort)52869, 0u, (ushort)0, 0u, (ushort)52869), looks);
        Assert.All(looks, l => Assert.Equal((0u, 0u), (l.SkinHash, l.EffectHash)));
        if (slot == 10) Assert.Contains(looks, l => l.Slot == 7 && l.Art == 0);
        // Nothing changed: no look again.
        Assert.DoesNotContain(session.Handle(Pick(slot, 0), 3), IsLook);
    }

    [Fact]
    public void One_skin_after_another_shows_the_last_and_then_the_items_own()
    {
        var (session, _) = Enter([]);
        session.Handle(Pick(1, 11), 1);
        session.Handle(Pick(2, 12), 2);
        var one = Looks(session.Handle(Pick(1, 0), 3).Single(IsLook)).Single(l => l.Slot == 0);
        Assert.Equal((0u, Flames), (one.SkinHash, one.EffectHash));     // the other one stays
        var none = Looks(session.Handle(Pick(2, 0), 4).Single(IsLook)).Single(l => l.Slot == 0);
        Assert.Equal((0u, 0u, (ushort)52869), (none.SkinHash, none.EffectHash, none.Art));
    }

    [Fact]
    public void A_cosmetic_still_in_poe1s_shape_is_greyed_and_not_worn_or_drawn()
    {
        var dressed = Table.Dress([Cuirass], [(9, OldArmour)]);
        Assert.Equal([Cuirass], dressed);

        var (session, entered) = Enter([new(9, OldArmour)]);     // worn before the server knew
        Assert.DoesNotContain(entered, m => Id(m) == InstanceShopPoe2.WornId);
        var picked = session.Handle(Pick(9, 18), 1);
        Assert.Equal(InstanceShopPoe2.Worn([], []), Assert.Single(picked));

        // Its owned record carries the client's "not supported in this game version" bits; the others none.
        var lists = session.Handle(new LoginWriter().U16(InstanceShopPoe2.ListsRequestId).U8(0).U8(1).ToArray(), 2);
        var owned = lists.First(m => Id(m) == InstanceShopPoe2.OwnedId);
        Assert.Equal(InstanceMicrotransactions.NotSupported, FlagsOf(owned, OldArmour));
        Assert.Equal(0, FlagsOf(owned, MaceSkin));
    }

    // The flags byte in front of a record's MtxTypes HASH32.
    static byte FlagsOf(byte[] m, uint hash)
    {
        var key = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(key, hash);
        return m[m.AsSpan().IndexOf(key) - 1];
    }

    [Fact]
    public void Taking_an_attachment_off_empties_its_slot_and_its_stat()
    {
        var (session, _) = Enter([new(10, Wings)]);

        var off = session.Handle(Pick(10, 0), 1);

        Assert.Contains(Looks(off.Single(IsLook)), l => l.Slot == 7 && l.Art == 0);
        Assert.Contains(off, m => Id(m) == InstanceCombatPoe2.StatsUpdateId);
    }

    [Fact]
    public void Taking_one_of_two_attachments_off_empties_only_its_own_slot()
    {
        foreach (var (off, emptied, kept, hash) in new[] { ((byte)10, (byte)7, (byte)20, Horns), ((byte)8, (byte)20, (byte)7, Wings) })
        {
            IReadOnlyList<SavedCosmeticPoe2> saved = [];
            var (session, _) = Enter([new(10, Wings), new(8, Horns)], onWorn: w => saved = w);
            var looks = Looks(session.Handle(Pick(off, 0), 1).Single(IsLook));
            Assert.Equal(0, Assert.Single(looks, l => l.Slot == emptied).Art);
            Assert.Equal(hash, Assert.Single(looks, l => l.Slot == kept).SkinHash);
            Assert.Equal(hash, Assert.Single(saved, w => w.Hash != 0).Hash);
            var again = Looks(Enter(saved).Entered.Last(IsLook));
            Assert.Equal(hash, Assert.Single(again, l => l.Slot == kept).SkinHash);
            Assert.DoesNotContain(again, l => l.Slot == emptied && l.Art != 0);
        }
    }

    // The value of a stat (key 5001) in the last stats update that names it.
    static int? Glow(IEnumerable<byte[]> sent)
    {
        int? value = null;
        foreach (var m in sent.Where(m => Id(m) == InstanceCombatPoe2.StatsUpdateId))
            for (int i = 2; i + 2 < m.Length; i++) if (m[i] == 0x93 && m[i + 1] == 0x89) value = m[i + 2];
        return value;
    }

    [Fact]
    public void A_stat_two_attachments_give_follows_the_ones_still_worn()
    {
        var table = new Poe2CosmeticLooks([HelmetAttachment, BackAttachment], [new(Wings, 0x0d04, 0, [7], [(5001, 1)]), new(Horns, 0x0e05, 0, [5], [(5001, 2)])]);
        foreach (var (first, left, second) in new[] { ((byte)10, 2, (byte)8), ((byte)8, 1, (byte)10) })
        {
            var (session, entered) = Enter([new(10, Wings), new(8, Horns)], table: table);
            Assert.Equal(3, Glow(entered));
            Assert.Equal(left, Glow(session.Handle(Pick(first, 0), 1)));
            Assert.Equal(0, Glow(session.Handle(Pick(second, 0), 2)));
        }
    }

    [Fact]
    public void Without_the_table_the_choice_stays_saved_and_is_drawn_again_with_it()
    {
        SavedCosmeticPoe2[] worn = [new(1, MaceSkin), new(10, Wings), new(18, OtterHash)];
        int saves = 0;
        var (session, plain) = Enter(worn, draw: false, onWorn: _ => saves++);
        var told = plain.Single(m => Id(m) == InstanceShopPoe2.WornId);
        var changed = session.Handle(Convert.FromHexString($"002A0000000003{session.Weapon1.Single().Id:X8}000000"), 1);     // the club taken up
        Assert.Empty(session.Weapon1);
        Assert.Equal(0, saves);
        Assert.DoesNotContain(changed.Where(IsLook), m => Looks(m).Any(l => l.SkinHash != 0));
        Assert.Empty(session.Pets);
        var (again, drawn) = Enter(worn);
        Assert.Equal(told, drawn.Single(m => Id(m) == InstanceShopPoe2.WornId));                  // the client is told of the same choice in both
        var looks = Looks(drawn.Last(IsLook));
        Assert.Contains(looks, l => l.Slot == 0 && l.SkinHash == MaceSkin);
        Assert.Contains(looks, l => l.Slot == 7 && l.SkinHash == Wings);
        Assert.Equal(Otter.Type, Assert.Single(again.Pets).Type);
    }

    static byte[] WalkEast(int by)
    {
        var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
        InstanceProtocol.CompactInt(w, by); InstanceProtocol.CompactInt(w, 0);
        InstanceProtocol.CompactInt(w, 0); InstanceProtocol.CompactInt(w, 0);
        return w.U8(0).ToArray();
    }

    static bool IsMoveOf(byte[] m, uint id) => Id(m) is InstanceMovementPoe2.DirectionMoveEchoId or InstanceMovementPoe2.TeleportId
        && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id;

    [Fact]
    public void Two_players_pets_of_one_kind_have_each_their_own_owner_and_follow_only_it()
    {
        const uint One = 0x1000, Two = 0x2000;
        var (a, enteredA) = Enter([new(18, KiwiHash)], playerId: One);
        var (b, enteredB) = Enter([new(18, KiwiHash)], playerId: Two);
        foreach (var (s, entered, owner) in new[] { (a, enteredA, One), (b, enteredB, Two) })
        {
            uint id = Assert.Single(s.Pets).Id;
            Assert.Equal(owner, s.PlayerId);
            Assert.Contains(entered, m => m.SequenceEqual(InstanceProtocolPoe2.CreateObject(id, InstanceEntities.ObjectTypeHash(Kiwi.Type),
                new PetObjectPoe2(200 + InstanceSessionPoe2.PetDistance, 200 + InstanceSessionPoe2.PetDistance / 2, owner, Kiwi.Components, SharedStates: []).Blob())));
        }
        a.Handle(WalkEast(180), 1);
        b.Tick(1);
        int movesA = 0, movesB = 0;
        for (double t = 1; t < 4; t += 1 / 30.0)
        {
            movesA += a.Tick(t).Count(m => IsMoveOf(m, a.Pets[0].Id));
            movesB += b.Tick(t).Count(m => IsMoveOf(m, b.Pets[0].Id));
        }
        Assert.True(movesA > 0);
        Assert.Equal(0, movesB);
        Assert.Equal((200, 200), b.Walk.Cell(4));
    }

    // The frame in which a pet left behind by one twice as fast is first put beside its owner.
    static double FirstTeleport()
    {
        var (session, _) = Enter([new(18, KiwiHash)], walkSpeed: 2 * DirectionWalk.DefaultSpeed);
        uint pet = session.Pets[0].Id;
        session.Handle(WalkEast(180), 10);
        for (int i = 0; i < 200; i++)
            if (session.Tick(10 + i / 30.0).Any(m => IsMoveOf(m, pet) && Id(m) == InstanceMovementPoe2.TeleportId)) return 10 + i / 30.0;
        throw new InvalidOperationException("never put beside its owner");
    }

    [Fact]
    public void A_pet_replaced_right_before_its_catch_up_is_gone_and_only_the_new_one_moves()
    {
        double due = FirstTeleport();
        var (session, _) = Enter([new(18, KiwiHash)], walkSpeed: 2 * DirectionWalk.DefaultSpeed);
        uint old = session.Pets[0].Id;
        session.Handle(WalkEast(180), 10);
        double t = 10;
        for (int i = 0; 10 + i / 30.0 < due - 1e-9; i++) session.Tick(t = 10 + i / 30.0);
        var picked = session.Handle(Pick(18, 6216), t + 0.001);
        Assert.Single(picked, m => m.SequenceEqual(InstanceProtocolPoe2.RemoveObject(old)));
        var (id, _, type) = Assert.Single(session.Pets);
        Assert.Equal(Otter.Type, type);
        Assert.NotEqual(old, id);
        Assert.Single(picked, m => Id(m) == 0x2f7 && m.Length > 17 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == id);
        var later = new List<byte[]>();
        for (int i = 0; i < 120; i++) later.AddRange(session.Tick(due + i / 30.0));
        Assert.DoesNotContain(later, m => IsMoveOf(m, old));
        Assert.DoesNotContain(later, m => m.SequenceEqual(InstanceProtocolPoe2.RemoveObject(old)));
        Assert.Contains(later, m => IsMoveOf(m, id));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    public void A_pet_is_put_beside_its_owner_once_whether_the_time_comes_in_one_step_or_in_many(int steps)
    {
        double due = FirstTeleport();
        var (session, _) = Enter([new(18, KiwiHash)], walkSpeed: 2 * DirectionWalk.DefaultSpeed);
        uint pet = session.Pets[0].Id;
        session.Handle(WalkEast(180), 10);
        for (int i = 0; 10 + i / 30.0 < due - 1e-9; i++) Assert.DoesNotContain(session.Tick(10 + i / 30.0), m => Id(m) == InstanceMovementPoe2.TeleportId);
        var sent = new List<(double T, int Owner, byte[] M)>();
        double from = due - 1 / 30.0;
        for (int k = 1; k <= steps; k++) { double t = from + 0.5 * k / steps; int x = session.Walk.Cell(t).X; sent.AddRange(session.Tick(t).Select(m => (t, x, m))); }
        var (at, owner, put) = Assert.Single(sent, s => IsMoveOf(s.M, pet) && Id(s.M) == InstanceMovementPoe2.TeleportId);
        Assert.InRange((int)BinaryPrimitives.ReadUInt32BigEndian(put.AsSpan(13)) - owner, InstanceSessionPoe2.PetDistance - 1, InstanceSessionPoe2.PetDistance + 1);
        Assert.InRange(at, due - 0.034, steps == 1 ? from + 0.5 + 1e-9 : due + 0.034);
        // The owner stands still: it walks up at most, and is not put there again.
        session.Handle(WalkEast(0), from + 0.51);
        var rest = new List<byte[]>();
        for (int i = 1; i < 120; i++) rest.AddRange(session.Tick(from + 0.51 + i / 30.0));
        Assert.DoesNotContain(rest, m => Id(m) == InstanceMovementPoe2.TeleportId);
    }

    [Fact]
    public void Effect_only_footprints_weapon_skin_effects_and_item_class_restrictions_dress_properly()
    {
        var shieldSkin = new Poe2CosmeticLooks.Look(0xaaaa1111, 0x0555, 0, [1], [], ItemClasses: [27]);
        var dualWeaponSkin = new Poe2CosmeticLooks.Look(0xaaaa2222, 0x0666, 0x0777, [1], [], ItemClasses: [13]);
        var tendrilSteps = new Poe2CosmeticLooks.Look(0xaaaa3333, 0, 0x0888, [10], []);
        var table = new Poe2CosmeticLooks([WeaponSkin, WeaponEffect, Footprints], [
            shieldSkin, dualWeaponSkin, tendrilSteps, new(Flames, 0, 0x0c03, [2], []),
        ]);

        // Shield skin does not apply to a Mace (Type 13), while dualWeaponSkin applies both Visual and built-in Effect.
        var wrongWeapon = table.Dress([Mace], [(1, shieldSkin.Hash)]);
        Assert.Equal([Mace], wrongWeapon);

        var dual = table.Dress([Mace], [(1, dualWeaponSkin.Hash), (13, tendrilSteps.Hash)]);
        Assert.Equal(Mace with { SkinVisual = 0x0666, SkinHash = dualWeaponSkin.Hash, EffectVisual = 0x0777, EffectHash = dualWeaponSkin.Hash },
            dual.Single(v => v.Slot == 0));
        // Effect-only footprint (VisualIdentity = 0, EffectVisual = 0x0888) gets visual slot 19 and serializes as 21 bytes.
        var fp = dual.Single(v => v.Slot == 19);
        Assert.Equal(((ushort)0, (ushort)0x0888, tendrilSteps.Hash), (fp.VisualIdentity, fp.EffectVisual, fp.EffectHash));
        Assert.Equal(new HashSet<byte> { 19 }, table.CosmeticSlotsFilled([(13, tendrilSteps.Hash)]));
        var w = new BlobWriter();
        CharacterPreviewPoe2.Record(w, fp);
        Assert.Equal(21, w.ToArray().Length);
        Assert.Equal("01" + "00000000000000" + "8808" + "3333AAAA" + "00" + "FF" + "0000" + "000000", Convert.ToHexString(w.ToArray()));

        // A dedicated Weapon Effect in slot 2 overrides the weapon skin's built-in Effect while keeping SkinVisual.
        var overridden = table.Dress([Mace], [(2, Flames), (1, dualWeaponSkin.Hash)]);
        Assert.Equal(Mace with { SkinVisual = 0x0666, SkinHash = dualWeaponSkin.Hash, EffectVisual = 0x0c03, EffectHash = Flames },
            overridden.Single(v => v.Slot == 0));
    }

    [Fact]
    public void Border_frames_and_portraits_appear_on_spawn_live_pick_and_character_select()
    {
        var portraitSlot = new Poe2CosmeticLooks.Slot(16, "Portrait", null, 13, false);
        var frameSlot = new Poe2CosmeticLooks.Slot(17, "Social Frame", null, 14, false);
        const uint FrameA = 0x10101010, FrameB = 0x20202020, BrokenFrame = 0x30303030, PortraitA = 0x40404040;
        var table = new Poe2CosmeticLooks([portraitSlot, frameSlot], [
            new(FrameA, 0, 0, [], [], SocialFrame: 376, Slots: [17]),
            new(FrameB, 0, 0, [], [], SocialFrame: 30, Slots: [17]),
            new(BrokenFrame, 0, 0, [], [], Unsupported: true, SocialFrame: 269, Slots: [17]),
            new(PortraitA, 0, 0, [], [], Portrait: 4, Slots: [16]),
        ]);
        var shop = new Poe2Microtransactions([
            new("ZodiacDragonFrame", 10, FrameA, "Zodiac Dragon Portrait Frame"),
            new("", 11, FrameB, "Tencent Grading Frame 1"),
            new("JingweiFrame", 12, BrokenFrame, "Jingwei Portrait Frame"),
            new("TencentDeadeyePortrait", 13, PortraitA, "Deadeye Portrait"),
        ]);

        var player = new PlayerObjectPoe2(200, 200, 58, Name: "Exile", ClassRow: 6);
        var session = new InstanceSessionPoe2(player, walkSpeed: 10) { SendEquipmentLook = true };
        session.SetUpShop(0, [FrameA, FrameB, BrokenFrame, PortraitA], shop, null);
        session.SetUpCosmetics([new(17, FrameA), new(16, PortraitA)], null);
        session.CosmeticSlotRules = table;
        session.CosmeticLooks = table;

        // Initial spawn blob already carries SocialFrame 376 and Portrait 4 at [Player + 0x208/+0x20a].
        var entered = session.Handle(AreaGenerated, 0);
        var create = entered.Single(m => Id(m) == InstanceProtocolPoe2.CreateObjectId
            && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == session.PlayerId);
        // CreateObject header (17 bytes + compact blob length: 2 bytes for >= 128) + PlayerOffset + name ("Exile": 4 + 10) + class (1) + exp (4) + 8 bytes.
        int blobStart = create[17] < 0x80 ? 18 : 19;
        int off = blobStart + PlayerObjectPoe2.PlayerOffset + 4 + 10 + 1 + 4 + 8;
        Assert.Equal(376, BinaryPrimitives.ReadUInt16LittleEndian(create.AsSpan(off)));
        Assert.Equal(4, BinaryPrimitives.ReadUInt16LittleEndian(create.AsSpan(off + 2)));

        // Live swap to Tencent Grading Frame 1 (empty shop id!) sends S->C 0x2f9 PlayerAppearance with frame 30.
        var swapped = session.Handle(Pick(17, 12), 1);
        Assert.Contains(swapped, m => m.SequenceEqual(InstanceProgressionPoe2.PlayerAppearance(session.PlayerId, 30, null)));

        // Broken Tencent animated frame (269) is marked NotSupported and refused.
        var lists = session.Handle(new LoginWriter().U16(InstanceShopPoe2.ListsRequestId).U8(0).U8(1).ToArray(), 2);
        Assert.Equal(InstanceMicrotransactions.NotSupported, FlagsOf(lists.First(m => Id(m) == InstanceShopPoe2.OwnedId), BrokenFrame));
        Assert.DoesNotContain(session.Handle(Pick(17, 13), 3), m => Id(m) == InstanceProgressionPoe2.ComponentUpdateId && m[14] == InstanceProgressionPoe2.PlayerComponent);

        // Unequipping Portrait sends S->C 0x2f9 clearing portrait to 0.
        var clearedPortrait = session.Handle(Pick(16, 0), 4);
        Assert.Contains(clearedPortrait, m => m.SequenceEqual(InstanceProgressionPoe2.PlayerAppearance(session.PlayerId, null, 0)));

        // Character Select preview helper exposes frame & portrait, respecting Unsupported and Enabled.
        Assert.Equal(((ushort)376, (ushort)4), Poe2CosmeticLooks.PreviewFrameAndPortrait([new(17, FrameA), new(16, PortraitA)], table));
        Assert.Equal(((ushort)0, (ushort)0), Poe2CosmeticLooks.PreviewFrameAndPortrait([new(17, BrokenFrame)], table));

        // Login 0x15 CharacterListPoe2 writes SocialFrame to U44 and Portrait to U46.
        var accounts = new AccountService(new GameServer.Storage.JsonAccountStore());
        var account = accounts.Register("FrameAccount", "pw1234").Value!;
        accounts.CreateCharacter(account.Id, "FrameHero", CharacterClass.Witch);
        accounts.SetCosmetics("FrameHero", [new(17, FrameA), new(16, PortraitA)]);
        var login = new LoginServerSession(accounts)
        {
            SteamAccount = account.Name,
            Poe2FrameAndPortrait = c => Poe2CosmeticLooks.PreviewFrameAndPortrait(c.Poe2Cosmetics, table),
        };
        login.Handle(new TokenLoginPoe2(0x40, new byte[32], new byte[32], 0, [1]));
        var list = Assert.IsType<CharacterListPoe2>(Assert.Single(login.Handle(new U32Message(0x18, 0))));
        var entry = Assert.Single(list.Entries);
        Assert.Equal((ushort)376, entry.U44);
        Assert.Equal((ushort)4, entry.U46);
    }

    [Fact]
    public void Portals_apply_equipped_and_random_variations_and_keep_them_for_the_portal_back()
    {
        var portalSlot = new Poe2CosmeticLooks.Slot(20, "Portal", null, 16, false);
        const uint PortalA = 0x50101010, PortalB = 0x50202020, BrokenPortal = 0x50303030;
        const string AoA = "Metadata/Effects/Microtransactions/Town_Portals/ArbiterAshPortal/ArbiterAshPortal.ao";
        const string AoB = "Metadata/Effects/Microtransactions/Town_Portals/MasqueradePortal/MasqueradePortal.ao";
        var table = new Poe2CosmeticLooks([portalSlot], [
            new(PortalA, 0, 0, [], [], Portal: 261, Slots: [20], PortalAo: AoA),
            new(PortalB, 0, 0, [], [], Portal: 203, Slots: [20], PortalAo: AoB),
            new(BrokenPortal, 0, 0, [], [], Unsupported: true, Portal: 54, Slots: [20]),
        ]);
        var shop = new Poe2Microtransactions([
            new("", 10, PortalA, "Arbiter of Ash Portal Effect"),
            new("", 11, PortalB, "Azure Shardbound Portal Effect"),
            new("ApocalypsePortal", 12, BrokenPortal, "Apocalypse Portal Effect"),
        ]);

        string who = "CosmeticPortal" + Guid.NewGuid();
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 100), walkSpeed: 10,
            area: Poe2Areas.ById("G1_2"), random: new Random(7))
        {
            TownPortalOn = true, TownPortalCast = false, PortalCharacter = who, PortalInstance = 9,
            CosmeticSlotRules = table, CosmeticLooks = table,
        };
        session.SetUpShop(0, [PortalA, PortalB, BrokenPortal], shop, null);
        session.SetUpCosmetics([new(20, PortalA)], null);
        session.Handle(AreaGenerated, 0);

        // Open portal with explicit PortalA (variation 261): CreateObject already carries AoA in Animated on frame 0
        // (no default portal2.ao flash), 0xb2 carries variation 261, and Open stores both variation and model.
        session.Handle(Convert.FromHexString("00D000"), 1);
        var sent = new List<byte[]>();
        for (double t = 1; t <= 1.2; t += 0.033) sent.AddRange(session.Tick(t));
        uint portalId = session.TownPortal!.Value.Id;
        ushort camp = Poe2Areas.ById("G1_town")!.Hash;
        var expectedCreateA = InstanceProtocolPoe2.CreateObject(portalId, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
            new PortalObjectPoe2(203, 200, PortalObjectPoe2.PlayerPortal, (float)(7 * Math.PI / 4), Look: PortalObjectPoe2.Opening, Model: AoA).Blob());
        Assert.Contains(sent, m => m.SequenceEqual(expectedCreateA));
        Assert.Contains(sent, m => m.SequenceEqual(TownPortalPoe2.List([new(portalId, camp, who, Variation: 261, Style: 0)])));
        Assert.Equal((ushort)261, Poe2TownPortals.Of(who)!.Variation);
        Assert.Equal(AoA, Poe2TownPortals.Of(who)!.Model);

        // Switching portal cosmetic live immediately teleports off-screen, closes & removes the old portal (without
        // spawning the new one on top of fading @orphan particles), then spawns the fresh portal carrying AoB after
        // PortalSwapFadeSeconds with 0xb2 on the next tick.
        var switched = session.Handle(Pick(20, 12), 2);
        Assert.Null(session.TownPortal);
        Assert.Contains(switched, m => m.SequenceEqual(InstanceMovementPoe2.Teleport(portalId, 0, 0)));
        Assert.Contains(switched, m => m.SequenceEqual(TownPortalPoe2.List([new(portalId, 0)])));
        Assert.Contains(switched, m => m.SequenceEqual(InstanceProtocolPoe2.RemoveObject(portalId)));
        Assert.DoesNotContain(switched, m => Id(m) == InstanceProtocolPoe2.CreateObjectId);
        Assert.Equal((ushort)203, Poe2TownPortals.Of(who)!.Variation);
        Assert.Equal(AoB, Poe2TownPortals.Of(who)!.Model);

        // Before the fade delay elapses, no portal is spawned yet; once elapsed, the new portal spawns with AoB on frame 0.
        var beforeDue = new List<byte[]>();
        for (double t = 1.25; t < 1.2 + InstanceSessionPoe2.PortalSwapFadeSeconds - 0.05; t += 0.1) beforeDue.AddRange(session.Tick(t));
        Assert.DoesNotContain(beforeDue, m => Id(m) == InstanceProtocolPoe2.CreateObjectId);
        var afterSwap = new List<byte[]>();
        for (double t = 1.2 + InstanceSessionPoe2.PortalSwapFadeSeconds; t <= 1.4 + InstanceSessionPoe2.PortalSwapFadeSeconds; t += 0.033)
            afterSwap.AddRange(session.Tick(t));
        uint nextPortalId = session.TownPortal!.Value.Id;
        Assert.NotEqual(portalId, nextPortalId);
        var expectedCreateB = InstanceProtocolPoe2.CreateObject(nextPortalId, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
            new PortalObjectPoe2(203, 200, PortalObjectPoe2.PlayerPortal, (float)(7 * Math.PI / 4), Look: PortalObjectPoe2.Opening, Model: AoB).Blob());
        Assert.Contains(afterSwap, m => m.SequenceEqual(expectedCreateB));
        Assert.Contains(afterSwap, m => m.SequenceEqual(TownPortalPoe2.List([new(nextPortalId, camp, who, Variation: 203, Style: 0)])));

        // Town return portal also spawns with AoB directly in Animated on entry (zero default-portal flash in town).
        var townSession = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 100), walkSpeed: 10,
            area: Poe2Areas.ById("G1_town"), random: new Random(7))
        {
            TownPortalOn = true, PortalCharacter = who, PortalInstance = 10, TownPortalSpot = (280, 250, 0.5f),
            CosmeticSlotRules = table, CosmeticLooks = table,
        };
        townSession.Handle(AreaGenerated, 0);
        var townEntered = new List<byte[]>();
        for (double t = 0; t <= 0.2; t += 0.033) townEntered.AddRange(townSession.Tick(t));
        uint backId = townSession.TownPortal!.Value.Id;
        var expectedBack = InstanceProtocolPoe2.CreateObject(backId, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
            new PortalObjectPoe2(280, 250, PortalObjectPoe2.TownPortal, 0.5f, Look: PortalObjectPoe2.Standing, Model: AoB).Blob());
        Assert.Contains(townEntered, m => m.SequenceEqual(expectedBack));

        // Random Portal mode 1 picks only from supported owned portals (261 or 203, never unported 54) and stays sticky.
        var pickedRandom = new LoginWriter().U16(InstanceShopPoe2.PickCosmeticId).U8(0).U8(20).U32(0).U8(Poe2CosmeticLooks.RandomPortalOne).ToArray();
        session.Handle(pickedRandom, 3);
        ushort v1 = table.PortalVariation([(20, 0, Poe2CosmeticLooks.RandomPortalOne)], [PortalA, PortalB, BrokenPortal], new Random(1));
        Assert.True(v1 is 261 or 203);
        ushort v2 = table.PortalVariation([(20, 0, Poe2CosmeticLooks.RandomPortalOne)], [PortalA, PortalB, BrokenPortal], new Random(99), stickyRandom: v1);
        Assert.Equal(v1, v2);
        Assert.Null(table.PortalAo(54));
        Poe2TownPortals.Close(who);
    }

    [Fact]
    public void Class_restricted_armors_are_greyed_on_wrong_class_and_drawn_on_matching_class()
    {
        const uint ChangeBody = 0x60101010;
        var table = new Poe2CosmeticLooks([BodySkin], [
            new(ChangeBody, 0x0999, 0, [6], [], Slots: [9], Characters: [1, 2, 7, 8]),   // female classes only
        ]);
        var shop = new Poe2Microtransactions([new("ChangeBody", 10, ChangeBody, "Chang'e Body Armour")]);

        // Warrior (class row 6): wrong class -> Unavailable (0x08, not NotSupported 0x48), refused on pick, never drawn.
        var warrior = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 58, ClassRow: 6))
        {
            CosmeticSlotRules = table, CosmeticLooks = table,
        };
        warrior.SetUpShop(0, [ChangeBody], shop, null);
        warrior.Handle(AreaGenerated, 0);
        var owned = warrior.Handle(new LoginWriter().U16(InstanceShopPoe2.ListsRequestId).U8(0).U8(1).ToArray(), 1)
            .First(m => Id(m) == InstanceShopPoe2.OwnedId);
        Assert.Equal(InstanceMicrotransactions.Unavailable, FlagsOf(owned, ChangeBody));
        Assert.Equal(InstanceShopPoe2.Worn([], []), Assert.Single(warrior.Handle(Pick(9, 11), 2)));
        Assert.Equal([Cuirass], table.Dress([Cuirass], [(9, ChangeBody)], classRow: 6));

        // Witch (class row 1): allowed -> Flags8 0, wearable and drawn.
        var witch = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 58, ClassRow: 1))
        {
            CosmeticSlotRules = table, CosmeticLooks = table,
        };
        witch.SetUpShop(0, [ChangeBody], shop, null);
        witch.Handle(AreaGenerated, 0);
        var witchOwned = witch.Handle(new LoginWriter().U16(InstanceShopPoe2.ListsRequestId).U8(0).U8(1).ToArray(), 1)
            .First(m => Id(m) == InstanceShopPoe2.OwnedId);
        Assert.Equal(0, FlagsOf(witchOwned, ChangeBody));
        witch.Handle(Pick(9, 11), 2);
        Assert.Equal(ChangeBody, Assert.Single(witch.WornCosmetics).Hash);
        Assert.Equal(ChangeBody, table.Dress([Cuirass], [(9, ChangeBody)], classRow: 1).Single().SkinHash);
    }

    [Fact]
    public void Cosmetic_stats_survive_sheet_updates_such_as_level_ups()
    {
        var (session, entered) = Enter([new(10, Wings)]);
        Assert.Equal(1, Glow(entered));

        // Trigger a raw SheetUpdate (as GainExperience does on level-up with sheet.Stats that lack cosmetic keys).
        var afterLevel = session.SheetUpdate([(Poe2CharacterStats.MaximumLife, 120)]).ToList();
        Assert.Equal(1, Glow(afterLevel));

        // Unequipping Wings still explicitly zeroes stat 5001.
        Assert.Equal(0, Glow(session.Handle(Pick(10, 0), 1)));
        Assert.Null(Glow(session.SheetUpdate([(Poe2CharacterStats.MaximumLife, 140)])));
    }

    [Fact]
    public void Unlock_all_mtx_chat_command_grants_all_supported_regional_and_global_cosmetics_only()
    {
        var frameSlot = new Poe2CosmeticLooks.Slot(17, "Social Frame", null, 14, false);
        var portalSlot = new Poe2CosmeticLooks.Slot(20, "Portal", null, 16, false);
        const uint RegionalFrame = 0x70101010, ClassicPortal = 0x70202020, NonPoe2Armor = 0x70303030, HideoutProp = 0x70404040;
        var table = new Poe2CosmeticLooks([frameSlot, portalSlot, BodySkin], [
            new(RegionalFrame, 0, 0, [], [], SocialFrame: 30, Slots: [17]),
            new(ClassicPortal, 0, 0, [], [], Portal: 56, Slots: [20], PortalAo: "Metadata/Effects/Microtransactions/Town_Portals/OriathBlackPortal/rig.ao"),
            new(NonPoe2Armor, 0x0500, 0, [6], [], Unsupported: true, Slots: [9]),
        ]);
        var shop = new Poe2Microtransactions([
            new("", 10, RegionalFrame, "Tencent Grading Frame 1"),
            new("BloodGuardPortal", 11, ClassicPortal, "Blood Guard Portal Effect"),
            new("LegacyArmor", 12, NonPoe2Armor, "Unported PoE1 Body Armour"),
            new("FancyDecoration", 13, HideoutProp, "Fancy Decoration"),
        ]);

        IReadOnlyList<uint> saved = [];
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 100));
        session.SetUpShop(500, [], shop, (_, owned) => saved = owned);
        session.CosmeticSlotRules = table;
        session.CosmeticLooks = table;
        session.Handle(AreaGenerated, 0);

        Assert.True(InstanceShopPoe2.IsUnlockAllMtxCommand("/mtx all"));
        Assert.False(InstanceShopPoe2.IsUnlockAllMtxCommand("/mtx"));
        var chat = new LoginWriter().U16(InstanceShopPoe2.ChatId).U8(0).WStr("/mtx all").U8(0).ToArray();
        var reply = session.Handle(chat, 1);

        Assert.Contains(reply, m => Id(m) == InstanceShopPoe2.OwnedId);
        Assert.Contains(reply, m => Id(m) == InstanceShopPoe2.ChatLineId);
        Assert.Equal([RegionalFrame, ClassicPortal], saved);
        Assert.DoesNotContain(NonPoe2Armor, saved);
        Assert.DoesNotContain(HideoutProp, saved);
    }

    [Theory]
    [InlineData("[DNT] Some Skin")]
    [InlineData("[DNT-UNUSED] Some Wings")]
    [InlineData("[DNT]Some Portal")]
    [InlineData("OLD VERSION - DO NOT USE")]
    [InlineData("[DO NOT USE] Some Wall")]
    public void A_placeholder_cosmetic_is_not_sold_given_or_listed(string name)
    {
        const uint Marked = 0x70505050, Real = 0x70606060;
        var looks = new Poe2CosmeticLooks([BodySkin], [new(Marked, 0x0500, 0, [6], [], Slots: [9]), new(Real, 0x0501, 0, [6], [], Slots: [9])]);
        var shop = new Poe2Microtransactions([new("Marked", 10, Marked, name), new("Real", 11, Real, "Real Body Armour")]);
        Assert.Null(shop.Find("Marked"));
        Assert.Null(shop.Find("GuildMarked"));
        Assert.Null(shop.ByHash(Marked));

        // The account owns it from before: it is not listed, and stays in the save.
        UnlockAll(shop, looks, [Marked], out var saved, out var reply);
        Assert.Equal([Marked, Real], saved.Order());
        var list = Assert.Single(reply, m => Id(m) == InstanceShopPoe2.OwnedId);
        Assert.Equal(InstanceShopPoe2.Owned([Poe2Microtransactions.Record(shop.ByHash(Real)!)], InstanceMicrotransactions.Records), list);
    }

    [Fact]
    public void Unlock_all_mtx_gives_no_placeholder_of_the_game_data()
    {
        string names = PresetWorldPoe2.Table("mtx.json"), looks = PresetWorldPoe2.Table("mtx-looks.json");
        if (!File.Exists(names) || !File.Exists(looks)) return;
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(names));
        var rows = doc.RootElement.EnumerateArray().ToDictionary(e => e.GetProperty("hash").GetUInt32(), e => e.GetProperty("name").GetString() ?? "");
        var shop = Poe2Microtransactions.Load(names);
        UnlockAll(shop, Poe2CosmeticLooks.Load(looks), [], out var saved, out _);

        Assert.True(saved.Count > 1000, $"only {saved.Count} given");
        static bool Marked(string name) => name.Contains("DNT") || name.Contains("DO NOT USE", StringComparison.OrdinalIgnoreCase) || name.Contains("UNUSED");
        Assert.DoesNotContain(saved.Select(h => rows[h]), Marked);
        Assert.DoesNotContain(shop.All.Select(m => m.Name), Marked);
        string boxes = PresetWorldPoe2.Table("mystery-boxes.json");
        if (!File.Exists(boxes)) return;
        using var boxed = System.Text.Json.JsonDocument.Parse(File.ReadAllText(boxes));
        Assert.DoesNotContain(boxed.RootElement.EnumerateArray().SelectMany(b => b.GetProperty("prizes").EnumerateArray())
            .Select(p => rows.GetValueOrDefault(p.GetProperty("hash").GetUInt32(), "")), Marked);
    }

    static void UnlockAll(Poe2Microtransactions shop, Poe2CosmeticLooks looks, uint[] owned, out IReadOnlyList<uint> saved, out IReadOnlyList<byte[]> reply)
    {
        IReadOnlyList<uint> last = [];
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(200, 200, 100));
        session.SetUpShop(500, owned, shop, (_, all) => last = all);
        session.CosmeticSlotRules = looks;
        session.CosmeticLooks = looks;
        session.Handle(AreaGenerated, 0);
        reply = session.Handle(new LoginWriter().U16(InstanceShopPoe2.ChatId).U8(0).WStr("/mtx all").U8(0).ToArray(), 1);
        saved = last;
    }
}
