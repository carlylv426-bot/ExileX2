using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The town portal (PORTING-POE2.md, "Town portal"; <see cref="TownPortalPoe2"/>, <see cref="Poe2TownPortals"/>).
/// <list type="bullet">
/// <item>The HUD's "Create a Portal to Town" (C→S 0xd0), which costs nothing, or a Portal Scroll used from the main inventory
/// (C→S 0x70; one is spent; only old saves hold any) outside a town: the player casts BasicTownPortal (S→C 0x1c8, skill <see cref="TownPortalPoe2.CastSkillId"/>)
/// and at its contact (1.5 s), unless a dodge roll, a stun or a death has ended the cast before, a portal opens beside the player (0x2f7 MultiplexPortal, then 0xb2 with the act's town),
/// replacing the character's previous one.</item>
/// <item>The town shows the portal back at its first TownPortal marker (0xb2 with the area it came from).</item>
/// <item>A click on a portal (C→S 0x1a5 on its object) walks there; then the field portal leads to the town, arriving by
/// the portal back, and the portal back leads into the same instance, arriving at the portal, which closes.</item>
/// <item>Entering the portal's own area and instance again (by waypoint, by an exit) shows it standing.</item>
/// </list>
/// The 0xb2 list goes into the client's frame behind the one that creates the portal: a list in the same read as the create is lost
/// (PoE1's 0x8f, live 2026-11-12). A portal that already stands is listed once before its create too, so it shows idle
/// instead of playing its opening.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether the town portal is served (Game_POE2_TOWN_PORTAL, on unless 0). Off, C→S 0xd0 is framed and
    /// ignored as before.</summary>
    public bool TownPortalOn { get; init; }

    /// <summary>Whether the portal waits for the BasicTownPortal cast (the 0x1c8 and its 1.5 s contact; on unless
    /// Game_POE2_PORTAL_CAST=0); off, the portal opens at once.</summary>
    public bool TownPortalCast { get; init; } = true;

    /// <summary>The MultiplexPortal type the portals are created with (Game_POE2_PORTAL_TYPE, default 1 Player, PoE1's
    /// Portal Scroll portal; 5 is "Camp Teleport", labelled with the area and the owner).</summary>
    public byte TownPortalType { get; init; } = PortalObjectPoe2.PlayerPortal;

    /// <summary>Whether the portal back in the town has type 2 (Town), as recorded on the official server at each of ten arrivals (29 Dec 2026, 1.0.1; the field's has type 1): env
    /// <c>Game_POE2_PORTAL_BACK_TYPE</c>, on unless "0". A type set by Game_POE2_PORTAL_TYPE is for both.</summary>
    public static bool BackPortalOfTown { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_PORTAL_BACK_TYPE") != "0";

    /// <summary>The portals' owner: the name the client's portal list gets.</summary>
    public string? PortalCharacter { get; init; }

    /// <summary>What the portals are kept by (<see cref="Poe2TownPortals"/>): the character's id, else its name.</summary>
    public string? PortalKey { get => field ?? PortalCharacter; init; }

    /// <summary>This area's instance (Auth's id): the portal opened here leads back into it.</summary>
    public ulong PortalInstance { get; init; }

    /// <summary>Where the portal back stands in this area when it is a town (its first TownPortal marker), or null.</summary>
    public (int X, int Y, float Rotation)? TownPortalSpot { get; init; }

    /// <summary>Town portal lines for the Gateway's log.</summary>
    public Action<string>? PortalLog { get; set; }

    /// <summary>The portal the player is leaving through (set with the change area): the instance to enter (0: any) and
    /// where to arrive (null: by the destination's portal back), else null.</summary>
    public PortalTravel? LeavingByPortal { get; private set; }

    /// <summary>A transfer through a portal: the destination's <paramref name="Instance"/> (0 for the default choice) and
    /// the cell to arrive at (null: by the town's portal back).</summary>
    public sealed record PortalTravel(ulong Instance, (int X, int Y)? ArriveAt);

    /// <summary>PortalBase.ot's Positioned object_size and its InteractionAction's interaction_distance_override.</summary>
    public const int PortalObjectSize = 1, PortalInteractionDistance = 20;

    /// <summary>Cells from a portal that are always within its interaction's range.</summary>
    public const int PortalReach = 2;

    /// <summary>Seconds to wait after removing a standing portal during a live cosmetic swap before spawning the new one,
    /// so any world-space <c>@orphan</c> particles from the previous portal finish fading out without overlapping.</summary>
    public const double PortalSwapFadeSeconds = 2.5;

    // A portal back holds the open portal it was shown for.
    private sealed record StandingPortal(uint Id, int X, int Y, ushort LeadsTo, bool Back, Poe2TownPortals.Open? Open = null,
        ushort Variation = 0, string? Model = null, float Rotation = 0);

    private StandingPortal? _portal;
    private (double DueAt, StandingPortal Next)? _pendingPortalSwap;
    private double _portalClock;
    private double? _portalContactAt;
    private bool _portalEntered;
    // Started: the 0x1c8 the client walks by, as the exit's (PendingExit).
    private (uint Id, GroundWay Way, byte[] Started)? _portalWalk;

    /// <summary>The portal standing in this area for the player (its object id, cell, where it leads), or null.</summary>
    public (uint Id, int X, int Y, ushort LeadsTo)? TownPortal
    {
        get { lock (_lock) return _portal is { } p ? (p.Id, p.X, p.Y, p.LeadsTo) : null; }
    }

    // Whether the cast is the player's action at `t`: a roll or a stun ends it, and a cast that was cut opens nothing.
    private bool PortalCasting(double t) => _playerAction is { SkillId: TownPortalPoe2.CastSkillId } cast && t < cast.End;

    private IReadOnlyList<byte[]>? HandleTownPortal(ReadOnlySpan<byte> message, double now)
    {
        if (!TownPortalOn) return null;
        if (TownPortalPoe2.IsCreate(message)) return BeginTownPortal(now, scroll: null);
        if (InstanceFlasksPoe2.ReadUseFlask(message) is { } use && IsBag(use.InventoryId)
            && _mainInventory.Find(use.ItemId) is { } item
            && _itemTypesByHash.GetValueOrDefault(item.Item.TypeHash)?.Id == TownPortalPoe2.PortalScrollType)
            return BeginTownPortal(now, scroll: item.Id);
        if (InstanceSkillsPoe2.ReadUseSkill(message, out _) is { TargetId: { } target } click && PortalOf(target) is { } p)
            return BeginPortalWalk(p, click, now);
        return null;
    }

    // 0xd0 or a Portal Scroll: the cast, the portal at its contact.
    private IReadOnlyList<byte[]> BeginTownPortal(double now, uint? scroll)
    {
        string how = scroll is null ? "0xd0" : "Portal Scroll";
        if (CampLocked || LeavingTo is not null || _playerLife <= 0 || !TownPortalCast && _portalContactAt is not null) return [];
        if (PortalCasting(now) && _playerAction!.Start + TownPortalPoe2.CastLockSeconds - now is > 0 and var left)
        {
            PortalLog?.Invoke($"{how}: ignored, the cast is still locked ({left:0.00} s left)");
            return [];
        }
        string? leadsTo = CampSpot is not null ? "the camp" : Poe2TownPortals.TownFor(_area, _waypoints)?.Id;
        if (leadsTo is null)
        {
            PortalLog?.Invoke($"{how}: no portal from {_area?.Id ?? "this area"} (a town, an area without a parent town in the client, or no town of its act is served)");
            return [];
        }
        var sent = new List<byte[]>();
        if (scroll is { } id && _mainInventory.Take(id, 1) is { } taken)
        {
            sent.Add(taken);
            ItemsChanged();
        }
        CancelAttack(now);
        EndObjectWalks(now);
        _portalWalk = null;   // one already due too
        var (x, y) = Walk.Cell(now);
        Walk.Place(x, y, now);
        _portalContactAt = now + (TownPortalCast ? TownPortalPoe2.ContactSeconds : 0);
        PortalLog?.Invoke($"{how}: casting a portal to {leadsTo} at ({x}, {y})");
        if (TownPortalCast)
        {
            // An action like any other to the queue (ActionLocks): what is pressed during it waits, and the player stands.
            InterruptPlayerAction(now);
            _attackFreeAt = now + TownPortalPoe2.CastSeconds;
            NoteActionTiming(TownPortalPoe2.CastSkillId, now, TownPortalPoe2.CastSeconds);
            sent.Add(StartPlayerAction(x, y, x, y, TownPortalPoe2.CastSkillId, MonsterActionFlags));
        }
        return sent;
    }

    // A click on the portal: the approach (the use's echo with the portal as its target), the transfer when it is reached.
    private IReadOnlyList<byte[]> BeginPortalWalk(StandingPortal p, UseSkillPoe2 use, double now)
    {
        if (LeavingTo is not null || _playerLife <= 0) return [];
        CancelAttack(now);
        EndObjectWalks(now);
        (_approach, _held) = (null, null);
        var from = Walk.Cell(now);
        var started = StartPlayerAction(from.X, from.Y, p.X, p.Y, use.SkillId, use.Flags, p.Id);
        _portalWalk = (p.Id, WayInto(from, (p.X, p.Y),
            cell => InInteractionRange(cell, (p.X, p.Y), PortalObjectSize, PortalInteractionDistance), now), started);
        return [started];
    }

    // A move or another action drops the approach to a portal, the walk estimate where it has brought the player by now
    // (as CancelPickup).
    private void CancelPortalWalk(double now)
    {
        if (_portalWalk is not { } w || now >= w.Way.Arrive) return;
        PlaceOn(w.Way, now);
        _portalWalk = null;
    }

    private IEnumerable<byte[]> TownPortalTick(double now)
    {
        if (!TownPortalOn) yield break;
        _portalClock = now;
        if (!_portalEntered)
        {
            _portalEntered = true;
            foreach (var m in StandingPortalOnEntry(now)) yield return m;
        }
        if (_portalContactAt is { } at && now >= at)
        {
            _portalContactAt = null;
            if (TownPortalCast && !PortalCasting(at)) PortalLog?.Invoke("the cast was cut before its contact: no portal");
            else foreach (var m in OpenTownPortal(now)) yield return m;
        }
        if (_pendingPortalSwap is { } swap && now >= swap.DueAt)
        {
            _pendingPortalSwap = null;
            if (LeavingTo is null && _playerLife > 0)
            {
                var next = swap.Next;
                _portal = next;
                byte look = next.Back ? PortalObjectPoe2.Standing : PortalObjectPoe2.Opening;
                if (next.Back) yield return ListPortal(next);
                yield return InstanceProtocolPoe2.CreateObject(next.Id, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
                    new PortalObjectPoe2(next.X, next.Y, PortalTypeOf(next), next.Rotation, Look: look, Model: next.Model).Blob());
                ScheduleBehindThis(() => _portal == next ? [ListPortal(next)] : []);
            }
        }
        if (_portalWalk is not { } w) yield break;
        if (_playerLife <= 0 || PlayerStunBlocks(now))
        {
            _portalWalk = null;
            yield break;
        }
        PlaceOn(w.Way, now);
        if (now >= w.Way.Arrive)
        {
            _portalWalk = null;
            if (_playerLife > 0 && PortalOf(w.Id) is { } p)
            {
                if (_campPair is { } pair && (p == pair.Field || p == pair.Camp))
                {
                    if (LeavingTo is null && Reached(w.Way, (p.X, p.Y), PortalObjectSize, PortalInteractionDistance))
                        foreach (var m in TakeCampPortal(pair, p, now)) yield return m;
                    yield break;
                }
                if (Reached(w.Way, (p.X, p.Y), PortalObjectSize, PortalInteractionDistance) && TakePortal(p) is { } change) yield return change;
            }
        }
    }

    // The portal the character has open, on entering: in its own area and instance it stands again; in the town it
    // leads to, the portal back stands at the town's marker.
    private IEnumerable<byte[]> StandingPortalOnEntry(double now)
    {
        if (Poe2TownPortals.Of(PortalKey) is not { } open || _area is null) yield break;
        StandingPortal p;
        if (open.Area == _area.Hash && !_area.Town && !Poe2TownPortals.ClientKnowsTown(_area))
        {
            // Opened before there was the rule: the client would end on it at every entry.
            Poe2TownPortals.Close(PortalKey, open);
            PortalLog?.Invoke($"the town portal at ({open.X}, {open.Y}) is closed: the client knows no parent town of {_area.Id}");
            yield break;
        }
        string? model = open.Model ?? PortalModel(open.Variation);
        if (open.Area == _area.Hash && open.Instance == PortalInstance && !_area.Town)
            p = new(NewObjectId(), open.X, open.Y, open.Town, Back: false, Variation: open.Variation, Model: model, Rotation: FieldPortalTurn);
        else if (open.Town == _area.Hash && TownPortalSpot is { } spot)
            p = new(NewObjectId(), spot.X, spot.Y, open.Area, Back: true, open, Variation: open.Variation, Model: model, Rotation: spot.Rotation);
        else yield break;
        _portal = p;
        PortalLog?.Invoke($"{(p.Back ? "the portal back" : "the town portal")} 0x{p.Id:x} stands at ({p.X}, {p.Y}), to 0x{p.LeadsTo:x4}"
            + (p.Variation != 0 ? $", variation {p.Variation}" : ""));
        yield return ListPortal(p);   // before its create: it shows idle, not opening
        yield return InstanceProtocolPoe2.CreateObject(p.Id, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
            new PortalObjectPoe2(p.X, p.Y, PortalTypeOf(p), p.Rotation, Model: p.Model).Blob());
        ScheduleBehindThis(() => _portal == p ? [ListPortal(p)] : []);
    }

    private (int X, int Y) BesideHer(double now)
    {
        var (px, py) = Walk.Cell(now);
        return _walkable is { } walkable && !walkable(px + 3, py) ? (px, py) : (px + 3, py);
    }

    // The cast's contact: the portal beside the player (3 cells east when walkable, as PoE1's), the old one closed.
    private IEnumerable<byte[]> OpenTownPortal(double now)
    {
        if (LeavingTo is null && _playerLife > 0 && CampSpot is { } camp)
        {
            foreach (var m in OpenCampPortal(BesideHer(now), camp)) yield return m;
            yield break;
        }
        if (LeavingTo is not null || _playerLife <= 0 || _area is null || PortalKey is not { } key
            || Poe2TownPortals.TownFor(_area, _waypoints) is not { } town) yield break;
        _pendingPortalSwap = null;
        if (_portal is { } old)
        {
            yield return InstanceMovementPoe2.Teleport(old.Id, 0, 0);
            yield return TownPortalPoe2.List([new(old.Id, 0)]);
            yield return InstanceProtocolPoe2.RemoveObject(old.Id);
            _portal = null;
        }
        var (x, y) = BesideHer(now);
        ushort variation = ResolvePortalVariation();
        string? model = PortalModel(variation);
        var p = new StandingPortal(NewObjectId(), x, y, town.Hash, Back: false, Variation: variation, Model: model, Rotation: FieldPortalTurn);
        _portal = p;
        Poe2TownPortals.Set(key, new(_area.Hash, PortalInstance, x, y, town.Hash)
        {
            FromMap = MapRun is null ? null : new(MapRun),
            Variation = variation,
            Model = model,
        });
        PortalLog?.Invoke($"town portal 0x{p.Id:x} opens at ({x}, {y}) of {_area.Id} instance {PortalInstance}, to {town.Id}"
            + (variation != 0 ? $", variation {variation}" : ""));
        yield return InstanceProtocolPoe2.CreateObject(p.Id, InstanceEntities.ObjectTypeHash(PortalObjectPoe2.MetadataPath),
            new PortalObjectPoe2(x, y, TownPortalType, FieldPortalTurn, Look: PortalObjectPoe2.Opening, Model: model).Blob());
        ScheduleBehindThis(() => _portal == p ? [ListPortal(p)] : []);
    }

    // Live swap of a standing portal's cosmetic: teleport the old portal off-screen and remove it immediately, then spawn
    // the fresh portal after PortalSwapFadeSeconds so detached world-space @orphan particles from the previous portal
    // never overlap the new one. Rapid picks during the fade window update the pending portal without stacking objects.
    private IEnumerable<byte[]> ReplaceStandingPortal(ushort nextVar)
    {
        string? nextModel = PortalModel(nextVar);
        if (_portal is { } standing)
        {
            if (nextVar == standing.Variation) yield break;
            var open = UpdateOpenPortalCosmetic(standing.Back, standing.Open, nextVar, nextModel);
            var next = standing with { Id = NewObjectId(), Open = open, Variation = nextVar, Model = nextModel };
            _portal = null;
            if (_portalWalk is { } w && w.Id == standing.Id) _portalWalk = null;
            _pendingPortalSwap = (_portalClock + PortalSwapFadeSeconds, next);
            CosmeticLog?.Invoke($"portal 0x{standing.Id:x} -> 0x{next.Id:x} (in {PortalSwapFadeSeconds:0.0}s): variation {nextVar}");
            yield return InstanceMovementPoe2.Teleport(standing.Id, 0, 0);
            yield return TownPortalPoe2.List([new(standing.Id, 0)]);
            yield return InstanceProtocolPoe2.RemoveObject(standing.Id);
        }
        else if (_pendingPortalSwap is { } pending && nextVar != pending.Next.Variation)
        {
            var open = UpdateOpenPortalCosmetic(pending.Next.Back, pending.Next.Open, nextVar, nextModel);
            var next = pending.Next with { Open = open, Variation = nextVar, Model = nextModel };
            _pendingPortalSwap = (pending.DueAt, next);
            CosmeticLog?.Invoke($"portal swap updated -> 0x{next.Id:x}: variation {nextVar}");
        }
    }

    private Poe2TownPortals.Open? UpdateOpenPortalCosmetic(bool back, Poe2TownPortals.Open? open, ushort variation, string? model)
    {
        if (!back && PortalKey is { } key && Poe2TownPortals.Of(key) is { } current)
        {
            var updated = current with { Variation = variation, Model = model };
            Poe2TownPortals.Set(key, updated);
            return updated;
        }
        if (back && open is not null && PortalKey is { } backKey && Poe2TownPortals.Of(backKey) == open)
        {
            var updated = open with { Variation = variation, Model = model };
            Poe2TownPortals.Set(backKey, updated);
            return updated;
        }
        return open;
    }

    // The type a portal is made as: the one back is the town's own.
    private byte PortalTypeOf(StandingPortal p) =>
        p.Back && BackPortalOfTown && TownPortalType == PortalObjectPoe2.PlayerPortal ? PortalObjectPoe2.TownPortal : TownPortalType;

    private string? PortalModel(ushort variation) => CosmeticLooks?.PortalAo(variation);

    private ushort ResolvePortalVariation()
    {
        if (CosmeticLooks is not { } table) return 0;
        var worn = WornEntries().Select(w => (w.Slot, w.Hash, w.Option)).ToList();
        ushort variation = table.PortalVariation(worn, _ownedMtx, _random, _stickyRandomPortal);
        if (worn.Any(w => w.Slot == Poe2CosmeticLooks.PortalSlot && w.Hash == 0 && Poe2CosmeticLooks.IsStickyRandomPortalOption(w.Option)))
            _stickyRandomPortal = variation;
        return variation;
    }

    // How a player's portal in the field is turned: recorded "DFEDAF40", 7/4 pi.
    private static float FieldPortalTurn => ObjectTurnsTold ? (float)(7 * Math.PI / 4) : 0;

    private byte[] ListPortal(StandingPortal p) =>
        TownPortalPoe2.List([new(p.Id, p.LeadsTo, PortalCharacter ?? "", Variation: p.Variation, Style: 0)]);

    // Through the portal: the field's leads to the town (arriving by its portal back), the town's back into the
    // instance it was opened in, at the portal, which then closes.
    private byte[]? TakePortal(StandingPortal p)
    {
        if (LeavingTo is not null) return null;
        if (p.Back)
        {
            // Only the click that closes it goes through. A portal taken or replaced since it was shown here, also by one
            // in another instance of the same area, leads nowhere and leaves the character's new portal open.
            if (p.Open is not { } open) return null;
            if (open.FromMap is not null || Poe2Areas.EndgameAreas.Any(a => a.Hash == open.Area))
            {
                if (!EndgameOn || EndgameCharacter is not { } who ||
                    Poe2Endgame.TakePortal(who, fromTown: (PortalKey, open)) is not { } map) return null;
                EnteringMap = map;
            }
            else if (!Poe2TownPortals.Close(PortalKey, open)) return null;
            (LeavingTo, LeavingAtWaypoint, LeavingByPortal) = (open.Area, false, new PortalTravel(open.Instance, (open.X, open.Y)));
            // Into the open map as /atlas enter does: its instance now, or the same level again when that one expired
            // (the Gateway's TransferPoe2Map).
            PortalLog?.Invoke($"back through the portal to 0x{open.Area:x4} instance {open.Instance} at ({open.X}, {open.Y}); the portal closes");
        }
        else
        {
            (LeavingTo, LeavingAtWaypoint, LeavingByPortal) = (p.LeadsTo, false, new PortalTravel(0, null));
            PortalLog?.Invoke($"through the town portal to 0x{p.LeadsTo:x4}");
        }
        return InstanceProtocolPoe2.ChangeArea(LeavingTo!.Value);
    }
}
