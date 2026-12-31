using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The Squire's Engage: it consumes Parried on what it hits, for one Frenzy Charge of his own and the shockwave round the enemy, by the
/// player's rules (InstanceSessionPoe2.HitDebuffs.cs), Greentusk in either of his hands included. Both his weapons are one strike.
/// Inferred: the charge is his, not the player's ("grant you" is whoever uses the skill), with the base maximum and time.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    private (int Monster, double At)? _squireParried;
    private (uint Squire, SkillChargesPoe2 Held)? _squireCharges;

    internal int SquireCharges(ChargeTypePoe2 type, double now) => _squireCharges?.Held.Count(type, now) ?? 0;

    // `parried`: before the hit, which may have killed it.
    private List<byte[]> SquireEngages(Minion m, SquireSkill k, int i, bool parried, double now)
    {
        if (!HitDebuffs || k.Gem?.Effect.Id != EngageEffect || k.Set != 0 || _squireParried == (i, now)) return [];
        bool main = SquireLocal(Poe2Squire.WeaponRow, Greentusk) != 0, off = SquireLocal(Poe2Squire.OffhandRow, Greentusk) != 0;
        if (!parried && !main && !(off && !ConsumedLately(i, ParriedBuff, now))) return [];
        _squireParried = (i, now);
        var sent = new List<byte[]>();
        if (!parried && off && MonsterAlive(i)) sent.AddRange(ParryMonster(i, now, m.SkillId));
        if (!main)
        {
            sent.AddRange(RemoveBuff(MonsterId(i), ParriedBuff));
            _consumedUntil[(i, ParriedBuff)] = now + ConsumeImmunitySeconds;
        }
        if (k.Stat("consume_parry_debuff_on_hit_to_gain_X_frenzy_charges") is > 0 and var charges)
        {
            if (_squireCharges?.Squire != m.Id) _squireCharges = (m.Id, new());
            int count = _squireCharges!.Value.Held.Gain(ChargeTypePoe2.Frenzy, charges, now);
            sent.AddRange(ApplyBuff(m.Id, SkillChargesPoe2.BuffId(ChargeTypePoe2.Frenzy), SkillChargesPoe2.BaseSeconds, now, stacks: count));
        }
        if (k.Combat?.Sets?.FirstOrDefault(s => s.Set == 1) is not { } wave) return sent;
        var before = _squireUses;
        _squireUses = k with { Set = 1 };
        var cell = MonsterCell(i, now);
        try
        {
            sent.AddRange(SquireStrikes(m, _squireUses, new(wave.Multiplier, 0), -1, cell, null, m.Commanded, now, cell,
                cells: AreaCells(k.Gem.Effect.Stat(k.Combat, 1, "active_skill_base_area_of_effect_radius")) * MinionReach(m)));
        }
        finally { _squireUses = before; }
        return sent;
    }

    // His hand records name his stance, as the player's do: in "default" his ACT has the attacks of the key Melee (a mace's, a spear's, his fists')
    // but not a sword's MeleeSword, SwordEngage or a mace's DoubleSlam, and the client starts none of those.
    private byte[] SquireHandRecords(uint id, MonsterHeld look)
    {
        var hands = (look.MainType, look.OffType);
        return InstanceSkillsPoe2.WeaponRecords(id, hands, hands, (InstanceSkillsPoe2.NoWeaponType, InstanceSkillsPoe2.NoWeaponType),
            activeStance: PlayerClips.Stance(SquireWears(Poe2Squire.WeaponRow)?.Stance, SquireWears(Poe2Squire.OffhandRow)?.Stance) ?? "default");
    }
}
