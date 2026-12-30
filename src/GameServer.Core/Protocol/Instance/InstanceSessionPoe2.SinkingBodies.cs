using GameServer.Core.Protocol.Login;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The bodies of a boss's called pack that sink into the ground when too many lie there (env <c>Game_POE2_SINKING_BODIES</c>). Recorded on the official server in one fight (29 Dec 2026,
/// 1.0.1, Rathbreaker): of his 46 dead hyenas 17 sank, always the oldest, after each of two bursts of kills until 29 were left, each 1.3 to 6.4 s after a death that was one too many. The
/// body is given buff monster_corpse_sink_override_hash and the stat monster_corpse_sink_variation_hash, by which the client sinks it, and is removed 4.97 to 4.99 s later.
/// <para>Of other kinds as many as 43 lay at once and none sank, so it holds for this one alone. <b>Inferred</b>: that a sinking body is no corpse for a skill any more, and that the
/// delay is drawn evenly.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether they sink. Off: he has four hyenas in all, and a new call takes the oldest bodies away at once.</summary>
    // (Asked each time: his script, another file's static, reads it before a value kept here would be set.)
    public static bool SinkingBodies => Environment.GetEnvironmentVariable("Game_POE2_SINKING_BODIES") != "0";

    internal const string RathbreakersHyena = "Metadata/Monsters/HyenaMonster/HyenaMonsterBossMinion", SinkBuff = "monster_corpse_sink_override_hash";
    internal const int BodiesLeft = 29;

    /// <summary>How many of his hyenas live at once (ours), and how many the level keeps for him: those, the bodies that stay, and those that are sinking.</summary>
    internal const int HyenasAtOnce = 4, HyenasKept = HyenasAtOnce + BodiesLeft + 8;

    // monster_corpse_sink_variation_hash, and its value in all 17 (what it names is not known).
    internal const uint SinkVariation = 15434;
    internal const int SinkVariationHash = 7932;
    private const double SinksAtLeast = 1.3, SinksAtMost = 6.4, SunkAfter = 4.98;

    // The bodies that count, the oldest first.
    private readonly List<int> _packBodies = [];

    // How many of `count` a call brings.
    internal int CallsAtMost(string variety, int count) => !SinkingBodies || !variety.Equals(RathbreakersHyena, StringComparison.OrdinalIgnoreCase) ? count
        : Math.Clamp(HyenasAtOnce - Enumerable.Range(0, _monsters.Count).Count(k => !_dormant[k] && _monsterLife[k] > 0 && IsPackHyena(k)), 0, count);

    private bool IsPackHyena(int i) => _monsters[i].VarietyId.Equals(RathbreakersHyena, StringComparison.OrdinalIgnoreCase);

    // One of them has died.
    private void PackBodyFalls(int i, double now)
    {
        if (!SinkingBodies || !IsPackHyena(i) || !_bosses.Values.Any(b => b.Woken.Contains(i))) return;
        _packBodies.Add(i);
        if (_packBodies.Count <= BodiesLeft) return;
        int oldest = _packBodies[0];
        _packBodies.RemoveAt(0);
        _sinking.Add(oldest);
        Schedule(now + SinksAtLeast + _random.NextDouble() * (SinksAtMost - SinksAtLeast), t => Sinks(oldest, t));
    }

    // Those that are to sink, until they have.
    private readonly HashSet<int> _sinking = [];

    private List<byte[]> Sinks(int i, double now)
    {
        if (!_sinking.Contains(i)) return [];
        uint id = MonsterId(i);
        _usedCorpses.Add(i);
        Schedule(now + SunkAfter, t =>
        {
            if (!_sinking.Contains(i)) return [];
            foreach (var b in _bosses.Values) b.Woken.Remove(i);
            return [LeavesTheWorld(id), .. KeepBackAgain(i, t)];
        });
        return [.. ApplyBuff(id, SinkBuff, double.PositiveInfinity, now, sourceless: true), InstanceCombatPoe2.StatsUpdate(id, [(SinkVariation, SinkVariationHash)])];
    }

    private void ForgetPackBody(int i)
    {
        _packBodies.Remove(i);
        _sinking.Remove(i);
    }

    // 0x1c5: it is gone for good; its removal follows in the same frame.
    internal static byte[] LeavesTheWorld(uint id) => new LoginWriter().U16(0x1c5).U32(id).U32(0xfffffffe).U8(0).U16(0).ToArray();
}
