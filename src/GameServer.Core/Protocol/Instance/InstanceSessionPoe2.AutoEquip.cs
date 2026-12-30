using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>The client's option "Auto-equip" (auto_equip; "Automatically equip items you pick up while the inventory panel is closed"): an item
/// picked up goes into the empty slot it fits, without a visit to the bag.</summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>The bit of a use's flags (C→S 0x1a5) that carries the option: the client reads it for every use (0x1401ddc63, 0x141bf9950).</summary>
    public const ushort AutoEquipFlag = 8;

    /// <summary>Env <c>Game_POE2_AUTO_EQUIP</c>, on unless "0": every item picked up goes into the bag.</summary>
    public static bool AutoEquips { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_AUTO_EQUIP") != "0";

    static bool WantsAutoEquip(UseSkillPoe2 use) => AutoEquips && (use.Flags & AutoEquipFlag) != 0;

    // The change of the slot (0xde), or null when the item belongs in the bag. As recorded on 2026-12-28 and 29: a bow, a quiver, a mace and a
    // shield, all normal, went into their empty slot; nine unidentified pieces whose slot was empty went into the bag. Of the weapon sets only
    // the one in use, and no weapon for the off hand: neither was recorded, nor a flask or charm for an empty place, which go into the bag.
    private byte[]? AutoEquip(Item item, Poe2Items.ItemType type)
    {
        if (!item.Identified) return null;
        bool weapon = Poe2Equipment.KindOf(type) is Poe2Equipment.Kind.OneHandWeapon or Poe2Equipment.Kind.TwoHandWeapon;
        foreach (byte row in Poe2Equipment.Rows)
        {
            if (Poe2Equipment.SetOf(row) is byte set && (set != _weaponSet || weapon && row != Poe2Equipment.MainRow(set))) continue;
            var slot = Equipment[row];
            if (slot.Items.Count > 0 || type.Width > slot.Width || type.Height > slot.Height || !CanWear(item, type, row)) continue;
            return slot.Restore(item, type.Width, type.Height, 0, 0);
        }
        return null;
    }
}
