using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

// Which monsters are in the way by their types' own word, as in the client (PORTING-POE2.md, "Bodies in the player's way"): Positioned's `blocking`, and the
// handlers of the shared states that call MakeCollidable and RemoveCollidability, with the values the client was sent.
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether a monster has the body its type and its states give it in the client, and is made with its type's own values (env
    /// <c>Game_POE2_STATE_BODIES</c>, on unless "0"). Without it every living one is in the way.</summary>
    public static bool StateBodies { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_STATE_BODIES") != "0";

    /// <summary>Whether a summoned monster that its type makes unseen or without a body (`visible`, `collidable`) is shown and gets its body, as on the
    /// official server (env <c>Game_POE2_SUMMONS_FADE_IN</c>, on unless "0"). Recorded there for the Volatile Scarab (2026-12-29, 1.0.1, 30 of 30):
    /// <c>visible</c> 1 in the second frame after it is made, <c>collidable</c> 1 in the 45th; the first action of 29 came after 2.57 s. Before, neither was
    /// sent and the server led her round what the client let her walk through, up to 21 cells apart. The same times for any other: inferred.</summary>
    public static bool SummonsFadeIn { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_SUMMONS_FADE_IN") != "0";

    internal const double FadeVisibleSeconds = 2 * 0.033, FadeBodySeconds = 45 * 0.033, FadeActsSeconds = 2.57;

    private Poe2MonsterBodies _monsterBodies = Poe2MonsterBodies.None;

    /// <summary>The table of these monsters. Set before the player enters.</summary>
    public Poe2MonsterBodies MonsterBodies
    {
        get => _monsterBodies;
        set { _monsterBodies = value; _monsters = WithBodies(_monsters); }
    }

    private IReadOnlyList<Poe2Monster> WithBodies(IReadOnlyList<Poe2Monster> monsters) => StateBodies ? _monsterBodies.Apply(monsters) : monsters;

    // The states a body was last worked out with, and the body.
    private readonly Dictionary<int, (IReadOnlyList<int>? Values, bool Body)> _stateBodies = [];

    // Whether the j-th monster's type and states leave it a body now.
    private bool HasBodyByStates(int j)
    {
        if (_monsters[j].Body is not { } type || !StateBodies) return true;
        var o = CurrentObject(j);
        if (_stateBodies.TryGetValue(j, out var known) && ReferenceEquals(known.Values, o.StateValues)) return known.Body;
        var before = o with { StateValues = known.Values };
        bool body = _stateBodies.ContainsKey(j) ? type.Changed(known.Body, s => before.State(s) ?? 0, s => o.State(s) ?? 0) : type.Made(s => o.State(s) ?? 0).Body;
        _stateBodies[j] = (o.StateValues, body);
        return body;
    }

    // Before a kept-back one is made: a body anew, and one woken again starts unseen, too.
    private void BeginsAnew(int k)
    {
        _stateBodies.Remove(k);
        if (FadesIn(k)) _addObjects.Remove(k);
    }

    private static readonly string[] Fades = ["visible", "collidable"];

    // Made unseen or without a body by such a state at 0, and no boss whose script sets it.
    private bool FadesIn(int k) => SummonsFadeIn && StateBodies && _monsters[k] is { Body: { } type, Object: { } o } && ScriptFor(_monsters[k].VarietyId) is null
        && Fades.Any(s => o.State(s) is 0 && type.Rules.Any(r => r.State == s && r is { Value: 0, On: false, Moment: not Poe2MonsterBodies.When.Change }));

    // After it is made.
    private void FadeIn(int k, double now)
    {
        if (!FadesIn(k)) return;
        BossBusy(k, now + FadeActsSeconds);
        int made = ++_fadesBegun;
        _fades[k] = made;
        Schedule(now + FadeVisibleSeconds, _ => Shows("visible"));
        Schedule(now + FadeBodySeconds, _ => Shows("collidable"));

        IEnumerable<byte[]> Shows(string state)
        {
            if (_dormant[k] || !MonsterAlive(k) || _fades[k] != made) return [];      // gone, or made anew since
            var o = CurrentObject(k);
            if (o.State(state) is not 0) return [];
            // The values alone, as recorded (02 00, 01 00, 00 00), without the flag WithState sets.
            o = o with { StateValues = [.. o.SharedStates!.Select(n => n == state ? 1 : o.State(n) ?? 0)] };
            _addObjects[k] = o;
            return [InstanceProgressionPoe2.ComponentUpdate(MonsterId(k), (byte)o.ComponentIndex("StateMachine"), o.StateMachineData())];
        }
    }

    private readonly Dictionary<int, int> _fades = [];
    private int _fadesBegun;
}
