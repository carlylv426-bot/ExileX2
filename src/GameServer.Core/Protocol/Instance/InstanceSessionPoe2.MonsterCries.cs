using GameServer.Core.Protocol.Login;
using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// A monster's cry when it goes for the player. The client does not make it by itself: it plays what S→C 0x35e names. Recorded on the official server
/// (29 Dec 2026, 1.0.1, 74 cries): it goes right before the monster's first order to attack her (26 of 49 Cave Dwellers, 19 of 29 summoned Etched
/// Beetles, by the chance of their rows, 0.5 and 0.75), and is drawn again when the first damage it takes finds it on its way to her (22 of 35 told a
/// new order in that frame). A few came later, when one had lost her and found her again: not done.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>S→C 0x35e (1.0.1's wire 0x38f, 10 bytes as recorded, by length; reader 0x1425660f0, case 0x1425213ae): u8 route, u16 the row of MonsterAggroAudio,
    /// i8 which of its spoken lines, u32 the monster. The Actor (vtable +0x370, 0x1418dbe00) plays the row's sound at a negative one and throws at one
    /// the row does not have.</summary>
    public const ushort MonsterCryId = 0x35e;

    public static byte[] MonsterCry(uint monster, ushort row, sbyte line = -1) =>
        new LoginWriter().U16(MonsterCryId).U8(0).U16(row).U8((byte)line).U32(monster).ToArray();

    /// <summary>Env <c>Game_POE2_MONSTER_CRIES</c>, on unless "0": monsters are heard when they go for the player.</summary>
    public static bool MonsterCriesEnabled { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_MONSTER_CRIES") != "0";

    public Poe2MonsterCries MonsterCries { get; set; } = Poe2MonsterCries.Default;

    // Its own, so that the fight's draws stay as they are.
    internal Random CryRandom { get; set; } = new();

    // Who went for her already, and who was hurt already.
    private readonly HashSet<int> _wentForHer = [], _hurtOnce = [];

    // It turns on her: the first time, and again once it had let her go.
    private byte[]? CriesAsItGoes(int i) => _wentForHer.Add(i) ? DrawCry(i) : null;

    // Its first damage, while it comes at her: neither in a swing nor stunned by the hit.
    private byte[]? CriesAsItIsHurt(int i, double now) =>
        _hurtOnce.Add(i) && _wentForHer.Contains(i) && _monsterStates[i] is { Aggro: true, Hit: null } s && now >= s.FreeAt && !MonsterStunned(i, now) ? DrawCry(i) : null;

    private byte[]? DrawCry(int i)
    {
        if (!MonsterCriesEnabled || MonsterCries.Of(_monsters[i].VarietyId) is not { } cry || CryRandom.NextDouble() >= cry.Chance) return null;
        bool speaks = cry.Lines > 0 && CryRandom.NextDouble() < cry.LineShare;
        return MonsterCry(MonsterId(i), cry.Row, speaks ? (sbyte)CryRandom.Next(Math.Min(cry.Lines, sbyte.MaxValue + 1)) : (sbyte)-1);
    }

    private void ForgetCries(int i) { _wentForHer.Remove(i); _hurtOnce.Remove(i); }
}
