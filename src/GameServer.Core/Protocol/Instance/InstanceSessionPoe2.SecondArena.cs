using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The change of a fight that goes on in another arena (<see cref="BossPhasePoe2.Arena"/>): Jamanra, the Abomination cuts the Dreadnought in two and the
/// fight goes on in the sand. The deck is two objects the server sends (<see cref="Poe2SecondArena.Deck"/>); the core that shakes and crashes with it is the
/// client's own (CaravanBoss.ot: no_serialise). The cut, its event break_cart, the Functions and the deck's states are the client's; what the official server
/// sends, and when, was never recorded: the order here is ours.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    // His fade_out: FadeToBlack( 0, 3000, 6000 ). She is moved while all is black; he acts again with the picture half back. The last two are ours.
    private const double ArenaBlackSeconds = 3, ArenaMovedAfter = 1, ArenaRestSeconds = 6;

    // How far from the telepad he stands (ours: the room names no place of his), and for how long she may be out of the arena before he starts over.
    private const double ArenaStandsOff = 30, ArenaLeftSeconds = 1;

    private double _unharmedUntil = double.NegativeInfinity;

    // The client has lost the first arena: only loading the area again brings it back.
    private bool _arenaLost;

    /// <summary>Whether the i-th boss fights in his second arena now (tests, the log).</summary>
    public bool InSecondArena(int i) { lock (_lock) return _bosses.TryGetValue(i, out var b) && b.InSecondArena; }

    private bool ChangesArena(BossPhasePoe2 phase) => Poe2SecondArena.Enabled && phase.Arena is { } a && Telepads.ContainsKey(a.Telepad);

    // From the phase's beginning: he cuts (nobody can hurt him, nor anything her), the deck breaks, the picture goes black, both are moved, the fight goes on.
    private IEnumerable<byte[]> ChangeArena(int i, BossState b, BossArenaChangePoe2 change, (int X, int Y) player, double now)
    {
        var ctx = Context(i);
        double pace = Math.Max(0.5, MonsterActionSpeed(i, now)), black = now + change.BlackAfter / pace, moved = black + ArenaMovedAfter, goesOn = black + ArenaRestSeconds;
        foreach (var m in ctx.Action(change.Effect, player, now, goesOn - now)) yield return m;
        ctx.Untargetable(goesOn - now, now);
        _unharmedUntil = Math.Max(_unharmedUntil, black + ArenaBlackSeconds);
        ctx.Schedule(now + change.BreaksAfter / pace, _ =>
        {
            _arenaLost = true;
            return [.. CallBossFunction(i, change.Breaks), .. BreakDeck()];
        });
        ctx.Schedule(black, _ => CallBossFunction(i, change.FadesOut));
        ctx.Schedule(moved, t => MoveToArena(i, b, change, t));
    }

    // ArenaCart.ot: has_exploded 1 puts the damaged hull in place of the whole one, stop_all_dreadnought_movement 1 ends the ride through the sand.
    private IEnumerable<byte[]> BreakDeck() =>
    [
        .. SetObjectState(ObjectOf(Poe2SecondArena.Deck), "has_exploded", 1),
        .. SetObjectState(ObjectOf(Poe2SecondArena.Deck), "stop_all_dreadnought_movement", 1),
        .. SetObjectState(ObjectOf(Poe2SecondArena.DeckFront), "has_exploded", 1),
    ];

    private IEnumerable<byte[]> CallBossFunction(int i, string name) =>
        Poe2ClientFunctions.Of(_monsters[i].VarietyId, name) is { } function ? CallClientFunction(MonsterId(i), function) : [];

    private List<byte[]> MoveToArena(int i, BossState b, BossArenaChangePoe2 change, double now)
    {
        if (_playerLife <= 0 || LeavingTo is not null) return [];
        b.InSecondArena = true;
        var sent = new List<byte[]>(SetBossState(i, change.State, 1));
        // What he had thrown stays behind; his daemons are gone, the monsters he called come along.
        _monsterShots.RemoveAll(shot => shot.Monster == i || b.Woken.Contains(shot.Monster));
        foreach (int k in b.Woken.Where(_daemons.Contains).ToList()) sent.AddRange(ReleaseDaemon(k, now));
        CutPlayerAction(now);
        sent.AddRange(TakeInAreaTransition(Telepads[change.Telepad], now));
        var place = StandsBefore(i, Walk.Cell(now), now);
        sent.Add(StandBossAt(i, place, now));
        foreach (int k in b.Woken.Where(k => !_dormant[k] && MonsterAlive(k)).ToList()) sent.Add(StandBossAt(k, StandingCell(k, place, now), now));
        return sent;
    }

    // Open ground some way off with nothing between: the way the arena is deepest first.
    private (int X, int Y) StandsBefore(int i, (int X, int Y) player, double now)
    {
        for (double r = ArenaStandsOff; r >= 10; r -= 10)
            foreach (int degrees in (int[])[90, 45, 135, 0, 180, -45, -135, -90])
            {
                double a = degrees * Math.PI / 180;
                var cell = (player.X + (int)Math.Round(Math.Cos(a) * r), player.Y + (int)Math.Round(Math.Sin(a) * r));
                if (WalkableCell(cell.Item1, cell.Item2) && StraightWay(player, cell)) return cell;
            }
        return StandingCell(i, player, now);
    }

    // She is no longer in the arena he fights in (a checkpoint's travel): nothing leads back there, so he starts over in the first.
    private bool LeftSecondArena(BossState b, (int X, int Y) player, double now)
    {
        if (!b.InSecondArena) return false;
        if (b.Script.Phases.FirstOrDefault(p => p.Arena is not null)?.Arena is not { } a || Poe2SecondArena.Within(Telepads, a.Telepad, player)) { b.OutSince = double.NaN; return false; }
        if (double.IsNaN(b.OutSince)) b.OutSince = now;
        return now - b.OutSince >= ArenaLeftSeconds;
    }
}
