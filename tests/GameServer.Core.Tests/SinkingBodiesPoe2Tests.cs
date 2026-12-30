using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The bodies of Rathbreaker's hyenas (Game_POE2_SINKING_BODIES), as 17 of 46 sank on the official server (recording 20261229-201458).</summary>
public class SinkingBodiesPoe2Tests
{
    const string Rathbreaker = "Metadata/Monsters/HyenaMonster/RathbreakerBoss", Hyena = "Metadata/Monsters/HyenaMonster/HyenaMonsterBossMinion", Other = "Metadata/Monsters/BrambleMonkey/BrambleMonkey1";

    // Rathbreaker far from her, and `count` monsters he has called.
    static InstanceSessionPoe2 With(int count, string variety)
    {
        Poe2Monster Made(string id, int x, bool dormant) => new(id, 699, 16, new MonsterObjectPoe2(x, 260, 40, MonsterObjectPoe2.BaseComponents),
            new Poe2Monsters.Variety(id, 699, MonsterObjectPoe2.BaseComponents, null, AttackSpeed: 1000, MaximumAttackDistance: 4, MovementSpeed: 7, MaxAgroRange: 60), null,
            new Poe2Monsters.Attack(5, 5, 1000, 4, 21391, 26777)) { Dormant = dormant };
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 5_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: [Made(Rathbreaker, 600, false), .. Enumerable.Range(0, count).Select(n => Made(variety, 230 + n, true))], random: new Random(1))
        {
            BossTable = Poe2Bosses.Parse($$"""{"bosses":[{"id":"{{Rathbreaker}}","row":705,"name":"Rathbreaker","areas":[{"area":"G2_1","level":16}],"bar":true,"lifeMultiplier":100,"damageMultiplier":100,"skills":[]}]}"""),
            Buffs = new Poe2Buffs([new Poe2Buffs.Buff("monster_corpse_sink_override_hash", 1966, true, 0, 0, false, [])]),
        };
        s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds);
        Assert.True(s.IsBoss(0));
        for (int k = 1; k <= count; k++)
        {
            _ = s.WakeDormant(k, (230 + k, 260), 0.5, emerge: false).ToList();
            s.NoteWoken(0, k);
        }
        return s;
    }

    // Kills them one after the other, 0.1 s apart from 1.0 s on, then watches.
    static List<(double At, byte[] M)> KillAll(InstanceSessionPoe2 s, int count, double until)
    {
        var sent = new List<(double, byte[])>();
        int next = 1;
        for (int step = 20; step * 0.05 < until; step++)
        {
            double t = step * 0.05;
            if (step % 2 == 0 && next <= count) sent.AddRange(s.DamageMonsterQuietly(next++, 1000, t).Select(m => (t, m)));
            sent.AddRange(s.Tick(t).Select(m => (t, m)));
        }
        return sent;
    }

    static List<double> SinkTimes(InstanceSessionPoe2 s, IEnumerable<(double At, byte[] M)> sent, int k) =>
        [.. sent.Where(x => x.M.SequenceEqual(InstanceCombatPoe2.StatsUpdate(s.MonsterId(k), [(15434, 7932)]))).Select(x => x.At)];

    [Fact]
    public void Past_29_of_his_hyenas_bodies_the_oldest_sink_and_are_gone_five_seconds_later()
    {
        const int count = 32;
        var s = With(count, Hyena);
        var sent = KillAll(s, count, 18);

        for (int k = 1; k <= count; k++)
        {
            var sinks = SinkTimes(s, sent, k);
            if (k > 3) { Assert.Empty(sinks); Assert.False(s.IsDormant(k)); continue; }
            double at = Assert.Single(sinks), tooMany = 1 + (29 + k - 1) * 0.1;
            Assert.InRange(at - tooMany, 1.3 - 0.01, 6.4 + 0.06);
            Assert.Contains(sent, x => x.At == at && Enumerable.Range(0, 200).Any(n => x.M.SequenceEqual(InstanceBuffsPoe2.AddBuff(s.MonsterId(k), (ushort)n, 1966, 0, 0, values: []))));
            var gone = Assert.Single(sent, x => x.M.SequenceEqual(InstanceSessionPoe2.LeavesTheWorld(s.MonsterId(k))));
            Assert.InRange(gone.At - at, 4.93, 5.04);
            Assert.Contains(sent, x => x.At == gone.At && x.M.Take(6).SequenceEqual(InstanceProtocolPoe2.RemoveObject(s.MonsterId(k)).Take(6)));
            Assert.True(s.IsDormant(k));        // for his next call
        }
    }

    [Theory]
    [InlineData(29, Hyena)]
    [InlineData(43, Other)]     // recorded: 43 of these lay at once
    public void Up_to_29_and_those_of_other_kinds_lie_where_they_fell(int count, string variety)
    {
        var s = With(count, variety);
        var sent = KillAll(s, count, 14);
        Assert.All(Enumerable.Range(1, count), k => Assert.Empty(SinkTimes(s, sent, k)));
        Assert.All(Enumerable.Range(1, count), k => Assert.False(s.IsDormant(k)));
    }

    // No more of them live at once than before the level kept more for him.
    [Fact]
    public void His_calls_bring_no_more_than_four_that_live()
    {
        var s = With(3, Hyena);
        Assert.Equal((1, 4), (s.CallsAtMost(Hyena, 4), s.CallsAtMost(Other, 4)));
        _ = s.DamageMonsterQuietly(1, 1000, 1).ToList();
        Assert.Equal(2, s.CallsAtMost(Hyena, 4));
        Assert.Equal(41, InstanceSessionPoe2.HyenasKept);
        // The table of bosses is made once a process, with the switch as it stands then (another test may have it off at that moment).
        Assert.Contains(InstanceSessionPoe2.BossScripts.Find(Rathbreaker)!.Adds, a => a.Item1 == Hyena && (a.Item2 == InstanceSessionPoe2.HyenasKept || a.Item2 == InstanceSessionPoe2.HyenasAtOnce));
    }
}
