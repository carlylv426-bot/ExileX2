using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Xunit.Abstractions;
using static GameServer.Core.Tests.SkillsWestWorldPoe2;

namespace GameServer.Core.Tests;

/// <summary>The waves the sword's own attack sends from Ready and Blood Stance (build 27643583, default_melee_readied.geal).</summary>
public class ShockwavesPoe2Tests(ITestOutputHelper output)
{
    // The losses of each monster, a thousandth of them, by the sword's attack towards +x at 4 s, with the time after it.
    List<(double At, double Loss)>[] Losses(string stance, bool two, bool frenzy = false, bool on = false, params Poe2Monster[] monsters)
    {
        string sword = Base(Gem("ChannelledBloodiedBladePlayer").Weapons![0]);
        var s = Fight("ChannelledBloodiedBladePlayer", 1, monsters, CharacterClass.Duelist, two ? [sword, sword] : [sword]);
        s.BonusPlayerStats["damage_+%"] = 99_900;
        s.BonusPlayerStats["critical_strike_chance_+%"] = -100;
        s.BonusPlayerStats["global_always_hit"] = 1;
        s.AllGlides = false;
        if (stance.Length > 0)
        {
            if (frenzy) s.GainCharges(ChargeTypePoe2.Frenzy, 1, 0.9);
            Use(s, 1, 4, -10, hold: 9);
        }
        else Run(s, 1, 4);
        Assert.Equal(stance.Length > 0 ? stance : null, s.StanceBuff(4));
        var lost = monsters.Select(_ => new List<(double, double)>()).ToArray();
        double[] life = [.. monsters.Select((_, i) => (double)s.MonsterLife(i))];
        var c = s.MonsterCell(0, 4);
        s.Handle(on ? PresetWorldPoe2.UseOn(Poe2StartingSkills.WeaponAttackId, s.MonsterId(0), c.X, c.Y) : PresetWorldPoe2.UseAt(Poe2StartingSkills.WeaponAttackId, 10, 0), 4);
        s.Handle(Release, 4.02);
        for (double t = 4 + 1 / 60.0; t < 7; t += 1 / 60.0)
        {
            _ = s.Tick(t).Count();
            for (int i = 0; i < life.Length; i++)
                if (s.MonsterLife(i) < life[i]) { lost[i].Add((t - 4, (life[i] - s.MonsterLife(i)) / 1000)); life[i] = s.MonsterLife(i); }
        }
        output.WriteLine($"{stance} two={two}: " + string.Join(" | ", lost.Select(l => string.Join(" ", l.Select(h => $"{h.Item1:0.00}:{h.Item2:0.0}")))));
        return lost;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_Ready_Stance_it_sends_a_shockwave_as_far_as_its_set_says(bool two)
    {
        if (!Ready) return;
        Poe2Monster[] at = [Still(228, 200), Still(228, 210), Still(262, 200), Still(180, 200), Still(228, 230)];
        var wave = Losses("readied_stance", two, false, false, at);
        Assert.NotEmpty(wave[0]);
        Assert.NotEmpty(wave[1]);                                   // within its width
        Assert.All(wave.Skip(2), Assert.Empty);                     // too far, behind him, beside its way
        Assert.All(Losses("", two, false, false, at), Assert.Empty);       // not without the stance
    }

    // What stands in the sword's reach takes the strike and the wave.
    [Fact]
    public void The_strike_still_lands()
    {
        if (!Ready) return;
        double plain = Losses("", false, false, true, Still(210, 200))[0].Sum(h => h.Loss), readied = Losses("readied_stance", false, false, true, Still(210, 200))[0].Sum(h => h.Loss);
        Assert.InRange(readied / plain, 1.6, 3.2);
    }

    [Fact]
    public void From_Blood_Stance_it_sends_a_wider_and_longer_one()
    {
        if (!Ready) return;
        Poe2Monster[] at = [Still(228, 200), Still(228, 216), Still(180, 200)];
        var wave = Losses("blood_stance", false, true, false, at);
        Assert.NotEmpty(wave[0]);
        Assert.NotEmpty(wave[1]);
        Assert.Empty(wave[2]);
        Assert.Empty(Losses("readied_stance", false, false, false, at)[1]);
    }

    // One wave of blood an attack: the second sword's is a plain one, which is narrower.
    [Fact]
    public void Two_swords_send_a_wave_of_blood_and_a_plain_one()
    {
        if (!Ready) return;
        Poe2Monster[] at = [Still(228, 200), Still(228, 216)];
        var one = Losses("blood_stance", false, true, false, at);
        var two = Losses("blood_stance", true, true, false, at);
        double ahead = two[0].Where(h => h.At < 0.9).Sum(h => h.Loss), beside = two[1].Where(h => h.At < 0.9).Sum(h => h.Loss);
        Assert.True(ahead > beside * 1.5, $"{ahead} {beside}");
        Assert.InRange(beside / one[1].Where(h => h.At < 0.9).Sum(h => h.Loss), 0.7, 1.4);
    }
}
