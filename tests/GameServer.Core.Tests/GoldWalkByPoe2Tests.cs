using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>Gold is taken by walking past it (InstanceSessionPoe2.Gold.cs); everything else needs its click.</summary>
public class GoldWalkByPoe2Tests
{
    static readonly Poe2Items.ItemType Coin = new(Poe2Items.GoldCoin, 1943, "Gold", 3718305531, 1, 1, 1, 51072, ["Base", "Usable", "Stack"], 10000);
    static readonly Poe2Items.ItemType Wisdom = new("Metadata/Items/Currency/CurrencyIdentification", 2, "Scroll of Wisdom",
        1351093167, 1, 1, 1, 2083, ["Base", "Usable", "Stack"], 40);

    readonly List<(uint Experience, uint Gold)> _saved = [];

    InstanceSessionPoe2 Session(Func<int, int, bool>? walkable = null, uint life = 58)
    {
        var session = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: life), gold: 5,
            onProgress: (e, g) => _saved.Add((e, g)), walkable: walkable,
            itemTypes: new Dictionary<string, Poe2Items.ItemType> { [Coin.Id] = Coin, [Wisdom.Id] = Wisdom });
        session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        session.Tick(0.1);
        _saved.Clear();
        return session;
    }

    // One step to the east: she walks in the next tick.
    static void Walks(InstanceSessionPoe2 s, double now) => s.Handle(Convert.FromHexString("00630080B400000000"), now);

    static List<byte[]> GoldMessages(IEnumerable<byte[]> sent) => [.. sent.Where(m => m[0] == 0x02 && m[1] is 0xfa or 0xdb or 0xdc or 0xad)];

    [Fact]
    public void Several_heaps_in_reach_each_ring_and_make_one_save_and_leave_the_other_items()
    {
        var s = Session();
        uint a = s.LayDown(Poe2Items.Create(Coin, 7), 200, 200), b = s.LayDown(Poe2Items.Create(Coin, 11), 215, 200);
        uint far = s.LayDown(Poe2Items.Create(Coin, 100), 240, 200), scroll = s.LayDown(Poe2Items.Create(Wisdom, 1), 201, 200);

        Walks(s, 0.19);
        var sent = GoldMessages(s.Tick(0.2));

        Assert.Equal([InstancePassivesPoe2.Gold(12), InstancePassivesPoe2.GoldSound(7), InstancePassivesPoe2.GoldShown(200, 200, 7),
            InstancePassivesPoe2.Gold(23), InstancePassivesPoe2.GoldSound(11), InstancePassivesPoe2.GoldShown(215, 200, 11),
            InstanceProtocolPoe2.RemoveObject(a), InstanceProtocolPoe2.RemoveObject(b)], sent);
        Assert.Equal([8, 20], new[] { sent[1].Length, sent[2].Length });      // as recorded
        Assert.Equal(4, sent[2][15]);      // "+N Gold"; 3 reads "+N Sacred Water" in the client
        Assert.Equal([(s.Experience, 23u)], _saved);
        Assert.Equal([far, scroll], s.GroundItems.Keys.Order());
        Assert.Empty(s.MainInventory);
        Assert.Empty(GoldMessages(s.Tick(0.3)));
        Assert.Single(_saved);
    }

    [Fact]
    public void The_reach_is_twenty_cells()
    {
        int reach = Enumerable.Range(1, 60).TakeWhile(d =>
        {
            var s = Session();
            Walks(s, 0.2);
            var from = s.Walk.Cell(0.2);
            s.LayDown(Poe2Items.Create(Coin, 1), from.X, from.Y - d);
            s.Tick(0.2);
            return s.Gold == 6;
        }).Count();
        Assert.Equal(20, reach);
    }

    // Recorded on the official server: heaps within 10 cells of a standing player stayed for up to 3.4 s and went with the first step.
    [Fact]
    public void Who_stands_takes_none_until_the_first_step()
    {
        var s = Session();
        s.LayDown(Poe2Items.Create(Coin, 1), 202, 200);
        for (double t = 0.2; t < 3.6; t += 0.0333) s.Tick(t);
        Assert.Equal(5u, s.Gold);
        Walks(s, 3.6);
        s.Tick(3.6333);
        Assert.Equal(6u, s.Gold);
    }

    // A roll is no walk, but it moves her.
    [Fact]
    public void A_roll_takes_it()
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 58, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Ranger))),
            gold: 5, itemTypes: new Dictionary<string, Poe2Items.ItemType> { [Coin.Id] = Coin });
        s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);
        s.Tick(0.1);
        s.LayDown(Poe2Items.Create(Coin, 1), 204, 200);
        s.Tick(0.2);
        Assert.Equal(5u, s.Gold);
        s.Handle(Convert.FromHexString("01A500000001030400FF000000001000000000"), 0.3);
        for (double t = 0.31; t < 0.7; t += 0.0333) s.Tick(t);
        Assert.Equal(6u, s.Gold);
    }

    [Fact]
    public void A_wall_between_keeps_it_on_the_ground()
    {
        var s = Session((x, _) => x != 205);
        s.LayDown(Poe2Items.Create(Coin, 1), 210, 200);
        Walks(s, 0.19);
        s.Tick(0.2);
        Assert.Equal(5u, s.Gold);
    }

    [Fact]
    public void The_dead_take_none()
    {
        var s = Session(life: 0);
        s.LayDown(Poe2Items.Create(Coin, 1), 200, 200);
        Walks(s, 0.19);
        s.Tick(0.2);
        Assert.Equal(5u, s.Gold);
        Assert.Single(s.GroundItems);
    }

    [Fact]
    public void An_item_clicked_from_afar_is_taken_after_the_rest_of_the_walk_over_a_pause()
    {
        var s = Session();
        uint id = s.LayDown(Poe2Items.Create(Wisdom, 1), 300, 200);
        s.Handle(Convert.FromHexString($"01A5002000C2660400FF08{id:X8}0000012C000000C8"), 0.3);
        s.Tick(0.5);
        s.Handle(Convert.FromHexString("01FF0001"), 0.5);
        for (double t = 1; t < 20; t++) s.Tick(t);
        s.Handle(Convert.FromHexString("01FF0000"), 20.5);
        s.Tick(20.55);
        Assert.InRange(s.Walk.Cell(s.GameTime(20.55)).X, 201, 220);
        Assert.Contains(id, s.GroundItems.Keys);
        for (double t = 20.6; t < 24; t += 0.05) s.Tick(t);
        Assert.Empty(s.GroundItems);
        Assert.Single(s.MainInventory);
    }

    [Fact]
    public void A_click_on_a_heap_already_taken_does_nothing()
    {
        var s = Session();
        uint id = s.LayDown(Poe2Items.Create(Coin, 1), 200, 200);
        Walks(s, 0.19);
        s.Tick(0.2);
        s.Handle(Convert.FromHexString($"01A5002000C2660400FF08{id:X8}000000C8000000C8"), 0.3);
        Assert.Empty(GoldMessages(s.Tick(0.4)));
        Assert.Equal(6u, s.Gold);
    }
}
