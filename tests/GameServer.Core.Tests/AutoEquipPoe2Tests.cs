using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>An item picked up goes into the empty slot it fits (InstanceSessionPoe2.AutoEquip.cs), and what a new character carries.</summary>
public class AutoEquipPoe2Tests
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181");
    static byte[] Pick(uint id, ushort flags = 0x0408) => Convert.FromHexString($"01A5002000C266{flags:X4}FF08{id:X8}000000D2000000C8");
    static Poe2Items.ItemType Type(string id, uint hash, byte width, byte height, string klass, int? wieldable = null) =>
        new("Metadata/Items/" + id, (int)hash, id, hash, width, height, 1, 1, ["Base", "Mods", "Sockets"], ClassName: klass, Wieldable: wieldable);
    static readonly Poe2Items.ItemType Bow = Type("Weapons/TwoHandWeapons/Bows/FourBow1", 11, 2, 4, "Bow", 6) with { Weapon = new(6, 9, 833, 120, 500) };
    static readonly Poe2Items.ItemType Quiver = Type("Quivers/FourQuiver1", 12, 2, 3, "Quiver");
    static readonly Poe2Items.ItemType Mace = Type("Weapons/OneHandWeapons/OneHandMaces/FourOneHandMace1", 13, 2, 3, "One Hand Mace", 5) with { Weapon = new(6, 10, 690, 13, 500) };
    static readonly Poe2Items.ItemType Cuirass = Type("Armours/BodyArmours/FourBodyStr1", 14, 2, 3, "Body Armour");
    static readonly Poe2Items.ItemType Ring = Type("Rings/FourRing1", 15, 1, 1, "Ring");
    static readonly Poe2Items.ItemType Wisdom = new(Poe2Currency.ScrollOfWisdom, 2, "Scroll of Wisdom", 1351093167, 1, 1, 1, 2083, ["Base", "Usable", "Stack"], 40);
    static readonly Dictionary<string, Poe2Items.ItemType> Types = new[] { Bow, Quiver, Mace, Cuirass, Ring, Wisdom }.ToDictionary(t => t.Id);

    static InstanceSessionPoe2 Session(IEnumerable<SavedItem>? items, bool starts = false, Action<IReadOnlyList<SavedItem>>? saved = null)
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58), items: items, itemTypes: Types, startingFlasks: starts, onItems: saved);
        s.Handle(AreaGenerated, 0);
        return s;
    }

    // Lays an item down and picks it up; the messages of the pickup.
    static IReadOnlyList<byte[]> Take(InstanceSessionPoe2 s, Item item, double now, ushort flags = 0x0408)
    {
        s.LayDown(item, 210, 200);
        uint id = Assert.Single(s.GroundItems).Key;
        s.Handle(Pick(id, flags), now);
        s.Handle(InstanceCombatPoe2Tests.Release, now);
        var sent = s.Tick(now + 5);
        Assert.Empty(s.GroundItems);
        return sent;
    }

    static uint[] Worn(InstanceSessionPoe2 s) => [.. s.SaveEquipment().Select(i => i.TypeHash).Order()];

    [Fact]
    public void A_bow_and_a_quiver_go_into_the_empty_hands_and_a_mace_then_into_the_bag()
    {
        IReadOnlyList<SavedItem>? saved = null;
        var s = Session([], saved: i => saved = i);
        Assert.Contains(Take(s, Poe2Items.Create(Bow), 1), m => m[0] == 0 && m[1] == 0xde);
        Assert.Equal([Bow.Hash], Worn(s));
        Take(s, Poe2Items.Create(Quiver), 11);
        Assert.Equal([Bow.Hash, Quiver.Hash], Worn(s));
        Assert.Empty(s.MainInventory);
        Assert.Equal([Bow.Hash, Quiver.Hash], saved!.Select(i => i.TypeHash).Order());

        Take(s, Poe2Items.Create(Mace), 21);                 // the other weapon set stays empty
        Assert.Equal([Bow.Hash, Quiver.Hash], Worn(s));
        Assert.Equal(Mace.Hash, Assert.Single(s.MainInventory).Item.TypeHash);
    }

    [Fact]
    public void A_second_mace_does_not_go_into_the_off_hand()
    {
        var s = Session([]);
        Take(s, Poe2Items.Create(Mace), 1);
        Take(s, Poe2Items.Create(Mace), 11);
        Assert.Equal([Mace.Hash], Worn(s));
        Assert.Single(s.MainInventory);
    }

    [Fact]
    public void An_unidentified_item_one_too_high_and_one_without_the_option_go_into_the_bag()
    {
        var s = Session([]);
        Take(s, Poe2Items.Create(Ring) with { Rarity = ItemRarity.Magic, Identified = false }, 1);
        Take(s, Poe2Items.Create(Ring) with { RequiredLevel = 60 }, 11);
        Take(s, Poe2Items.Create(Ring), 21, flags: 0x0400);
        Assert.Empty(Worn(s));
        Assert.Equal(3, s.MainInventory.Count);
        Take(s, Poe2Items.Create(Ring), 31);
        Take(s, Poe2Items.Create(Ring), 41);                 // the second finger
        Take(s, Poe2Items.Create(Ring), 51);
        Assert.Equal([Ring.Hash, Ring.Hash], Worn(s));
        Assert.Equal(4, s.MainInventory.Count);
    }

    [Fact]
    public void A_new_character_carries_three_scrolls_of_wisdom_in_the_last_cell()
    {
        var entry = Assert.Single(Session(null, starts: true).MainInventory);
        Assert.Equal((Wisdom.Hash, 3, 11, 4), (entry.Item.TypeHash, (int)entry.Item.StackSize, (int)entry.X, (int)entry.Y));
        Assert.Empty(Session([], starts: true).MainInventory);   // one saved without them has used them
        Assert.Empty(Session(null).MainInventory);
    }
}
