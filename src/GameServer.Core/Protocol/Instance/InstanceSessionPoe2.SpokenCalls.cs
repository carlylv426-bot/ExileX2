using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// Sounds and voices that the client plays only when the server calls their Function (S→C 0x2ba), each when the official server was
/// recorded to call it (28 and 29 Dec, 1.0.1).
/// <list type="bullet">
/// <item>The supplies of the Conquerors: <c>GetSuppliesAudio</c> on their chest in the frame that opens it, after its 0x1e4 and before its
/// states (seven of seven).</item>
/// <item>A strongbox: <c>OpenUniqueStrongbox</c> at the click, before its states, and <c>FinishUniqueStrongbox</c> after the 0x1e4 with which
/// its items come. On ordinary boxes too, whatever the names say. The official server sends a 0x1f4 beside each: its row was not
/// recorded, so it is not sent.</item>
/// <item>Varek at Clearfell's bridge: <c>say_fight_callout</c> once the last of his guards has turned on her (0.03 s after it, seen once),
/// <c>say_kill_enemy</c> as one of them dies, once for each that still lives (5, 4, 3, 2, 1 and none), <c>say_intro_a1</c> 1 s and
/// <c>say_intro_a2</c> 5.44 s after the last. Not sent: what the encounter's controller plays (<c>varek_guard_talk</c>, <c>guard_aggro</c>,
/// the music), an object the server does not have. He climbs out of the cart 3.53 s after the last death (clip 3, then 4, his state
/// encounter_complete 1) and can be spoken to from 7.09 s on (clip 4, state 2: his script's EnableTargetable), each seen once. OURS: at once
/// where the guards are dead already.</item>
/// <item>Varek in the Grelwood: <c>GrelwoodCallout</c> as she comes within <see cref="VarekHears"/> cells (38.1), <c>GrelwoodGetMoving</c> as
/// she leaves them (38.8) with his words heard; each seen once. OURS: once a visit.</item>
/// </list>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Env <c>Game_POE2_SUPPLIES_SOUND</c>, on unless "0".</summary>
    public static bool SuppliesSound { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_SUPPLIES_SOUND") != "0";

    /// <summary>Env <c>Game_POE2_STRONGBOX_VOICE</c>, on unless "0".</summary>
    public static bool StrongboxVoice { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_STRONGBOX_VOICE") != "0";

    /// <summary>Env <c>Game_POE2_VAREK_CALLS</c>, on unless "0".</summary>
    public static bool VarekCalls { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_VAREK_CALLS") != "0";

    public const double VarekHears = 38, VarekThanksAfter = 1, VarekExplainsAfter = 5.44, VarekRisesAfter = 3.53, VarekFreeAfter = 7.09;

    private const int VarekLeavesCart = 3, VarekStands = 4;   // his rig's clips, by place

    private byte[]? SuppliesTaken(int chest) => SuppliesSound && _chests[chest].TypePath == Poe2SupplyCamps.ChestType
        ? InstanceGealPoe2.CallFunction(ChestId(chest), "GetSuppliesAudio") : null;

    private byte[]? StrongboxSays(int chest, string function) => StrongboxVoice ? InstanceGealPoe2.CallFunction(ChestId(chest), function) : null;

    // A chest's opening with a call right after its first message.
    private static IEnumerable<byte[]> WithCall(IEnumerable<byte[]> opening, byte[]? call)
    {
        foreach (var m in opening)
        {
            yield return m;
            if (call is not null) yield return call;
            call = null;
        }
    }

    // ---- Varek -----------------------------------------------------------------------------------------------------------

    private List<int>? _varekGuards;
    private readonly HashSet<int> _varekGuardsDead = [];
    private bool _varekCalledOut, _varekGreeted, _varekSentOff, _varekDone;

    private byte[]? VarekSays(string owner, string name) => ObjectOf(owner) is >= 0 and var varek && _objects[varek].Present(_questFlags)
        && Poe2ClientFunctions.Of(owner, name) is { } function ? CallClientFunction(ServerObjectId(varek), function).Single() : null;

    private const string VarekComplete = "encounter_complete";

    private List<byte[]> VarekFree()
    {
        int varek = ObjectOf(Poe2ClientFunctions.VarekTutorial);
        return !_objects[varek].Present(_questFlags) ? [] : [ChestObjectPoe2.PlayClip(ServerObjectId(varek), VarekStands), .. SetObjectState(varek, VarekComplete, 2)];
    }

    private IEnumerable<byte[]> VarekTick(double now)
    {
        if (!VarekCalls) yield break;
        if (ObjectOf(Poe2ClientFunctions.VarekGrelwood) is >= 0 and var guard && !_varekSentOff && _objects[guard].Present(_questFlags))
        {
            bool near = Distance(Walk.Cell(now), (_objects[guard].GridX, _objects[guard].GridY)) <= VarekHears;
            if (near && !_varekGreeted)
            {
                _varekGreeted = true;
                if (VarekSays(Poe2ClientFunctions.VarekGrelwood, "GrelwoodCallout") is { } callout) yield return callout;
            }
            else if (!near && _varekGreeted && _questFlags.Contains(Poe2ClientFunctions.VarekGrelwoodHeard))
            {
                _varekSentOff = true;
                if (VarekSays(Poe2ClientFunctions.VarekGrelwood, "GrelwoodGetMoving") is { } moving) yield return moving;
            }
        }

        if (ObjectOf(Poe2ClientFunctions.VarekTutorial) < 0) yield break;
        if (_varekGuards is null)
        {
            _varekGuards = [.. Enumerable.Range(0, _monsters.Count).Where(OfBridge)];
            _varekGuardsDead.UnionWith(_varekGuards.Where(MonsterDead));   // an earlier visit's
        }
        if (_varekGuardsDead.Count == _varekGuards.Count)
        {
            if (_varekDone) yield break;
            _varekDone = true;
            foreach (var m in VarekFree()) yield return m;
            yield break;
        }
        if (!_varekCalledOut && _varekGuards.All(i => MonsterDead(i) || _monsterStates[i].Aggro && !StillWaits(i)))
        {
            _varekCalledOut = true;
            if (VarekSays(Poe2ClientFunctions.VarekTutorial, "say_fight_callout") is { } callout) yield return callout;
        }
        foreach (int i in _varekGuards)
        {
            if (!MonsterDead(i) || !_varekGuardsDead.Add(i)) continue;
            for (int left = _varekGuards.Count - _varekGuardsDead.Count; left > 0; left--)
                if (VarekSays(Poe2ClientFunctions.VarekTutorial, "say_kill_enemy") is { } glad) yield return glad;
        }
        if (_varekGuardsDead.Count < _varekGuards.Count) yield break;
        _varekDone = true;
        uint id = ServerObjectId(ObjectOf(Poe2ClientFunctions.VarekTutorial));
        Schedule(now + VarekRisesAfter, _ => !_objects[ObjectOf(Poe2ClientFunctions.VarekTutorial)].Present(_questFlags) ? [] : [ChestObjectPoe2.PlayClip(id, VarekLeavesCart), ChestObjectPoe2.PlayClip(id, VarekStands, queued: true),
            .. SetObjectState(ObjectOf(Poe2ClientFunctions.VarekTutorial), VarekComplete, 1)]);
        Schedule(now + VarekFreeAfter, _ => VarekFree());
        foreach (var (after, name) in new[] { (VarekThanksAfter, "say_intro_a1"), (VarekExplainsAfter, "say_intro_a2") })
            Schedule(now + after, _ => VarekSays(Poe2ClientFunctions.VarekTutorial, name) is { } says ? [says] : []);
    }

    // ---- Count Geonor in his manor ---------------------------------------------------------------------------------------

    // A marker's call on the Count, while he sits and waits.
    private IEnumerable<byte[]> CountSpeaks(string name)
    {
        if (Poe2ClientFunctions.Of(Poe2ClientFunctions.Geonor, name) is not { } function) yield break;
        for (int i = 0; i < _monsters.Count; i++)
        {
            if (!string.Equals(_monsters[i].VarietyId, Poe2ClientFunctions.Geonor, StringComparison.OrdinalIgnoreCase) || _dormant[i] || _monsterLife[i] <= 0
                || !_bosses.TryGetValue(i, out var count) || count.Object.State("sitting") != 1) continue;
            foreach (var m in CallClientFunction(MonsterId(i), function)) yield return m;
            yield break;
        }
    }
}
