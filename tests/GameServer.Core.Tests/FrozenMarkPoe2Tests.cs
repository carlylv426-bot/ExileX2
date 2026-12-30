using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.Tests;

/// <summary>is_frozen goes on with a freeze and off with it (InstanceSessionPoe2.FrozenMark.cs): the client's own mark of a freeze goes only by that.</summary>
[Collection(SharedState.Name)]
public class FrozenMarkPoe2Tests : SharedState
{
    static ushort Id(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m);
    static uint Object(byte[] m) => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
    static string Body(byte[] m) => Convert.ToHexString(m, 13, m.Length - 13);
    // Of the recorded update of a frozen player (0x01e6 on the wire, "0009 86F901 ...") the first stat; the count is ours, for only this one is told.
    const string On = "000186F901", Off = "000186F900";

    static List<byte[]> Marks(IEnumerable<byte[]> sent, uint id) =>
        [.. sent.Where(m => m.Length > 13 && Id(m) == InstanceCombatPoe2.StatsUpdateId && Object(m) == id && Body(m) is On or Off)];

    static InstanceSessionPoe2? World(out uint monster)
    {
        monster = 0;
        if (!PresetWorldPoe2.Ready) return null;
        var s = SkillsWestWorldPoe2.Fight("BoneshatterPlayer", 20, [SkillsWestWorldPoe2.Still(230, 200)]);
        monster = s.MonsterId(0);
        return s;
    }

    [Fact]
    public void A_frozen_monster_is_told_so_behind_the_buff_and_again_when_it_thaws()
    {
        if (World(out uint id) is not { } s) return;
        var on = s.WithFrozenMarks([.. s.BuffOn(0, "frozen", 4, 1)]);
        int buff = on.ToList().FindIndex(m => Id(m) == InstanceBuffsPoe2.AddBuffId && Object(m) == id);
        Assert.True(buff >= 0);
        Assert.Equal(On, Body(on[buff + 1]));
        Assert.Equal(on[buff][6..13], on[buff + 1][6..13]);

        Assert.Empty(Marks(s.WithFrozenMarks([.. s.BuffOn(0, "frozen", 4, 2)]), id));       // renewed: it stays frozen
        var off = s.WithFrozenMarks([.. s.BuffOff(0, "frozen")]);
        Assert.Equal(InstanceBuffsPoe2.RemoveBuffId, Id(off[^2]));
        Assert.Equal(Off, Body(off[^1]));
        Assert.Equal(off[^2][6..13], off[^1][6..13]);
        Assert.Equal([On], Marks(s.WithFrozenMarks([.. s.BuffOn(0, "frozen", 4, 9)]), id).Select(Body));     // a second freeze is one again
    }

    [Fact]
    public void Another_ailment_marks_nothing_and_the_switch_takes_it_away()
    {
        if (World(out uint id) is not { } s) return;
        Assert.Empty(Marks(s.WithFrozenMarks([.. s.BuffOn(0, "shocked", 4, 1)]), id));
        InstanceSessionPoe2.FrozenMarkTold = false;
        Assert.Empty(Marks(s.WithFrozenMarks([.. s.BuffOn(0, "frozen", 4, 1)]), id));
    }

    // Through the whole session, by its own clock: once on, once off.
    [Fact]
    public void A_frozen_player_is_told_so_and_thaws()
    {
        if (!PresetWorldPoe2.Ready) return;
        var s = PresetWorldPoe2.Bare(PresetWorldPoe2.Gems, CharacterClass.Warrior, [], []);
        s.Tick(0.1);
        List<byte[]> sent = [.. s.WithFrozenMarks([.. s.FreezePlayer(0.2)])];
        for (double t = 0.25; t < 12; t += 1 / 30.0) sent.AddRange(s.Tick(t));
        Assert.Equal([On, Off], Marks(sent, s.PlayerId).Select(Body));
    }
}
