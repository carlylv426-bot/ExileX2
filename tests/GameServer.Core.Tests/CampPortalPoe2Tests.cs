using System.Buffers.Binary;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Xunit;

namespace GameServer.Core.Tests;

/// <summary>The town portal of an area with a camp and no parent town, as recorded in G2_1 on 29 Dec 2026 (InstanceSessionPoe2.CampPortal.cs), and the type of the portal back in a town.</summary>
[Collection(SharedState.Name)]
public sealed class CampPortalPoe2Tests : IDisposable
{
    static readonly byte[] AreaGenerated = Convert.FromHexString("009A003533F5D53A64F181"), Create = Convert.FromHexString("00D000");
    static readonly uint PortalType = InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath);
    static byte[] Click(uint id) => Convert.FromHexString("01A5" + "00" + "2000C266" + "0400" + "FF" + "08" + id.ToString("X8") + "000000D2" + "000000C8");

    public void Dispose() => (InstanceSessionPoe2.CampPortalOn, InstanceSessionPoe2.BackPortalOfTown) = (true, true);

    static ushort Id(byte[] m) => BinaryPrimitives.ReadUInt16BigEndian(m);
    static uint Of(byte[] m) => BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2));
    static bool IsPortal(byte[] m) => Id(m) == InstanceProtocolPoe2.CreateObjectId && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(13)) == PortalType;
    static string Hex(byte[] m) => Convert.ToHexString(m);

    static InstanceSessionPoe2 Session(string area = "G2_1", (int, int, float)? spot = null, string who = "Camper")
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 100, Mana: 30), walkSpeed: 10, area: new Poe2Areas.Area(area, 0x7100, 16, [], Act: 2))
        {
            TownPortalOn = true, PortalCharacter = who, PortalKey = who + Guid.NewGuid(), PortalInstance = 7, TownPortalSpot = spot,
        };
        s.Handle(AreaGenerated, 0);
        return s;
    }

    static List<(double At, byte[] M)> Run(InstanceSessionPoe2 s, double from, double to)
    {
        List<(double, byte[])> sent = [];
        for (double t = from; t <= to + 1e-9; t += InstanceSessionPoe2.FrameMs / 1000.0) sent.AddRange(s.Tick(t).Select(m => (t, m)));
        return sent;
    }

    [Theory]
    [InlineData("G2_1")]
    [InlineData("G3_1")]
    [InlineData("G5_1")]
    public void The_portal_leads_to_the_camp_and_back_and_both_close(string area)
    {
        var s = Session(area, (600, 640, 0f));
        Assert.Contains(s.Handle(Create, 1), m => Id(m) == InstanceSkillsPoe2.ActionStartedId);
        var opened = Run(s, 1, 4);
        var field = Assert.Single(opened, m => IsPortal(m.M));
        Assert.InRange(field.At, 2.5, 2.57);
        Assert.DoesNotContain(opened, m => Id(m.M) == TownPortalPoe2.ListId);        // no list for this kind
        var (first, none) = s.CampPortals!.Value;
        Assert.Null(none);
        Assert.Equal(first, Of(field.M));

        s.Handle(Click(first), 5);
        var there = Run(s, 5, 8);
        int moved = there.FindIndex(m => Id(m.M) == InstanceMovementPoe2.TeleportId && Of(m.M) == s.PlayerId);
        Assert.Equal(Hex(InstanceMovementPoe2.Teleport(s.PlayerId, 600, 640)), Hex(there[moved].M));
        int second = there.FindIndex(m => IsPortal(m.M));
        Assert.True(second > moved && there[second].At == there[moved].At);
        uint camp = s.CampPortals!.Value.Camp!.Value;
        Assert.Equal(camp, Of(there[second].M));
        Assert.Equal((600, 640), s.Walk.Cell(8));
        // As recorded: 90c501 (4293 = 1) before the move, ac5c804b (11356 = 75) behind it; on the way back 2 and 0.
        Assert.True(there.FindIndex(m => Id(m.M) == 0x1d3 && Hex(m.M).EndsWith("90C501")) is >= 0 and var count && count < moved);
        Assert.Contains(there, m => Id(m.M) == 0x1d3 && Hex(m.M).EndsWith("AC5C804B"));
        Assert.Null(s.LeavingTo);

        s.Handle(Click(camp), 9);
        var back = Run(s, 9, 12);
        Assert.Equal((203, 200), s.Walk.Cell(12));
        double at = back.First(m => Id(m.M) == InstanceMovementPoe2.TeleportId && Of(m.M) == s.PlayerId).At;
        double closes = back.First(m => Hex(m.M) == Hex(PortalObjectPoe2.Closes(camp).First())).At, last = back.First(m => Hex(m.M) == Hex(PortalObjectPoe2.Closes(first).First())).At;
        Assert.InRange(at - closes, 0.19, 0.24);          // recorded 0.20
        Assert.InRange(last - at, 0.42, 0.50);            // recorded 0.43
        foreach (uint id in new[] { first, camp }) Assert.Single(back, m => Id(m.M) == InstanceProtocolPoe2.RemoveObjectId && Of(m.M) == id);
        Assert.Contains(back, m => Id(m.M) == 0x1d3 && Hex(m.M).EndsWith("90C502"));
        Assert.Contains(back, m => Id(m.M) == 0x1d3 && Hex(m.M).EndsWith("AC5C00"));
        Assert.Null(s.CampPortals);
        Assert.Null(s.LeavingTo);
    }

    [Fact]
    public void A_new_cast_takes_the_old_pair_away()
    {
        var s = Session(spot: (600, 640, 0f));
        s.Handle(Create, 1);
        Run(s, 1, 4);
        uint old = s.CampPortals!.Value.Field;
        s.Handle(Create, 5);
        var sent = Run(s, 5, 8);
        Assert.Single(sent, m => Id(m.M) == InstanceProtocolPoe2.RemoveObjectId && Of(m.M) == old);
        Assert.Single(sent, m => IsPortal(m.M));
        Assert.NotEqual(old, s.CampPortals!.Value.Field);
    }

    [Theory]
    [InlineData("G1_1", false, true)]      // no marker in the level
    [InlineData("G2_1", true, false)]      // switched off
    public void Without_a_camp_or_the_switch_nothing_is_cast(string area, bool marker, bool on)
    {
        InstanceSessionPoe2.CampPortalOn = on;
        var s = Session(area, marker ? (600, 640, 0f) : null);
        Assert.Empty(s.Handle(Create, 1));
        Assert.DoesNotContain(Run(s, 1, 4), m => IsPortal(m.M));
    }

    // Recorded, 13009.283 s and 13013.783 s: the entries camp_portal, and its counterpart with portal_owner (a name of three letters here).
    [Fact]
    public void Each_of_the_two_names_the_other_and_the_camps_its_owner()
    {
        string Data(PortalObjectPoe2 p) => Hex(p.Blob())[..Hex(p.Blob()).IndexOf("0A00000014000000")];
        var portal = new PortalObjectPoe2(10, 20, PortalObjectPoe2.CampTeleport, Look: PortalObjectPoe2.Opening);
        Assert.Equal("0201" + "BFAEF18D" + "000101" + "19080000", Data(portal with { Partner = 0x819 }));
        Assert.Equal("0202" + "98F6C760" + "000101" + "18080000" + "43F7F494" + "01010E" + "03000000" + "410062006300", Data(portal with { Partner = 0x818, InCamp = true, Owner = "Abc" }));
        Assert.Equal("0200", Data(new PortalObjectPoe2(10, 20)));
        Assert.EndsWith("0100" + "0100" + "0000" + "05" + "82" + "00" + "01" + "00", Hex((portal with { Partner = 1 }).Blob()));   // two states and the last, then as recorded
    }

    // Recorded: 02 at each of ten arrivals in the town, 01 in the field.
    [Theory]
    [InlineData(true, PortalObjectPoe2.TownPortal)]
    [InlineData(false, PortalObjectPoe2.PlayerPortal)]
    public void The_portal_back_in_the_town_has_its_own_type(bool on, byte type)
    {
        InstanceSessionPoe2.BackPortalOfTown = on;
        string who = "PortalBackType" + Guid.NewGuid();
        var town = Poe2Areas.ById("G1_town")!;
        Poe2TownPortals.Set(who, new(Poe2Areas.ById("G1_2")!.Hash, 7, 300, 310, town.Hash));
        try
        {
            var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 100), walkSpeed: 10, area: town)
            { TownPortalOn = true, PortalCharacter = who, PortalInstance = 1, TownPortalSpot = (306, 250, 4.6f) };
            s.Handle(AreaGenerated, 0);
            var made = Assert.Single(Run(s, 0, 1), m => IsPortal(m.M)).M;
            Assert.EndsWith(Hex(new PortalObjectPoe2(306, 250, type, 4.6f).Blob()), Hex(made));
        }
        finally { Poe2TownPortals.Close(who); }
    }
}
