using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.Tests;

/// <summary>A monster that dies ignited gets visual_burnt_death (InstanceSessionPoe2.BurntDeaths.cs).</summary>
[Collection(SharedState.Name)]
public class BurntDeathsPoe2Tests : SharedState
{
    sealed class Always(double roll) : Random(1) { public override double NextDouble() => roll; }

    static ushort Id(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m);
    static uint Object(byte[] m) => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
    static bool Adds(byte[] m, uint on, int row) => m.Length >= 17 && Id(m) == InstanceBuffsPoe2.AddBuffId && Object(m) == on && BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(15)) == row;
    const int Ignited = 0, Burnt = 358;
    // The recorded 0x1eb of a burnt death (a MaggotHusk, 29 Dec 2026) behind the buff's number.
    const string Recorded = "01660000000000000000000000000000";

    static InstanceSessionPoe2 World(int life, double roll)
    {
        var s = SkillsWestWorldPoe2.Fight("FireballPlayer", 20, [SkillsWestWorldPoe2.Still(230, 200, life)], CharacterClass.Sorceress);
        s.BurntDice = new Always(roll);
        return s;
    }

    static List<byte[]> Killed(InstanceSessionPoe2 s)
    {
        List<byte[]> sent = [.. SkillsWestWorldPoe2.Use(s, 0.1, 4, 30, target: 0).Select(m => m.Message)];
        Assert.Equal(0u, (uint)s.MonsterLife(0));
        return sent;
    }

    [Fact]
    public void One_that_burned_already_dies_burnt_in_the_place_of_its_death()
    {
        if (!PresetWorldPoe2.Ready) return;
        var s = World(1000, 1);
        uint id = s.MonsterId(0);
        s.WithBurntDeaths([.. s.BuffOn(0, "ignited", 4, 1)]);
        byte[] death = InstanceCombatPoe2.LifeUpdate(id, 0);
        Convert.FromHexString("0000046F09000B").CopyTo(death, 6);
        var sent = s.WithBurntDeaths([death]);
        Assert.Equal(2, sent.Count);
        Assert.Same(death, sent[0]);
        Assert.Equal(Recorded, Convert.ToHexString(sent[1], 15, sent[1].Length - 15));
        Assert.Equal(death[2..13], sent[1][2..13]);
    }

    [Fact]
    public void One_whose_fire_has_ended_or_that_never_burned_does_not()
    {
        if (!PresetWorldPoe2.Ready) return;
        var s = World(1000, 1);
        byte[] death = InstanceCombatPoe2.LifeUpdate(s.MonsterId(0), 0);
        Assert.Single(s.WithBurntDeaths([death]));
        s.WithBurntDeaths([.. s.BuffOn(0, "ignited", 4, 1)]);
        s.WithBurntDeaths([.. s.BuffOff(0, "ignited")]);
        Assert.Single(s.WithBurntDeaths([death]));
    }

    // The order of the recorded frame: the ignite, the life at 0, the burnt death.
    [Fact]
    public void The_blow_that_kills_can_set_it_alight()
    {
        if (!PresetWorldPoe2.Ready) return;
        var s = World(1, 0);
        uint id = s.MonsterId(0);
        var sent = Killed(s);
        int death = sent.FindIndex(m => InstanceCombatPoe2.IsDeath(m, out uint on) && on == id);
        int ignite = sent.FindIndex(m => Adds(m, id, Ignited)), burnt = sent.FindIndex(m => Adds(m, id, Burnt));
        Assert.True(ignite >= 0 && ignite < death && death < burnt, $"ignite {ignite}, death {death}, burnt {burnt}");
        Assert.Equal(sent[death][6..13], sent[ignite][6..13]);
        Assert.Equal(sent[death][6..13], sent[burnt][6..13]);
        Assert.Single(sent, m => Adds(m, id, Burnt));
    }

    [Fact]
    public void A_blow_that_does_not_ignite_leaves_an_ordinary_death_and_so_does_the_switch()
    {
        if (!PresetWorldPoe2.Ready) return;
        var s = World(1, 1000);      // against one point of life the chance is far above 100 %: only a roll above every chance fails
        Assert.DoesNotContain(Killed(s), m => Adds(m, s.MonsterId(0), Burnt) || Adds(m, s.MonsterId(0), Ignited));
        bool was = InstanceSessionPoe2.BurntDeaths;
        InstanceSessionPoe2.BurntDeaths = false;
        try
        {
            var off = World(1, 0);
            Assert.DoesNotContain(Killed(off), m => Adds(m, off.MonsterId(0), Burnt) || Adds(m, off.MonsterId(0), Ignited));
        }
        finally { InstanceSessionPoe2.BurntDeaths = was; }
    }
}
