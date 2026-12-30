using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The monsters rest until the player's first act in the area (InstanceSessionPoe2.Monsters.cs, HoldMonsters).</summary>
[Collection(SharedState.Name)]
public class ArrivalRestPoe2Tests : SharedState
{
    private static InstanceSessionPoe2 Entered()
    {
        var v = new Poe2Monsters.Variety("Metadata/Monsters/SkeletonSoldier/Rusted/RustedSoldierOneHandSwordQuest", 386, MonsterObjectPoe2.BaseComponents,
            AttackSpeed: 1500, MaximumAttackDistance: 6, MovementSpeed: 11, ObjectSize: 2, MaxAgroRange: 105, AttackEffect: 7, AttackLevels: [[1, 1, 2]]);
        var level = new Poe2Monsters.LevelStats(5, 158, 29.93, 100, 0, 0, 0);
        var monster = new Poe2Monster(v.Id, 386, 5, new MonsterObjectPoe2(225, 200, 1000, v.Components), v, level, Poe2Monsters.AttackOf(v, level));
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 1000), monsters: [monster], random: new Random(1)) { WaitForClient = true };
        session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        session.Handle(Convert.FromHexString("022100"), 10);
        return session;
    }

    // When the monster first does anything, looked at every 33 ms from 10 s to 16 s.
    private static double FirstDeed(InstanceSessionPoe2 session, double actsAt, double until = 16)
    {
        string monster = session.MonsterId(0).ToString("X8");
        bool acted = false;
        for (double t = 10; t < until; t += 0.033)
        {
            if (!acted && t >= actsAt) { acted = true; session.Handle(Convert.FromHexString("006300BF4C00000000"), t); }
            var sent = session.Tick(t);
            if (sent.Any(m => m.Length >= 6 && Convert.ToHexString(m, 2, 4) == monster)) return t;
        }
        return double.NaN;
    }

    [Theory]
    [InlineData(10.5)]
    [InlineData(12)]
    public void They_begin_with_her_first_step(double steps) => Assert.InRange(FirstDeed(Entered(), steps), steps, steps + 1.1);

    // Recorded 29 Dec 2026: she stood for 48.82 s, the protection was gone 0.05 s after her first act.
    [Fact]
    public void They_wait_for_one_who_only_stands()
    {
        Assert.True(double.IsNaN(FirstDeed(Entered(), double.PositiveInfinity, 58)));
        Assert.InRange(FirstDeed(Entered(), 58.82, 61), 58.82, 59.92);
    }

    [Fact]
    public void With_the_switch_off_they_wait_three_seconds()
    {
        bool was = InstanceSessionPoe2.RestsUntilHerAct;
        InstanceSessionPoe2.RestsUntilHerAct = false;
        try { Assert.InRange(FirstDeed(Entered(), double.PositiveInfinity), 13, 14.1); }
        finally { InstanceSessionPoe2.RestsUntilHerAct = was; }
    }

    // After a resurrection too.
    [Fact]
    public void They_rest_again_after_her_resurrection()
    {
        var session = Entered();
        session.Handle(Convert.FromHexString("006300BF4C00000000"), 10.1);
        session.Tick(10.2);
        WornStats.Set(session, "_playerLife", 0);
        typeof(InstanceSessionPoe2).GetMethod("Resurrect", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(session, [10.3]);
        Assert.False((bool)WornStats.Get(session, "_firstAct")!);
    }
}
