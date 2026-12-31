using GameServer.Core.Accounts;
using GameServer.Core.World;
using static GameServer.Core.Tests.SkillsWestWorldPoe2;

namespace GameServer.Core.Tests;

/// <summary>Engage strikes as far as its blast is drawn: from the sword's tip on, as long as the swing's range.</summary>
[Collection(SharedState.Name)]
public class EngagePoe2Tests
{
    // One use at the first monster with a sword in each hand, standing; whom it struck.
    static bool[] Struck(params (int X, int Y)[] at)
    {
        string sword = ItemWorldPoe2.Plain("One Hand Sword").Name;
        var s = Fight("EngagePlayer", 1, [.. at.Select(a => Still(a.X, a.Y, 5_000_000))], CharacterClass.Duelist, [sword, sword]);
        Run(s, 1, 4);
        s.Handle([0x00, 0x62, 0x00, 0x01, 0, 0, 0, 0], 4);        // WASD: he strikes from where he stands
        Run(s, 4, 4.2);
        var life = at.Select((_, i) => s.MonsterLife(i)).ToArray();
        s.Handle(Convert.FromHexString($"01A500{Slot():X8}0400FF08{s.MonsterId(0):X8}{at[0].X:X8}{at[0].Y:X8}"), 4.2);
        s.Handle(Release, 4.22);
        Run(s, 4.23, 5.8);
        return [.. life.Select((l, i) => s.MonsterLife(i) < l)];
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(32, true)]
    [InlineData(45, true)]          // some 11 of them he lunges
    [InlineData(65, false)]
    public void It_reaches_as_far_as_its_blast(int away, bool struck)
    {
        if (!Ready) return;
        Assert.Equal([struck], Struck((200 + away, 200)));
    }

    [Fact]
    public void It_strikes_all_in_the_blast_and_none_beside_or_behind()
    {
        if (!Ready) return;
        Assert.Equal([true, true, false, false], Struck((240, 200), (232, 204), (240, 225), (175, 200)));
    }

    // At the ground beyond him, as with the cursor past the enemy: the lunge goes past who stands close.
    [Theory]
    [InlineData(4, 0, true)]
    [InlineData(8, 2, true)]
    [InlineData(11, 0, true)]
    [InlineData(14, -3, true)]
    [InlineData(17, 0, true)]
    [InlineData(30, 0, true)]
    [InlineData(-10, 0, false)]
    [InlineData(4, 22, false)]
    public void It_strikes_who_the_lunge_passes(int x, int y, bool struck)
    {
        if (!Ready) return;
        string sword = ItemWorldPoe2.Plain("One Hand Sword").Name;
        var s = Fight("EngagePlayer", 1, [Still(200 + x, 200 + y, 5_000_000)], CharacterClass.Duelist, [sword, sword]);
        Run(s, 1, 4);
        s.Handle([0x00, 0x62, 0x00, 0x01, 0, 0, 0, 0], 4);        // WASD
        Run(s, 4, 4.2);
        int life = s.MonsterLife(0);
        Use(s, 4.2, 5.8, 49, 0);
        Assert.True(s.PlayerCellAt(5.8).X > 210);
        Assert.Equal(struck, s.MonsterLife(0) < life);
    }

    [Theory]
    [InlineData(18, 9, true)]
    [InlineData(18, 14, false)]
    [InlineData(38, 1, true)]
    [InlineData(38, 6, false)]      // it narrows to a point
    [InlineData(41, 0, false)]
    [InlineData(-20, 0, false)]
    public void The_blast_starts_at_the_tip_and_narrows(int along, int aside, bool covered)
    {
        Assert.Equal(covered, Poe2PlayerSwing.ThrustCovers((30, 0), (along, aside), 18, 22, 0));
        Assert.Equal(covered, Poe2PlayerSwing.ThrustCovers((0, -7), (aside, -along), 18, 22, 0));
    }
}
