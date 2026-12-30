using GameServer.Core.Protocol.Login;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// PoE2 1.0.1 party server messages (S→C; PARTY-01, <c>Agents/docs/poe2-client-messages.md</c>).
/// <list type="bullet">
/// <item><see cref="PartyStateId"/> (<c>0x0c8</c>, 1.0.1 wire <c>0x0d5</c>; reader <c>0x142554a30</c>, per-player
/// dispatcher <c>0x1424fff20</c> case <c>0x1425000ed</c>): carries both incoming party invitations (when
/// <see cref="PartyState.LocalMemberIndex"/> points to a member with wire status <see cref="PartyMemberStatus.Invited"/>)
/// and the active party's member list (when <see cref="PartyState.LocalMemberIndex"/> points to
/// <see cref="PartyMemberStatus.Member"/> or <see cref="PartyMemberStatus.Leader"/>).</item>
/// <item><see cref="PartyRemovedId"/> (<c>0x0c9</c>, 1.0.1 wire <c>0x0d6</c>; reader <c>0x142177ae0</c>, case
/// <c>0x14250084b</c>): removes the active party (<c>[player + 0x1a8]</c>, firing <c>+0x5b90</c>) or clears a matching
/// pending invitation from <c>[player + 0x7960]</c>.</item>
/// <item><see cref="PublicPartyDisbandedId"/> (<c>0x0cb</c>, 1.0.1 wire <c>0x0d8</c>; reader <c>0x1409bd3d0</c>, case
/// <c>0x142500987</c>): clears the selected public party id (<c>[player + 0x7978]</c>, firing <c>+0x5d90</c>).</item>
/// <item><see cref="PublicPartyListId"/> (<c>0x0cd</c>, 1.0.1 wire <c>0x0da</c>; reader <c>0x142558fc0</c> →
/// <c>0x1425757a0</c>, case <c>0x142501886</c>): delivers the public party noticeboard list (firing <c>+0x5c90</c>).</item>
/// </list>
/// </summary>
public static class InstancePartyPoe2
{
    /// <summary>S→C 0x0c8 (1.0.1 wire 0x0d5): party invite or party member list state.</summary>
    public const ushort PartyStateId = 0x0c8;

    /// <summary>S→C 0x0c9 (1.0.1 wire 0x0d6): party left, disbanded, or pending invite removed.</summary>
    public const ushort PartyRemovedId = 0x0c9;

    /// <summary>S→C 0x0cb (1.0.1 wire 0x0d8): selected public party disbanded.</summary>
    public const ushort PublicPartyDisbandedId = 0x0cb;

    /// <summary>S→C 0x0cd (1.0.1 wire 0x0da): public party list.</summary>
    public const ushort PublicPartyListId = 0x0cd;

    /// <summary>Wire value for <see cref="PartyState.LocalMemberIndex"/> when the local player is not a member of the
    /// listed party (public party preview).</summary>
    public const byte NotInPartyIndex = 0xff;

    /// <summary>Wire member status in <see cref="PartyStateId"/>. Mapped in 1.0.1 by <c>0x1424ff940</c>: wire 0 → internal
    /// 1 (Invited: adds to pending invitations at <c>[player + 0x7960]</c>, fires HUD invite popup <c>+0x5a90</c> and list
    /// update <c>+0x5a10</c>), wire 1 → internal 2 (Member: fires <c>+0x5b10</c> and sets active party <c>[player + 0x1a8]</c>),
    /// wire 2 → internal 0 (Leader: sets active party <c>[player + 0x1a8]</c>).</summary>
    public enum PartyMemberStatus : byte
    {
        Invited = 0,
        Member = 1,
        Leader = 2,
    }

    public sealed record PartyMember(PartyMemberStatus Status, string AccountName, string CharacterName, byte Flags = 0xff);

    /// <summary>Payload of S→C 0x0c8 (wire 0x0d5). The client reads <paramref name="PartyId"/> twice (before
    /// <paramref name="Description"/> and again after <paramref name="InviteText"/>; writer <c>0x142554820</c> writes the
    /// same u32 BE in both positions).</summary>
    public sealed record PartyState(
        byte Route,
        uint PartyId,
        string Description,
        string InviteText,
        byte LocalMemberIndex,
        byte LootAllocation,
        byte LevelDownscaling,
        byte NotifyChange,
        IReadOnlyList<PartyMember> Members);

    public sealed record PartyRemoved(byte Route, uint PartyId, byte Reason);

    public sealed record PublicPartyDisbanded(byte Route, uint PartyId);

    /// <summary>One entry of S→C 0x0cd (wire 0x0da, element reader <c>0x1425757a0</c>, stride 0x38): u32 BE party id,
    /// 8 raw bytes (id/flags), wstr description, and 5 status bytes (+0x2c..+0x30).</summary>
    public sealed record PublicPartyEntry(uint PartyId, ulong Meta, string Description, byte B2c, byte B2d, byte B2e, byte B2f, byte B30);

    public sealed record PublicPartyList(byte Route, IReadOnlyList<PublicPartyEntry> Entries);

    public static byte[] WritePartyState(PartyState state)
    {
        var w = new LoginWriter()
            .U16(PartyStateId)
            .U8(state.Route)
            .U32(state.PartyId)
            .WStr(state.Description)
            .WStr(state.InviteText)
            .U32(state.PartyId)
            .U8(state.LocalMemberIndex)
            .U8(state.LootAllocation)
            .U8(state.LevelDownscaling)
            .U8(state.NotifyChange)
            .U8(checked((byte)state.Members.Count));
        foreach (var m in state.Members)
            w.U8((byte)m.Status).WStr(m.AccountName).WStr(m.CharacterName).U8(m.Flags);
        return w.ToArray();
    }

    public static PartyState? ReadPartyState(ReadOnlySpan<byte> message)
    {
        if (message.Length < 17) return null;
        var r = new LoginReader(message);
        if (r.U16() != PartyStateId) return null;
        byte route = r.U8();
        _ = r.U32(); // duplicate leading partyId, overwritten by the second u32 BE in 0x142554a30
        string description = r.WStr();
        string inviteText = r.WStr();
        uint partyId = r.U32();
        byte localIndex = r.U8();
        byte lootAllocation = r.U8();
        byte levelDownscaling = r.U8();
        byte notifyChange = r.U8();
        byte count = r.U8();
        var members = new List<PartyMember>(count);
        for (int i = 0; i < count; i++)
        {
            var status = (PartyMemberStatus)r.U8();
            string account = r.WStr();
            string character = r.WStr();
            byte flags = r.U8();
            members.Add(new(status, account, character, flags));
        }
        return !r.Short && r.Position == message.Length
            ? new(route, partyId, description, inviteText, localIndex, lootAllocation, levelDownscaling, notifyChange, members)
            : null;
    }

    public static byte[] WritePartyRemoved(uint partyId, byte reason = 0, byte route = 0) =>
        new LoginWriter().U16(PartyRemovedId).U8(route).U32(partyId).U8(reason).ToArray();

    public static PartyRemoved? ReadPartyRemoved(ReadOnlySpan<byte> message)
    {
        if (message.Length != 8) return null;
        var r = new LoginReader(message);
        return r.U16() == PartyRemovedId ? new(r.U8(), r.U32(), r.U8()) : null;
    }

    public static byte[] WritePublicPartyDisbanded(uint partyId, byte route = 0) =>
        new LoginWriter().U16(PublicPartyDisbandedId).U8(route).U32(partyId).ToArray();

    public static PublicPartyDisbanded? ReadPublicPartyDisbanded(ReadOnlySpan<byte> message)
    {
        if (message.Length != 7) return null;
        var r = new LoginReader(message);
        return r.U16() == PublicPartyDisbandedId ? new(r.U8(), r.U32()) : null;
    }

    public static byte[] WritePublicPartyList(PublicPartyList list)
    {
        var w = new LoginWriter().U16(PublicPartyListId).U8(list.Route).U16(checked((ushort)list.Entries.Count));
        foreach (var e in list.Entries)
            w.U32(e.PartyId).RawU64(e.Meta).WStr(e.Description).U8(e.B2c).U8(e.B2d).U8(e.B2e).U8(e.B2f).U8(e.B30);
        return w.ToArray();
    }

    public static PublicPartyList? ReadPublicPartyList(ReadOnlySpan<byte> message)
    {
        if (message.Length < 5) return null;
        var r = new LoginReader(message);
        if (r.U16() != PublicPartyListId) return null;
        byte route = r.U8();
        ushort count = r.U16();
        var entries = new List<PublicPartyEntry>(count);
        for (int i = 0; i < count; i++)
        {
            uint partyId = r.U32();
            ulong meta = r.RawU64();
            string description = r.WStr();
            entries.Add(new(partyId, meta, description, r.U8(), r.U8(), r.U8(), r.U8(), r.U8()));
        }
        return !r.Short && r.Position == message.Length ? new(route, entries) : null;
    }
}
