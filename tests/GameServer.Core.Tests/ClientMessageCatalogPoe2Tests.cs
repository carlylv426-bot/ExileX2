using System.Text.RegularExpressions;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.Tests;

/// <summary>
/// A safety net for the C→S side (PORTING-POE2.md, wave 108): every id the session can frame must be in the catalogue of
/// Agents/docs/poe2-client-messages.md with a status other than "Not handled", so a message is never framed (and then
/// silently answered with nothing) without its builder having been read and its handling written down. The ids the
/// split cannot frame stop it and are logged by the Gateway as "not framed"; this test covers the other side.
/// </summary>
public class ClientMessageCatalogPoe2Tests
{
    static string RepoRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "GameServer.slnx"))) return d.FullName;
        throw new DirectoryNotFoundException("GameServer.slnx not found above " + AppContext.BaseDirectory);
    }

    // The catalogue's rows: | `code` | `wire` | name | layout | builder | live | status |.
    static Dictionary<ushort, string> CatalogueStatus()
    {
        string doc = File.ReadAllText(Path.Combine(RepoRoot(), "Agents", "docs", "poe2-client-messages.md"));
        int start = doc.IndexOf("## The catalogue", StringComparison.Ordinal);
        Assert.True(start >= 0, "poe2-client-messages.md has no \"## The catalogue\" section");
        int end = doc.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        var status = new Dictionary<ushort, string>();
        foreach (var line in doc[start..(end < 0 ? doc.Length : end)].Split('\n'))
        {
            // An id 0.5.5f inserted has no code number ("-"): the code frames it as InsertedFlag | wire.
            var m = Regex.Match(line, @"^\| (?:`0x(?<code>[0-9a-f]+)`|-) \| `0x(?<wire>[0-9a-f]+)` \|");
            if (!m.Success) continue;
            var cells = line.Split('|');
            ushort id = m.Groups["code"].Success ? Convert.ToUInt16(m.Groups["code"].Value, 16)
                : (ushort)(Poe2ClientLayouts.InsertedFlag | Convert.ToUInt16(m.Groups["wire"].Value, 16));
            status[id] = cells[^2].Trim();
        }
        return status;
    }

    [Fact]
    public void Every_framed_id_is_catalogued_with_its_handling()
    {
        var status = CatalogueStatus();
        var missing = new List<string>();
        for (int id = 0; id <= ushort.MaxValue; id++)
        {
            if (!InstanceSessionPoe2.CanFrame((ushort)id)) continue;
            if (!status.TryGetValue((ushort)id, out var s))
                missing.Add($"0x{id:x}: framed, not in the catalogue");
            else if (s.StartsWith("Not handled", StringComparison.Ordinal))
                missing.Add($"0x{id:x}: framed, catalogued as \"{s}\"");
        }
        Assert.True(missing.Count == 0, "Framed client messages without a written handling (Agents/docs/poe2-client-messages.md):\n"
            + string.Join("\n", missing));
    }

    [Fact]
    public void Every_entry_of_the_framing_class_has_its_handling_in_the_catalogue()
    {
        var status = CatalogueStatus();
        foreach (var entry in Poe2ClientMessages.Framed)
        {
            Assert.True(status.TryGetValue(entry.Id, out var s), $"0x{entry.Id:x} {entry.Name} is not in the catalogue");
            Assert.False(s!.StartsWith("Not handled", StringComparison.Ordinal), $"0x{entry.Id:x} {entry.Name}: \"{s}\"");
        }
    }

    [Fact]
    public void Party_invite_and_member_list_messages_round_trip_with_1_0_1_wire_ids_and_doc_entries()
    {
        var invite = new InstancePartyPoe2.PartyState(
            Route: 0,
            PartyId: 0x12345678u,
            Description: "Act 1 Clearfell",
            InviteText: "Join us",
            LocalMemberIndex: 1,
            LootAllocation: 2,
            LevelDownscaling: 1,
            NotifyChange: 0,
            Members:
            [
                new(InstancePartyPoe2.PartyMemberStatus.Leader, "LeaderAcc#0001", "Alice", 0x01),
                new(InstancePartyPoe2.PartyMemberStatus.Invited, "InviteeAcc#0002", "Bob", 0xff),
            ]);

        byte[] inviteWire = InstancePartyPoe2.WritePartyState(invite);
        Assert.Equal((ushort)0x00d5, Poe2WireIds.Client.ToWire(InstancePartyPoe2.PartyStateId));
        byte[] translated = Poe2WireIds.Client.ToWire(inviteWire);
        Assert.Equal(0x00, translated[0]);
        Assert.Equal(0xd5, translated[1]);
        var decodedInvite = Assert.IsType<InstancePartyPoe2.PartyState>(InstancePartyPoe2.ReadPartyState(inviteWire));
        Assert.Equal(invite.PartyId, decodedInvite.PartyId);
        Assert.Equal(invite.Description, decodedInvite.Description);
        Assert.Equal(invite.InviteText, decodedInvite.InviteText);
        Assert.Equal(invite.LocalMemberIndex, decodedInvite.LocalMemberIndex);
        Assert.Equal((invite.LootAllocation, invite.LevelDownscaling, invite.NotifyChange),
            (decodedInvite.LootAllocation, decodedInvite.LevelDownscaling, decodedInvite.NotifyChange));
        Assert.Equal(invite.Members, decodedInvite.Members);

        var memberList = new InstancePartyPoe2.PartyState(
            Route: 0,
            PartyId: 0x12345678u,
            Description: "Act 1 Clearfell",
            InviteText: "",
            LocalMemberIndex: 0,
            LootAllocation: 1,
            LevelDownscaling: 0,
            NotifyChange: 1,
            Members:
            [
                new(InstancePartyPoe2.PartyMemberStatus.Leader, "LeaderAcc#0001", "Alice", 0x01),
                new(InstancePartyPoe2.PartyMemberStatus.Member, "MemberAcc#0002", "Bob", 0x02),
                new(InstancePartyPoe2.PartyMemberStatus.Invited, "ThirdAcc#0003", "Cara", 0xff),
            ]);
        var decodedList = Assert.IsType<InstancePartyPoe2.PartyState>(
            InstancePartyPoe2.ReadPartyState(InstancePartyPoe2.WritePartyState(memberList)));
        Assert.Equal(memberList.PartyId, decodedList.PartyId);
        Assert.Equal(memberList.LocalMemberIndex, decodedList.LocalMemberIndex);
        Assert.Equal(memberList.Members, decodedList.Members);

        Assert.Equal((ushort)0x00d6, Poe2WireIds.Client.ToWire(InstancePartyPoe2.PartyRemovedId));
        var removed = InstancePartyPoe2.ReadPartyRemoved(InstancePartyPoe2.WritePartyRemoved(0x12345678u, reason: 2));
        Assert.Equal(new InstancePartyPoe2.PartyRemoved(0, 0x12345678u, 2), removed);

        Assert.Equal((ushort)0x00d8, Poe2WireIds.Client.ToWire(InstancePartyPoe2.PublicPartyDisbandedId));
        var disbanded = InstancePartyPoe2.ReadPublicPartyDisbanded(InstancePartyPoe2.WritePublicPartyDisbanded(0x12345678u));
        Assert.Equal(new InstancePartyPoe2.PublicPartyDisbanded(0, 0x12345678u), disbanded);

        Assert.Equal((ushort)0x00da, Poe2WireIds.Client.ToWire(InstancePartyPoe2.PublicPartyListId));
        var pub = new InstancePartyPoe2.PublicPartyList(0,
            [new(0x99u, 0x0102030405060708ul, "Act 2 Boss", 1, 2, 3, 4, 5)]);
        var decodedPub = Assert.IsType<InstancePartyPoe2.PublicPartyList>(
            InstancePartyPoe2.ReadPublicPartyList(InstancePartyPoe2.WritePublicPartyList(pub)));
        Assert.Equal(pub.Entries, decodedPub.Entries);

        string doc = File.ReadAllText(Path.Combine(RepoRoot(), "Agents", "docs", "poe2-client-messages.md"));
        Assert.Contains("0x142554a30", doc);
        Assert.Contains("0x142177ae0", doc);
        Assert.Contains("0x1409bd3d0", doc);
        Assert.Contains("0x142558fc0", doc);
    }
}
