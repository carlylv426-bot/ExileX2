using GameServer.Core.Protocol.Login;

namespace GameServer.Core.Protocol.Instance;

/// <summary>What the client is told when an item was used, by which it plays the item's sound.</summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>
    /// S→C 0x297 (1.0.1's wire 0x2b7, 19 bytes): an item was used. u8 route, u32 the item type's hash, u32, u32, u32 a ClientStrings row's hash
    /// (0: the use went through). The client's listeners (0x1411c6140, 0x14117e270) look the type up and play its SoundEffect
    /// (BaseItemTypes: UseFlask, Scroll, UseOrb, UpgradeToMagicOrbUse ...); with an error they show its text. No listener reads the
    /// two in the middle; what the official server puts there is not known, 0 here.
    /// The official server sent one for every use recorded on 2026-12-28 and 29: 236 flasks, 61 currencies and scrolls, 6 items used from
    /// the bag; before the inventory's change. Three flask uses without a change had none.
    /// </summary>
    public const ushort ItemUsedId = 0x297;

    public static byte[] ItemUsed(uint typeHash) => new LoginWriter().U16(ItemUsedId).U8(0).U32(typeHash).U32(0).U32(0).U32(0).ToArray();

    /// <summary>Env <c>Game_POE2_ITEM_USED</c>, on unless "0": a used flask, currency or scroll is heard.</summary>
    public static bool TellsItemUsed { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_ITEM_USED") != "0";

    // The answer to a use, with the message when it did anything. The type is asked for before, for the item may be gone after.
    private static IReadOnlyList<byte[]> Used(uint? type, Func<IReadOnlyList<byte[]>> use)
    {
        var answer = use();
        return TellsItemUsed && type is uint hash && answer.Count > 0 ? [ItemUsed(hash), .. answer] : answer;
    }
}
