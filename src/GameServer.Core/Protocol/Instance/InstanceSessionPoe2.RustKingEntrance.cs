using GameServer.Core.Protocol.Login;
using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The Rust King comes out of the heap of rust beside the last obelisk (<see cref="Poe2QuestObjects.RustKingSpot"/>). Recorded on the official server, 28 Dec, 1.0.1 (its times
/// again on 27 Dec): the click tells the heap that it is transitioned, by which the client plays <c>emerge_01</c> and his line, and creates him at its cell in the same frame, hidden and
/// out of the fight. Nothing more is sent until the clip is over; then the heap goes, he is shown with his life bar, and his first attack is ordered three frames later.
/// <para>Inferred: that he is hidden by <c>pre_emerge_hidden</c> and <c>hidden_monster</c> from his creation on (the record itself was not kept, only that both end).</para>
/// <para>Not built: the marker 30 cells before him to which he walks in those three frames.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>On; <c>Game_POE2_RUST_KING_ENTRANCE=0</c>: no heap, he stands there with the click.</summary>
    public static bool RustKingEntrance { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_RUST_KING_ENTRANCE") != "0";

    /// <summary>The length of the heap's <c>emerge_01</c> (its rig.amd). Recorded: 10.000 and 9.991 s from the click to his appearance, the first frame after its end.</summary>
    public const double RustKingEmergeSeconds = 9.983;

    // Recorded: from his appearance to his bar's first_aggro, the taper and the first attack's order, all in one frame.
    private const double RustKingFightsAfter = 0.096;

    // The King who is still coming out, or -1; and the one who has, until his fight begins.
    private int _emergingKing = -1, _emergedKing = -1;

    // The heap of rust at a King's cell, or -1.
    private int RustHeapOf(int king) => !RustKingEntrance || !_bosses.ContainsKey(king) ? -1 : Array.FindIndex(_objects, o => !o.LeftTheWorld && o.TransitionState == 1
        && string.Equals(o.TypePath, Poe2QuestObjects.RustKingSpot, StringComparison.OrdinalIgnoreCase)
        && Distance((o.GridX, o.GridY), (_monsters[king].Object.GridX, _monsters[king].Object.GridY)) < 2);

    private IEnumerable<byte[]> RustKingEmerges(int king, int heap, double now)
    {
        foreach (var m in SetQuestFlags([Poe2QuestTriggers.RustKingActive])) yield return m;
        var b = _bosses[king];
        var plain = b.Object;
        var hides = Buffs.Find("hidden_monster");
        b.Object = plain with { ExtraStats = [.. plain.ExtraStats, .. HiddenStats.Select(s => (s, 1))], Buffs = hides is null ? [] : [(HelperHiddenNumber, hides)] };
        _emergingKing = king;
        foreach (var m in WakeDormant(king, (plain.GridX, plain.GridY), now, emerge: false)) yield return m;
        b.Object = b.Object with { ExtraStats = plain.ExtraStats, Buffs = plain.Buffs };
        // Shown once, he is so after a lost fight too: the heap he came out of is gone.
        b.Initial = b.Object.WithState("pre_emerge_hidden", 0);
        _monsterStates[king].Aggro = false;
        MakeUntargetable(king, double.PositiveInfinity, now);
        BossBusy(king, now + RustKingEmergeSeconds + RustKingFightsAfter);

        var before = _objects[heap];
        _objects[heap] = before with { TransitionState = 2 };
        foreach (var m in InPlaceUpdates(heap, before, _objects[heap])) yield return m;
        Schedule(now + RustKingEmergeSeconds, t => RustKingStands(king, heap, hides is not null, t));
    }

    private IEnumerable<byte[]> RustKingStands(int king, int heap, bool hidden, double now)
    {
        _objects[heap] = _objects[heap] with { LeftTheWorld = true };
        uint gone = ServerObjectId(heap), id = MonsterId(king);
        yield return new LoginWriter().U16(0x1c5).U32(gone).U32(gone).U8(2).U8(0).U8(1).ToArray();
        yield return InstanceProtocolPoe2.RemoveObject(gone);
        _emergingKing = -1;
        var b = _bosses[king];
        b.UntargetableUntil = double.NegativeInfinity;
        if (hidden) yield return InstanceBuffsPoe2.RemoveBuff(id, HelperHiddenNumber);
        yield return InstanceCombatPoe2.StatsUpdate(id, [.. HiddenStats.Select(k => (k, 0))]);
        foreach (string state in (string[])["boss_life_bar", "roaming", "arena_sector_id", "am_final", "bb_collidable", "bb_visible", "audio_param"]) b.Object = b.Object.WithState(state, 1);
        b.Object = b.Object.WithState("pre_emerge_hidden", 0);
        if (b.Object.ComponentIndex("StateMachine") is >= 0 and var machine) yield return InstanceProgressionPoe2.ComponentUpdate(id, (byte)machine, b.Object.StateMachineData());
        // Ours: one who has died or left the arena meanwhile finds him standing there, and he fights once she comes near.
        var s = _monsterStates[king];
        s.Aggro = _playerLife > 0 && Distance(b.Spawn, Walk.Cell(now)) <= (b.Script.Arena?.RadiusCells ?? BarCells);
        s.NextDecision = s.FreeAt = now + RustKingFightsAfter;
        _emergedKing = king;
    }

    // Whether the i-th monster's fight has just begun out of his entrance: his first attack follows in its frame.
    private bool AttacksAtOnce(int i)
    {
        if (i != _emergedKing) return false;
        _emergedKing = -1;
        return true;
    }
}
