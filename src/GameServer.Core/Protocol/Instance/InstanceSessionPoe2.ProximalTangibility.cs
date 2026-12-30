using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The modifier Proximal Tangibility ("Ethereal"; env <c>Game_POE2_PROXIMAL_TANGIBILITY</c>): while she is far, nothing touches its bearer. Recorded on the official server (29 Dec 2026,
/// 1.0.1, nine bearers in two magic packs): each comes with the buffs proximal_intangibility and proximal_intangibility_visuals and a helper of its own, owned by it and put on its cell
/// anew in every frame. When she comes within 39 cells, middle to middle, the first buff goes and ten stats go to 0, in one frame; when she goes farther they come back, without a wait.
/// While they are 1 no shot met one, no ailment came and no life fell. Whether something hurts it does not depend on where that comes from, only on where she stands.
/// <para>39 is the helper's shared state invis_radius as well. <b>Ours</b>: the helper goes with its two removing messages alone, without dying first, and it follows its bearer as long
/// as the client has that one (recorded: not while it sleeps). The bearers' third buff, visual_archnemesis_mod_display_buff, is left out: what it carries in the record is not read.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    internal const string TangibilityMod = "MonsterProximalTangibility1";
    internal const string IntangibleBuff = "proximal_intangibility", IntangibleLook = "proximal_intangibility_visuals";
    internal const int TangibleWithin = 39;

    // base_cannot_be_damaged, base_cannot_be_stunned, cannot_be_knocked_back, cannot_be_stunned, ignored_by_enemy_target_selection, cannot_be_stunned_by_spells,
    // ..._by_attacks, virtual_immune_to_curses, dodge_all_the_things, cannot_be_damaged.
    internal static readonly uint[] IntangibleStats = [136, 715, 977, 1175, 5959, 6818, 6819, 10574, 14131, 17885];

    private sealed class Tangibility
    {
        public bool Off = true;             // nothing touches it
        public bool InRecord = true;        // the buff is still the one it was created with
        public ushort Buff, Look;           // their numbers in the record
        public uint? Helper;
    }

    // By the bearer's index.
    private readonly Dictionary<int, Tangibility> _tangibility = [];
    private bool _tangibilityRuns;

    /// <summary>Whether nothing touches the i-th monster, as she is too far from it.</summary>
    public bool IsIntangible(int i) { lock (_lock) return Intangible(i); }

    private bool Intangible(int i) => _tangibility.Count > 0 && _tangibility.TryGetValue(i, out var t) && t.Off;

    // It is about to be created anew.
    private void BeginsIntangible(int i)
    {
        if (!_monsters[i].Warners.ContainsKey(TangibilityMod)) return;
        uint id = MonsterId(i);
        var t = new Tangibility { Helper = _tangibility.GetValueOrDefault(i)?.Helper, Look = NextBuffInstance(id), Buff = NextBuffInstance(id) };
        _tangibility[i] = t;
        if (Buffs.Find(IntangibleBuff) is { } buff)
            _buffs[(id, buff.Row)] = new BuffState { Source = NobodysBuff, Instance = t.Buff, Row = buff.Row, Ends = double.PositiveInfinity, Sent = true };
    }

    // The creation record of one that bears it.
    private MonsterObjectPoe2 AsTangible(int i, MonsterObjectPoe2 o)
    {
        if (o.Dead || !_tangibility.TryGetValue(i, out var t)) return o;
        List<BuffInRecord> buffs = [.. o.Buffs];
        if (Buffs.Find(IntangibleLook) is { } look) buffs.Add((t.Look, look));
        if (t is { Off: true, InRecord: true } && Buffs.Find(IntangibleBuff) is { } off) buffs.Add((t.Buff, off));
        o = o with { Buffs = buffs };
        return t.Off && o.StatsNow?.ContainsKey(IntangibleStats[0]) != true ? o with { ExtraStats = [.. o.ExtraStats, .. IntangibleStats.Where(k => o.ExtraStats.All(s => s.Key != k)).Select(k => (k, 1))] } : o;
    }

    // Its helper, right after its own creation; not for one the client does not get to see.
    private List<byte[]> TangibilityHelperComes(int i, double now)
    {
        if (!_tangibility.TryGetValue(i, out var t) || ComesAndGoes(i) && !SeesMonster(i, Walk.Cell(now), now)) return [];
        var type = _monsters[i].Warners[TangibilityMod];
        List<byte[]> sent = TangibilityHelperGoes(i);
        if (_registeredTypes.Add((type.Row, type.Level))) sent.Add(InstanceProtocolPoe2.MonsterTypes([(type.Row, type.Level)]));
        var at = MonsterCell(i, now);
        uint id = NewObjectId();
        t.Helper = id;
        var o = type.Object with { GridX = at.X, GridY = at.Y, Team = _monsters[i].Object.Team, Owner = MonsterId(i), StateValues = [TangibleWithin] };
        sent.Add(InstanceProtocolPoe2.CreateObject(id, InstanceEntities.ObjectTypeHash(type.TypePath), o.Blob()));
        if (!_tangibilityRuns) Schedule(now + HelperStep, TangibilityStep);
        _tangibilityRuns = true;
        return sent;
    }

    private List<byte[]> TangibilityHelperGoes(int i)
    {
        if (!_tangibility.TryGetValue(i, out var t) || t.Helper is not uint helper) return [];
        t.Helper = null;
        return [LeavesTheWorld(helper), InstanceProtocolPoe2.RemoveObject(helper)];
    }

    private List<byte[]> TangibilityStep(double now)
    {
        var sent = new List<byte[]>();
        var her = Walk.Cell(now);
        foreach (var (i, t) in _tangibility.ToList())
        {
            if (t.Helper is not uint helper) continue;
            if (_monsterLife[i] <= 0 || _monsterGone.Contains(i))
            {
                sent.AddRange(TangibilityHelperGoes(i));
                continue;
            }
            var at = MonsterCell(i, now);
            sent.Add(InFrame(InstanceMovementPoe2.Teleport(helper, at.X, at.Y), helper, 9, 3));
            bool off = Distance(her, at) > TangibleWithin;
            if (off == t.Off) continue;
            (t.Off, t.InRecord) = (off, false);
            uint id = MonsterId(i);
            byte[][] changes = [.. off ? ApplyBuff(id, IntangibleBuff, double.PositiveInfinity, now, sourceless: true) : RemoveBuff(id, IntangibleBuff),
                InstanceCombatPoe2.StatsUpdate(id, [.. IntangibleStats.Select(k => (k, off ? 1 : 0))])];
            sent.AddRange(changes.Select(m => InFrame(m, helper, 0x0d)));
        }
        _tangibilityRuns = _tangibility.Values.Any(t => t.Helper is not null);
        if (_tangibilityRuns) Schedule(now + HelperStep, TangibilityStep);
        return sent;
    }
}
