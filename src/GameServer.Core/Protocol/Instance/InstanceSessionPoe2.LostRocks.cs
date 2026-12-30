using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The boulder of the Boulder Ants (RockSlider and its kinds): the client draws it until the shared state <c>no_rocks</c> is 1 (their .ot: HideMeshSegmentsBySubstring).
/// <para>Recorded on the official server (29 Dec 2026, 1.0.1, 30 ants): the boulder decides the attack. The 27 with it only rolled (RockSliderShieldCharge, from 10.6 to 105 cells), the
/// three that came without it only struck. It goes as the roll's run ends (10 of 10 that lived to it), hit or not, or with their death (17 of 17): in one frame the stance (0x1da, not at
/// death), buff rock_slider_resistances_loss from itself, its 30 of fire and cold resistance to 0, and the state.</para>
/// <para>Not recorded: a blow after its own roll (the three without a boulder, in the same stance, say it), and a heavy stun: that takes the state alone, as its clips are made for an ant
/// without the boulder (Agents/docs/poe2-client-messages.md). Of the Voltaxic kind nothing is recorded: it goes by the same attacks and is given no buff.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    private const string RocksLost = "no_rocks", BoulderBuff = "rock_slider_resistances_loss";
    private const int BoulderResistance = -30, WithoutBoulderStance = 3;

    /// <summary>Whether the client is told of a lost boulder (on unless <c>Game_POE2_LOST_ROCKS=0</c>). Not seen in the real client yet.</summary>
    public bool LostRocksShown { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_LOST_ROCKS") != "0";

    /// <summary>Whether the boulder goes with the roll or its death, and decides the attack (env <c>Game_POE2_ROCKS_BY_THE_ROLL=0</c>: it is gone before the first blow, and an ant
    /// strikes or rolls as it likes).</summary>
    public bool RocksByTheRoll { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_ROCKS_BY_THE_ROLL") != "0";

    // Those whose buff takes their fire and cold resistance.
    private readonly HashSet<int> _boulderGone = [];

    // Once a monster: the state stays, and nothing comes for a type without it.
    private List<byte[]> LosesRocks(int i) => LostRocksShown ? SetMonsterState(i, RocksLost, 1) : [];

    private List<byte[]> BlowTakesRocks(int i) => RolledIn(i) ? [] : LosesRocks(i);

    private static bool IsRoll(MonsterMove move) => move is { Kind: MonsterMoveKind.Dash, Charge: not null };

    // Whether it is an ant that rolls in its boulder. (One without the roll in its kit would do nothing with it.)
    private bool RolledIn(int i) => RocksByTheRoll && LostRocksShown && KitOf(i) is { } kit && kit.Moves.Any(IsRoll) && CurrentObject(i).State(RocksLost) is not null;

    private bool HoldsBoulder(int i) => RolledIn(i) && CurrentObject(i).State(RocksLost) == 0;

    // The end of its roll, or its death.
    private List<byte[]> BoulderGoes(int i, double now)
    {
        if (!HoldsBoulder(i)) return [];
        List<byte[]> sent = MonsterAlive(i) ? TellStance(i, WithoutBoulderStance) : [];
        if (!_monsters[i].VarietyId.Contains("Voltaxic", StringComparison.Ordinal))
        {
            sent.AddRange(ApplyBuff(MonsterId(i), BoulderBuff, double.PositiveInfinity, now, sourceId: MonsterId(i)));
            _boulderGone.Add(i);
            sent.AddRange(ShowResistances(i, now));
        }
        sent.AddRange(LosesRocks(i));
        return sent;
    }

    // A new life begins with it.
    private void HasItsBoulder(int i)
    {
        _boulderGone.Remove(i);
        if (RocksByTheRoll && _addObjects.TryGetValue(i, out var o) && o.State(RocksLost) == 1) _addObjects[i] = o.WithState(RocksLost, 0);
    }
}
