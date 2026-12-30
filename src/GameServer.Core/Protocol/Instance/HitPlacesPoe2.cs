namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// Where in the client's frame a projectile's hit is played: while the client moves the very projectile that struck, not at the frame's start.
/// <para>The object header has three fields behind the object id: the object being updated (u32), its component (u8) and a step (u16). The client's lockstep
/// (1.0.1: 0x14252e190, 0x14253517f, 0x14252dcf0) plays the messages with 0 before its objects; one that names an object while it updates that object; what is
/// left after the last of them. The queue keeps its order, so one whose projectile is gone is only played later in the same frame.</para>
/// <para>Recorded on the official server, 28 Dec, 1.0.1: 1690 hits named a projectile the client had made itself (1687 of them were in its memory), and
/// everything a hit brought (life, stats, buffs, the light stun, the next action) named it too, behind the hit; no message with 0 stood behind one of them.
/// With 0 the life fell 34 ms before the arrow's last drawn place, there 16.5 ms after it.</para>
/// </summary>
public static class HitPlacesPoe2
{
    /// <summary>Whether a projectile's hit and what it brings are played with the projectile (env <c>Game_POE2_HIT_PLACES</c>, on unless "0").</summary>
    public static bool Enabled { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_HIT_PLACES") != "0";

    private const int ObjectAt = 2, UpdatingAt = 6, ComponentAt = 10, StepAt = 11, HeaderLength = 13;

    // The step most often recorded there for the hit.
    private const ushort HitStep = 3;

    // A monster's life at 0 behind its hit: a step the client's count does not reach, so that the hit is played whole first. The count goes up at each
    // sync point of the client's code (1.0.1: 0x14252dd70), which plays at once what waits for that step, and a hit passes several before it writes its
    // angle (0x14222aebb): at step 7 the death was played inside the hit, without an angle, and 47 of 48 bodies fell by the plain Death (seen in the
    // client, 29 Dec). What is left as the projectile's component ends is played there, still in the same frame. (The official steps are 7 to 25, by what the hit did on the way.)
    private const ushort DeathStep = 0xffff;

    /// <summary>
    /// The number the client gives a projectile it makes itself (1.0.1: 0x141c23ad0, 0x1421b10e0): rounds of MurmurHash2 over the action's sequence, its caster,
    /// the clone of the action it was cast with, the clone that owns the projectile and how many the action made before. It foretold 1611 of the 1690
    /// recorded; the others are of actions that go on firing. (One that is taken already gets the next free number: not followed.)
    /// </summary>
    public static uint ProjectileId(ushort sequence, uint caster, byte projectileClone, uint madeBefore, byte actionClone = 0)
    {
        const uint m = 0x5bd1e995;
        static uint K(uint x) { x *= m; return (x ^ x >> 24) * m; }
        uint a = K(sequence) ^ 0x22c1780b;
        foreach (uint part in (ReadOnlySpan<uint>)[caster, actionClone, projectileClone, madeBefore]) a = K(part) ^ a * m;
        a *= 0x6dc79cad;
        a ^= a >> 13;
        a *= m;
        return 0x8000_0000 | (a ^ a >> 15) & 0x3fff_ffff;
    }

    /// <summary>A hit (0x1cd) of the projectile of that clone, played with it; without a clone as it is.</summary>
    internal static byte[] Placed(byte[] hit, ushort sequence, uint caster, byte? clone)
    {
        if (!Enabled || clone is not >= InstanceSkillsPoe2.FirstDetachedClone) return hit;
        return InstanceSessionPoe2.InFrame(hit, ProjectileId(sequence, caster, clone.Value, clone.Value - (uint)InstanceSkillsPoe2.FirstDetachedClone), 0, HitStep);
    }

    /// <summary>Whether every hit has its place in the frame and names its skill, not a projectile's alone (env <c>Game_POE2_ALL_HITS_PLACED</c>, on unless
    /// "0"). Recorded on the official server, 28 and 29 Dec, 1.0.1, about 18,000 hits: none without a place, none without a skill but those of no action.
    /// <list type="bullet">
    /// <item>A hit that waits for its action's contact (kind 0x90): the attacker, component 5 of a player and 7 of all others, mostly step 2.</item>
    /// <item>One of a detached clone (kinds 0xb0 and 0xb1) whose projectile is not named: the attacker, component 9, mostly step 3.</item>
    /// <item>One of no action (kind 0x01): the target, component 7, mostly step 7.</item>
    /// <item>What a hit brings its target (life, stats, buffs, its next action) has the hit's place, 4 steps on, behind one that waited 5.</item>
    /// <item>The places of a frame go up by the objects' numbers, each object once, and nothing without a place stands behind them (15,865 frames of two and more, two exceptions).</item>
    /// </list></summary>
    public static bool AllHits { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_ALL_HITS_PLACED") != "0";

    /// <summary>Whether a hit that the client's own strike works out as well waits for it and is let go in the same frame (env <c>Game_POE2_HITS_RELEASED</c>, on unless "0").
    /// Recorded on the official server, 28 and 29 Dec, 1.0.1: no hit that names an action but no clone is played on arrival (kind bit 0), and all but 40 of some 3,450 waiting
    /// hits have their 0x1ce, 9 of 10 in the same frame, mostly one step on. What the server alone decides (projectiles, beams, a rod's bursts) has bit 0.</summary>
    public static bool Releases { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_HITS_RELEASED") != "0";

    /// <summary>Whether a hit can wait: it is let go in its own batch, so none is lost.</summary>
    internal static bool CanWait => Enabled && Releases && AllHits && HitPicturePoe2.Enabled;

    // Played on arrival, of an action and of no clone: what must wait instead. (Without HitPicturePoe2 a projectile's hit names no clone and looks the same.)
    private static bool MustWait(byte[] hit) => Releases && AllHits && HitPicturePoe2.Enabled && (hit[HitBuildupPoe2.KindAt] & 0x31) == 0x11;

    // Where a waiting hit is let go. A clone's that waits with the player's action (Rolling Slam's: component 5, step 6) goes at component 9.
    private static (byte Component, int Step) ReleasedAt(byte[] hit) => (hit[HitBuildupPoe2.KindAt] & 0x21) == 0x20 && hit[ComponentAt] == PlayerActionPhase
        ? (DetachedPhase, hit[StepAt] << 8 | hit[StepAt + 1]) : (hit[ComponentAt], (hit[StepAt] << 8 | hit[StepAt + 1]) + 1);

    // The batch with those hits waiting, each with its release behind it, and the player's own waiting ones released too. (A monster's that waits was sent ahead of its contact.)
    private static IReadOnlyList<byte[]> Released(IReadOnlyList<byte[]> sent, uint player)
    {
        if (!Releases || !AllHits) return sent;
        List<byte[]>? all = null;
        for (int n = 0; n < sent.Count; n++)
        {
            var m = sent[n];
            bool hit = m.Length > HitBuildupPoe2.KindAt + 1 && (m[0] << 8 | m[1]) == InstanceSkillsPoe2.ActionHitId && U32(m, UpdatingAt) != 0;
            bool turned = hit && MustWait(m);
            // (A monster's of a clone that waits is a boss's: InstanceSessionPoe2.BossHitNames.cs.)
            if (!turned && !(hit && (m[HitBuildupPoe2.KindAt] & 0x11) == 0x10 && (U32(m, ObjectAt) == player || (m[HitBuildupPoe2.KindAt] & 0x20) != 0))) { all?.Add(m); continue; }
            all ??= [.. sent.Take(n)];
            if (turned) (m = (byte[])m.Clone())[HitBuildupPoe2.KindAt] &= 0xfe;
            all.Add(m);
            var (component, step) = ReleasedAt(m);
            all.Add(InstanceSessionPoe2.InFrame(InstanceSkillsPoe2.HitReleased(m), U32(m, UpdatingAt), component, (ushort)step));
        }
        return all ?? sent;
    }

    private const byte PlayerActionPhase = 5, ActionPhase = 7, DetachedPhase = 9;

    /// <summary>The skill of each action begun lately, as the client was told (0x1c8, a triggered one's 0x1f9): what a hit of that action names (recorded: 404 of
    /// 405 hits of triggered actions).</summary>
    internal sealed class ActionSkills
    {
        private readonly Dictionary<(uint Actor, ushort Sequence), uint> _skills = [];
        private readonly Queue<(uint, ushort)> _order = new();

        public void Note(byte[] started)
        {
            // A triggered action has its skill and its number behind the header, the others at the end.
            int skill = (started[0] << 8 | started[1]) is InstanceSkillsPoe2.TriggeredActionId or InstanceSkillsPoe2.TriggeredAtEventId ? HeaderLength : started.Length - 7;
            var key = (U32(started, ObjectAt), (ushort)(started[skill + 4] << 8 | started[skill + 5]));
            if (key.Item2 == 0xffff) return;
            if (!_skills.ContainsKey(key)) _order.Enqueue(key);
            _skills[key] = U32(started, skill);
            while (_order.Count > 512) _skills.Remove(_order.Dequeue());
        }

        public uint Of(uint actor, ushort sequence) => _skills.GetValueOrDefault((actor, sequence));
    }

    /// <summary>The batch with a place and a skill for each hit that has none.</summary>
    internal static IReadOnlyList<byte[]> PlaceAll(IReadOnlyList<byte[]> batch, uint player, ActionSkills skills)
    {
        if (!Enabled || !AllHits) return batch;
        List<byte[]>? changed = null;
        for (int n = 0; n < batch.Count; n++)
        {
            var m = batch[n];
            if (m.Length < HeaderLength) continue;
            int id = m[0] << 8 | m[1];
            if (id is InstanceSkillsPoe2.ActionStartedId or InstanceSkillsPoe2.TriggeredActionId
                || id == InstanceSkillsPoe2.TriggeredAtEventId && InstanceSessionPoe2.BossHitsNamed) { skills.Note(m); continue; }
            if (id != InstanceSkillsPoe2.ActionHitId || m.Length <= HitBuildupPoe2.KindAt + 1) continue;
            byte kind = m[HitBuildupPoe2.KindAt];
            uint attacker = U32(m, ObjectAt);
            var told = m;
            if ((kind & 0x90) == 0x10 && skills.Of(attacker, (ushort)(m[HitBuildupPoe2.KindAt + 1] << 8 | m[HitBuildupPoe2.KindAt + 2])) is > 0 and var skill)
                told = HitPicturePoe2.WithSkill(told, skill);
            if (U32(m, UpdatingAt) == 0)
            {
                // (A waiting one of clone 1, of a boss's part whose shape does not grow, is where the attacker's own action has its hits, mostly at step 6.)
                var (at, phase, step) = (kind & 0x31) == 0x30 && attacker != player && m[HitBuildupPoe2.KindAt + 3] == 1 ? (attacker, ActionPhase, (ushort)6)
                    : (kind & 0x20) != 0 ? (attacker, DetachedPhase, HitStep)
                    : (kind & 0x10) != 0 ? (attacker, attacker == player ? PlayerActionPhase : ActionPhase, (ushort)2)
                    : InstanceSkillsPoe2.TargetOf(m) is { } target && target != 0 ? (target, target == player ? PlayerActionPhase : ActionPhase, (ushort)7) : (0u, (byte)0, (ushort)0);
                if (at != 0) told = InstanceSessionPoe2.InFrame(told, at, phase, step);
            }
            if (!ReferenceEquals(told, m)) (changed ??= [.. batch])[n] = told;
        }
        return changed ?? batch;
    }

    private static bool HasHeader(byte[] m) => m.Length >= HeaderLength && ((m[0] << 8 | m[1]) is InstanceSkillsPoe2.ActionHitId or InstanceSkillsPoe2.ActionStartedId
        or InstanceCombatPoe2.LifeUpdateId or InstanceCombatPoe2.StatsUpdateId or InstanceBuffsPoe2.AddBuffId or InstanceBuffsPoe2.RemoveBuffId or StunPoe2.ActorAnimationId
        || AllHits && (m[0] << 8 | m[1]) is InstanceSkillsPoe2.TriggeredActionId or InstanceSkillsPoe2.DetachedActionId or InstanceSkillsPoe2.ActionBeginsId);

    private static uint U32(byte[] m, int at) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(at));

    /// <summary>Whether a message has its place in the frame.</summary>
    internal static bool IsPlaced(byte[] m) => HasHeader(m) && U32(m, UpdatingAt) != 0;

    // The same of any message about an object, whatever it says (a leap's 0x1da and 0x1ec); one at the frame's end waits for no object.
    private static bool WaitsForAnObject(byte[] m) => IsPlaced(m) || m.Length >= HeaderLength && InstanceSessionPoe2.NamesItsObject((ushort)(m[0] << 8 | m[1]))
        && U32(m, UpdatingAt) is not (0 or uint.MaxValue);

    /// <summary>What a placed hit brings its target goes with it, and what concerns others comes first: behind a placed message the client would play it
    /// only after its objects. Between the messages of one object nothing changes places.</summary>
    internal static IReadOnlyList<byte[]> WithTheirHits(IReadOnlyList<byte[]> batch, uint player = 0)
    {
        return Released(InOrder(batch, player), player);
    }

    private static IReadOnlyList<byte[]> InOrder(IReadOnlyList<byte[]> batch, uint player)
    {
        if (!Enabled || !batch.Any(IsPlaced)) return batch;
        var places = new Dictionary<uint, byte[]>();       // target → the placed hit it took last
        List<byte[]> first = [], placed = [], last = [];
        // An object made behind a placed hit is made at the frame's end (InstanceSessionPoe2.BehindTheirCreation), and all about it stays behind its creation.
        var made = new HashSet<uint>();
        // One made before them: whom the batch creates → the place of the last placed message about it. What follows without a place stays behind that one.
        var created = new Dictionary<uint, byte[]?>();
        byte[] With(byte[] message, byte[] hit) => InstanceSessionPoe2.InFrame(message, U32(hit, UpdatingAt), ReleasedAt(hit).Component,
            InstanceSessionPoe2.DeathsBySide && InstanceCombatPoe2.IsDeath(message, out uint dead) && dead != player ? DeathStep
                : (ushort)Math.Min(ushort.MaxValue, (hit[StepAt] << 8 | hit[StepAt + 1]) + ((hit[HitBuildupPoe2.KindAt] & 1) != 0 && !MustWait(hit) ? 4 : 5)));
        foreach (var message in batch)
        {
            if (message.Length >= HeaderLength && InstanceSessionPoe2.NamesItsObject((ushort)(message[0] << 8 | message[1])))
            {
                uint about = U32(message, ObjectAt);
                if (placed.Count > 0 && (message[0] << 8 | message[1]) == InstanceProtocolPoe2.CreateObjectId) made.Add(about);
                else if ((message[0] << 8 | message[1]) == InstanceProtocolPoe2.CreateObjectId) created[about] = null;
                if (made.Contains(about))
                {
                    last.Add(message);
                    if (InstanceSkillsPoe2.TargetOf(message) is { } struck) made.Add(struck);     // what its hit brings, behind the hit
                    continue;
                }
            }
            if (!HasHeader(message)) { (placed.Count == 0 ? first : placed).Add(message); continue; }
            uint updating = U32(message, UpdatingAt);
            if ((message[0] << 8 | message[1]) == InstanceSkillsPoe2.ActionHitId && (AllHits ? InstanceSkillsPoe2.TargetOf(message) : InstanceSkillsPoe2.PlayedNowOn(message)) is { } target)
            {
                if (updating != 0) places[target] = message;
                // A hit of another kind on the same target stays behind the one before it.
                else if (places.TryGetValue(target, out var with)) { placed.Add(With(message, with)); continue; }
                (updating != 0 ? placed : first).Add(message);
            }
            else if (updating != 0)
            {
                placed.Add(message);
                if (created.ContainsKey(U32(message, ObjectAt))) created[U32(message, ObjectAt)] = message;
            }
            else if (places.TryGetValue(U32(message, ObjectAt), out var by)) placed.Add(With(message, by));
            else if (created.GetValueOrDefault(U32(message, ObjectAt)) is { } own)
                placed.Add(InstanceSessionPoe2.InFrame(message, U32(own, UpdatingAt), own[ComponentAt], (ushort)(own[StepAt] << 8 | own[StepAt + 1])));
            else first.Add(message);
        }
        // The others that have no place (experience, icons) keep their order and hold up no hit: behind the placed ones.
        return AllHits ? [.. first, .. ByObject([.. placed.Where(WaitsForAnObject)]), .. placed.Where(m => !WaitsForAnObject(m)), .. last] : [.. first, .. placed, .. last];
    }

    // The placed messages by the number of the object they wait for, as the client goes through its objects; those of one object as they were. Two objects
    // whose hits meet on one target stay as they were made: their lives count down in that order.
    private static IEnumerable<byte[]> ByObject(List<byte[]> placed)
    {
        var groups = new List<(uint Object, List<byte[]> Messages)>();
        var last = new Dictionary<uint, uint>();       // who was told something → the object it waited for
        foreach (var message in placed)
        {
            uint at = U32(message, UpdatingAt);
            uint about = InstanceSkillsPoe2.TargetOf(message) ?? U32(message, ObjectAt);
            if (last.TryGetValue(about, out uint before) && before > at) return placed;
            last[about] = at;
            var group = groups.Find(g => g.Object == at).Messages;
            if (group is null) groups.Add((at, group = []));
            group.Add(message);
        }
        return groups.OrderBy(g => g.Object).SelectMany(g => g.Messages);
    }
}
