using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The town portal of an area that has a camp and no parent town: it leads to the camp inside the area (env <c>Game_POE2_CAMP_PORTAL</c>, on unless "0").
/// Recorded on the official server in G2_1 (29 Dec 2026, 1.0.1, two uses): the cast is the usual one; at its contact a portal of type 5 (Camp Teleport) opens beside the player and names the
/// camp's portal, without a list (0xb2). 0.2 s after it is taken the player is moved (0x1dd) to the first TownPortal marker of the camp, where the second portal opens in the same frame, with
/// the owner's name. Taking that one closes it and moves the player back to the first, which closes 0.4 s later. A closed portal is removed about 0.9 s after its closing began.
/// <para>The client's room files place such markers in G2_1, G3_1 and G5_1 (in every level looked at); that the other two work as G2_1 is inferred from that. G1_1, G4_ship and G6_7
/// have none, and no portal opens there (<see cref="Poe2TownPortals.ClientKnowsTown"/>).</para>
/// <para>Ours: a new cast removes the pair that stands, leaving the area forgets it, and the camp's portal is always at the first marker (the second official one stood at the second marker,
/// the used one still being at the first). The messages 0xeb, 0x2fe and 0x1fc around a use are not sent, nor the entries area_level, 0xbfb499ed and 0xe946454e of
/// each portal. That monsters notice a player in the camp from less far (player_low_aggro) is told to the client only.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether such an area's portal leads to its camp.</summary>
    public static bool CampPortalOn { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_CAMP_PORTAL") != "0";

    // Seconds, as recorded: from the use to the move, from the way back to the first portal's closing, and until a closed one is gone.
    private const double CampMoveAfter = 6 * FrameMs / 1000.0, FieldClosesAfter = 0.43, ClosedStays = 0.9;

    // Field: beside the cast. Camp: at the marker, told with the first way there. Moving: a use is on its way; Over: the way back was taken.
    private sealed class CampPair(StandingPortal field, StandingPortal camp)
    {
        public readonly StandingPortal Field = field, Camp = camp;
        public bool CampStands, Moving, Over;
    }

    private CampPair? _campPair;

    // Recorded with each move: how many such ways she has taken (from 1), and in the camp the buff player_low_aggro (BuffDefinitions 2345) with its stat at 75, gone on the way back.
    private const uint WaysTakenStat = 4293, LowAggroStat = 11356;
    private const ushort LowAggroRow = 2345;
    private int _campWays;
    private ushort? _lowAggro;

    private IEnumerable<byte[]> LowAggro(bool on)
    {
        if (_lowAggro is { } had) yield return InFrame(InstanceBuffsPoe2.RemoveBuff(PlayerId, had), 0xfffffffe, 0);
        else if (!on) yield break;
        _lowAggro = on ? NextBuffInstance(PlayerId) : null;
        if (_lowAggro is { } instance) yield return InFrame(InstanceBuffsPoe2.AddBuff(PlayerId, instance, LowAggroRow), 0xfffffffe, 0);
        yield return InFrame(InstanceCombatPoe2.StatsUpdate(PlayerId, [(LowAggroStat, on ? 75 : 0)]), 0xfffffffe, 0);
    }

    // Where the portal of this area leads when it is no town: the camp's first marker.
    private (int X, int Y, float Rotation)? CampSpot =>
        CampPortalOn && _area is { Town: false } area && !Poe2TownPortals.ClientKnowsTown(area) ? TownPortalSpot : null;

    /// <summary>The camp's portal pair of this area: the one beside the cast and, once it stands, the one in the camp.</summary>
    public (uint Field, uint? Camp)? CampPortals
    {
        get { lock (_lock) return _campPair is { } c ? (c.Field.Id, c.CampStands ? c.Camp.Id : null) : null; }
    }

    // The portal a click means, of the usual kind or of the pair.
    private StandingPortal? PortalOf(uint id) =>
        _portal is { } p && p.Id == id ? p
        : _campPair is { Moving: false, Over: false } c ? c.Field.Id == id ? c.Field : c.CampStands && c.Camp.Id == id ? c.Camp : null : null;

    private IEnumerable<byte[]> OpenCampPortal((int X, int Y) at, (int X, int Y, float Rotation) camp)
    {
        if (_campPair is { } old)
        {
            _campPair = null;
            yield return InstanceProtocolPoe2.RemoveObject(old.Field.Id);
            if (old.CampStands) yield return InstanceProtocolPoe2.RemoveObject(old.Camp.Id);
            foreach (var m in LowAggro(on: false)) yield return m;
        }
        ushort here = _area!.Hash;
        var pair = _campPair = new(new(NewObjectId(), at.X, at.Y, here, Back: false), new(NewObjectId(), camp.X, camp.Y, here, Back: true));
        PortalLog?.Invoke($"camp portal 0x{pair.Field.Id:x} opens at ({at.X}, {at.Y}) of {_area.Id}, to the camp at ({camp.X}, {camp.Y})");
        yield return CampPortalCreated(pair.Field, pair.Camp.Id, null);
    }

    private static byte[] CampPortalCreated(StandingPortal p, uint partner, string? owner) =>
        InstanceProtocolPoe2.CreateObject(p.Id, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
            new PortalObjectPoe2(p.X, p.Y, PortalObjectPoe2.CampTeleport, Look: PortalObjectPoe2.Opening) { Partner = partner, InCamp = p.Back, Owner = owner }.Blob());

    // Reached: the use now, the move six frames later.
    private IEnumerable<byte[]> TakeCampPortal(CampPair c, StandingPortal p, double now)
    {
        c.Moving = true;
        if (p.Back)
        {
            c.Over = true;
            foreach (var m in PortalObjectPoe2.Closes(p.Id)) yield return m;
            Schedule(now + ClosedStays, _ => Gone(c, p));
        }
        Schedule(now + CampMoveAfter, t => MoveByCampPortal(c, p, t));
    }

    private IEnumerable<byte[]> MoveByCampPortal(CampPair c, StandingPortal from, double now)
    {
        c.Moving = false;
        bool taken = _campPair == c && LeavingTo is null && _playerLife > 0;
        var to = from.Back ? c.Field : c.Camp;
        if (taken)
        {
            PortalLog?.Invoke($"through the camp portal 0x{from.Id:x} to ({to.X}, {to.Y})");
            yield return InFrame(InstanceCombatPoe2.StatsUpdate(PlayerId, [(WaysTakenStat, ++_campWays)]), 0xfffffffe, 0);
            foreach (var m in TakeInAreaTransition((to.X, to.Y), now)) yield return m;
            foreach (var m in LowAggro(on: !from.Back)) yield return m;
        }
        if (from.Back) Schedule(now + FieldClosesAfter, t => CloseField(c, t));
        else if (taken && !c.CampStands)
        {
            c.CampStands = true;
            yield return CampPortalCreated(c.Camp, c.Field.Id, PortalCharacter);
        }
    }

    private IEnumerable<byte[]> CloseField(CampPair c, double now)
    {
        if (_campPair != c || LeavingTo is not null) return [];
        Schedule(now + ClosedStays, _ => Gone(c, c.Field));
        return PortalObjectPoe2.Closes(c.Field.Id);
    }

    private IEnumerable<byte[]> Gone(CampPair c, StandingPortal p)
    {
        if (_campPair != c || LeavingTo is not null) return [];
        if (p.Back) c.CampStands = false;
        else _campPair = null;
        return [InstanceProtocolPoe2.RemoveObject(p.Id)];
    }
}
