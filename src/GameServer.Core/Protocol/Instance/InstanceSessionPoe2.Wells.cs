using GameServer.Core.Protocol.Login;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The healing well (PORTING-POE2.md, "The healing well"): Metadata/MiscellaneousObjects/HealingWell, in the camp at
/// (349, 237). A click sends the interact action on it (C→S 0x1a5, skill 0x2000c266 with the target option, live in
/// gateway-ring.log 2026-11-30: <c>01A5 00 2000C266 0402 FF 08 0000100B 0000015D 000000ED</c>; unanswered, the client
/// sent it again at every click). As for an NPC or the stash, the server answers with the action (S→C 0x1c8), walks the
/// player up and then uses the well.
/// <para>What a use does is ClientStrings 7528 TutorialHealingWellDescription (build 26744644): "Wells are used to
/// replenish your Life, Mana, and refill your equipped Flasks". The equipped flasks are the flask bar (Inventories row
/// 11), charms included: their description (889 ItemDescriptionFlaskUtility1) says "Refill at Wells" as the flasks' (888)
/// does. So life and mana go to their maximums (S→C 0x1cf per pool that moved) and each flask and charm to its most
/// charges with its mods (S→C 0xde per item that moved). Energy shield is not named and is left alone.</para>
/// <para>What is seen and heard of a use comes from the server, at every click, also when nothing is missing (the official server,
/// 28 and 29 December 2026: 15 of 15 clicks, 7 of them with life and flasks full): on the player the effect pack HealingWellHealEffect
/// (0x2ff, <see cref="HealEffect"/>), after the flasks' changes the well it comes from (0x2fe, <see cref="HealSource"/>), and an object with
/// Well_UseAudio.ao at the player's cell.</para>
/// <para>The well's look is the client's own: HealingWell.ot defines its "active" state in its client section
/// (<c>define_state</c>, not <c>define_shared_state</c>; the .ot parser 0x141e04520 passes shared = 0 for it to
/// 0x141e061f0), so the server has no StateMachine value to send (the type's server StateMachine is empty and the
/// creation blob carries no state), and HealingWell.ot's own scripts do not set it either.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether a town keeps the life, mana, energy shield and flasks full every tick (env
    /// Game_POE2_TOWN_REFILL=1), the Gateway's behaviour before the well was usable. Off by default: the client data
    /// names the well as what refills them (<see cref="UseHealingWell"/>).</summary>
    public static bool TownRefillDefault { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_TOWN_REFILL") == "1";

    /// <summary>This session's switch (<see cref="TownRefillDefault"/>).</summary>
    public bool TownRefill { get; set; } = TownRefillDefault;

    /// <summary>MiscEffectPacks HealingWellHealEffect (row 829, recoverChannel_lifemana.epk, 1 s).</summary>
    public const ushort HealingWellPack = 829;

    /// <summary>The variable of the player the effect's other end is read from: the well. Only its hash is in the client.</summary>
    public const uint HealingWellVariable = 0x641a80d4;

    /// <summary>The sound of the use.</summary>
    public const string WellUseAudio = "Metadata/Effects/Environment/Wells/Well_UseAudio.ao";

    /// <summary>S→C 0x2ff, the task AddEffectPack on the player as the official server sends it: flags 7 (a pack, a duration, the time
    /// gone), the row + 1, 1 s, 0 s.</summary>
    public static byte[] HealEffect(uint player) => new LoginWriter().U16(InstanceContagionPoe2.StartTaskId).U32(player).U32(0).U8(0).U16(0)
        .U16(InstanceContagionPoe2.AddEffectPackTask).U16(13).U8(7).Bytes(BitConverter.GetBytes((uint)HealingWellPack + 1))
        .Bytes(BitConverter.GetBytes(1f)).Bytes(BitConverter.GetBytes(0f)).ToArray();

    /// <summary>S→C 0x2fe: the well the effect on the player comes from.</summary>
    public static byte[] HealSource(uint player, uint well) => InstanceGealPoe2.SetVariablesRaw(player,
        [1, .. BitConverter.GetBytes(HealingWellVariable), 0, 1, 1, .. BitConverter.GetBytes(well)]);

    /// <summary>The healing well used: all filled (<see cref="RefillPlayer"/>), the effect and the sound also when nothing was missing.
    /// Nothing for a dead player.</summary>
    private IEnumerable<byte[]> UseHealingWell(uint well, double now)
    {
        if (_playerLife <= 0) yield break;
        yield return HealEffect(PlayerId);
        foreach (var m in RefillPlayer()) yield return m;
        yield return HealSource(PlayerId, well);
        yield return ShowEffect(WellUseAudio, Walk.Cell(now), now, 1);
    }

    // Life and mana to their maximums, the flask bar's flasks and charms to their most charges: the well, and a checkpoint or waypoint
    // reached for the first time.
    private IEnumerable<byte[]> RefillPlayer()
    {
        if (_playerLife <= 0) yield break;
        if (_playerLife < LifeKept())
        {
            _playerLife = LifeKept();
            yield return InstanceCombatPoe2.LifeUpdate(PlayerId, _playerLife);
        }
        if (_playerMana < _maximumMana)
        {
            _playerMana = _maximumMana;
            yield return InstanceCombatPoe2.LifeUpdate(PlayerId, _playerMana, InstanceCombatPoe2.ManaPool);
        }
        bool changed = false;
        foreach (var change in RefillFlaskCharges())
        {
            changed = true;
            yield return change;
        }
        _flaskChargeFraction.Clear();   // full flasks keep no part charge
        if (changed) ItemsChanged();     // the flasks are saved with the inventory
    }
}
