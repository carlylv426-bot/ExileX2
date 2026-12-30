using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// Gold is picked up by walking past it, without a click; no other item is. The server starts it: in 173 logs of real
/// clients every one of 366 heaps taken was named only by the click on it, and the client has no code of its own for the
/// coin but its label, its counter and its place outside the gamepad's "nearest item" (0x1411ab05e). The total
/// (S→C 0x2db; the inventory panel's listener 0x140a4ce80) makes no sound: the coins are 0x2dc, the "+N Gold" over the place is 0x2ad.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>How near a heap is taken, in cells as the crow flies. Recorded on the official server, 28 and 29 Dec, 1.0.1: 75 heaps she came
    /// up to were taken at 19.3 cells (middle; nine of ten at 21.3 or less, by where the client showed her).</summary>
    public const double GoldReach = 20;

    /// <summary>Whether gold is taken only while the player moves (env <c>Game_POE2_GOLD_WHILE_MOVING=0</c>: standing too, in a clicked item's reach).
    /// Recorded there: of 155 heaps 149 went while she walked, rolled or moved in an attack, the other six at the start of a move; heaps within
    /// 10 cells lay there for as long as she stood, up to 3.4 s, and went with her first step.</summary>
    public static bool GoldWhileMoving { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_GOLD_WHILE_MOVING") != "0";

    // Where the player was at the last look for gold.
    private (int X, int Y)? _goldFrom;

    private bool TakesGoldAt((int X, int Y) from, (int X, int Y) heap) => GoldWhileMoving
        ? Distance(from, heap) <= GoldReach && LineBlockedAt(from, heap) is null
        : InRangeOf(from, heap, ItemObjectSize, ItemReach);

    // Not through a wall (ours: no case of one was recorded). It runs before the tick's kills, so a heap is on the client before it is taken.
    private IEnumerable<byte[]> GoldTick(double now)
    {
        // Looked at, not walked to: a held skill's next swing pauses the walk later in this tick, and dated before it.
        var (from, walking) = Walk.Peek(now);
        bool moves = walking || _goldFrom is { } before && before != from;
        _goldFrom = from;
        if (_playerLife <= 0 || GoldWhileMoving && !moves || _groundItems.Count == 0 || !_itemTypes.TryGetValue(Poe2Items.GoldCoin, out var coin)) return [];
        List<byte[]>? sent = null, gone = null;
        foreach (var (id, ground) in _groundItems)
        {
            if (ground.Item.TypeHash != coin.Hash || _falling.Contains(id) || !TakesGoldAt(from, (ground.GridX, ground.GridY))) continue;
            (sent ??= []).AddRange(GoldTaken(ground));
            (gone ??= []).AddRange(GroundItemGone(id));
        }
        if (sent is null) return [];
        ProgressChanged();   // one save, however many heaps
        return [.. sent, .. gone!];
    }

    // What the client is told of one heap, in the recorded order (30 frames with two heaps or more: each its own, the heaps go behind all of them).
    private byte[][] GoldTaken(WorldItemObjectPoe2 heap)
    {
        AddGold(heap);
        uint amount = (uint)heap.Item.StackSize;
        return [GoldMessage(), InstancePassivesPoe2.GoldSound(amount), InstancePassivesPoe2.GoldShown(heap.GridX, heap.GridY, amount)];
    }

    // For the tests: an item lying in the area.
    internal uint LayDown(Item item, int x, int y)
    {
        lock (_lock)
        {
            _groundItems[_nextItemId] = new(x, y, item);
            return _nextItemId++;
        }
    }

    private void AddGold(WorldItemObjectPoe2 heap) => _gold = (uint)Math.Min(uint.MaxValue, (ulong)_gold + heap.Item.StackSize);
}
