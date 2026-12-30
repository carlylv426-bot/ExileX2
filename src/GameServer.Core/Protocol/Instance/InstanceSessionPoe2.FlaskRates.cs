namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The globes of life and mana. The client draws a pool with its part of a point (the Life component's float beside the whole points) and does not
/// ease: a flask told in whole points climbs in steps. The official server, 28 and 29 Dec, 1.0.1, tells the rate instead: the buff flask_effect_life
/// (flask_effect_mana) and with it, in one 0x1d3, using_flask (how many run), the recovery a minute and using_life_flask (using_mana_flask); all 0 at
/// the end; no 0x1cf for what the flask gives over time. The client adds rate x time every beat (0x1421f85a0, 0x1421fc6f0). A 0x1cf of hers carries
/// the part of a point. Recorded: 03E8 (1000) a minute for 50 life in 3 seconds.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    /// <summary>Whether it does (env <c>Game_POE2_FLASK_RATES</c>; on unless "0": each whole point a flask has given, the part of a point lost).</summary>
    public static bool FlaskRatesDefault { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_FLASK_RATES") != "0";

    /// <summary>This session's <see cref="FlaskRatesDefault"/>.</summary>
    public bool FlaskRates { get; set; } = FlaskRatesDefault;

    // Stats rows + 1: using_flask, base_life_/base_mana_recovery_per_minute_from_flask, using_mana_flask, using_life_flask,
    // total_life_/total_mana_recovery_per_minute_from_flasks, virtual_mana_recovery_per_minute_from_flasks.
    private const uint UsingFlask = 3666, BaseLifeOfFlask = 7135, BaseManaOfFlask = 7136, UsingManaFlask = 9232, UsingLifeFlask = 10109,
        LifeOfFlasks = 12274, ManaOfFlasks = 12277, VirtualManaOfFlasks = 26343;

    private readonly record struct FlaskState(int Running, bool Life, bool Mana, int LifeRate, int ManaRate);
    private FlaskState _flasksTold;

    // Whether the client fills the pool of this recovery itself. Not where the server's rule is one the client is not told of: those keep their 0x1cf.
    private bool ByRate(Recovery r) => FlaskRates && !r.ToWard && !r.Overflows && _siphon is null && (r.Pool == InstanceCombatPoe2.LifePool
        ? !LifeHeld && LifeRoom(FlaskLifeOverflows) == _maximumLife
        : !OnlyRegeneratesMana && !_recoveries.Any(o => o.Overflows && o.Start is not null));

    private bool FlaskFills(byte pool) => _recoveries.Any(r => r.Pool == pool && r.Start is not null && ByRate(r));

    // What of the running flasks has changed for the client: the buffs of those that ended, then the stats, in the order recorded.
    private IEnumerable<byte[]> TellFlasks(double now)
    {
        if (!FlaskRates || _recoveries.Count == 0 && _flasksTold == default) yield break;
        var running = _recoveries.Where(r => r.Start is not null).ToList();
        int Rate(byte pool) => running.Where(r => r.Pool == pool && ByRate(r)).Sum(r => (int)Math.Round(r.Amount * 60 / r.Seconds));
        var next = new FlaskState(running.Count, running.Any(r => r.Pool == InstanceCombatPoe2.LifePool), running.Any(r => r.Pool == InstanceCombatPoe2.ManaPool),
            Rate(InstanceCombatPoe2.LifePool), Rate(InstanceCombatPoe2.ManaPool));
        var was = _flasksTold;
        if (next == was) yield break;
        _flasksTold = next;
        if (was.Life && !next.Life) foreach (var m in HideBuff(PlayerId, "flask_effect_life", now)) yield return m;
        if (was.Mana && !next.Mana) foreach (var m in HideBuff(PlayerId, "flask_effect_mana", now)) yield return m;
        var stats = new List<(uint Key, int Value)>();
        if (next.Running != was.Running) stats.Add((UsingFlask, next.Running));
        bool life = next.LifeRate != was.LifeRate, mana = next.ManaRate != was.ManaRate;
        if (life) stats.Add((BaseLifeOfFlask, next.LifeRate));
        if (mana) stats.Add((BaseManaOfFlask, next.ManaRate));
        if (next.Mana != was.Mana) stats.Add((UsingManaFlask, next.Mana ? 1 : 0));
        if (next.Life != was.Life) stats.Add((UsingLifeFlask, next.Life ? 1 : 0));
        if (life) stats.Add((LifeOfFlasks, next.LifeRate));
        if (mana) stats.AddRange([(ManaOfFlasks, next.ManaRate), (VirtualManaOfFlasks, next.ManaRate)]);
        foreach (var m in InstanceCombatPoe2.PlayerStatsUpdate(PlayerId, stats)) yield return m;
    }

    // The part of a point the server keeps of a pool beside its whole ones: the regeneration's, and what the flasks have given since.
    // What of the flasks' is a whole point by now (a hit before this tick's FlaskTick) is in the whole points told.
    private (int Current, float Part) WithPart(byte pool, int current, double now)
    {
        bool life = pool == InstanceCombatPoe2.LifePool;
        int full = life ? _maximumLife : _maximumMana;
        if (!life && pool != InstanceCombatPoe2.ManaPool || current <= 0 || current >= full) return (current, 0);
        double part = life ? _lifeRegenFraction : _manaFraction;
        foreach (var r in _recoveries)
            if (r.Pool == pool && r.Start is { } start && ByRate(r)) part += Math.Clamp(r.Amount * (now - start) / r.Seconds, 0, r.Amount) - r.Applied;
        if (!life && _manaRun is { } run) part -= run.Left(now) - run.Exact(now);
        int whole = (int)part;
        return current + whole >= full ? (full, 0) : (current + whole, (float)(part - whole));
    }

    // Her 0x1cf with the part of a point. While a flask fills a pool by its rate, the call's last one of that pool has what the flask and the
    // regeneration gave later in the call too, which has no message of its own.
    private IReadOnlyList<byte[]> WithParts(IReadOnlyList<byte[]> sent, double now)
    {
        if (!FlaskRates) return sent;
        List<byte[]>? changed = null;
        var filled = new HashSet<byte>();
        for (int i = sent.Count - 1; i >= 0; i--)
        {
            if (InstanceCombatPoe2.ReadLifeUpdate(sent[i]) is not { Fraction: 0, Current: > 0 } u || u.ObjectId != PlayerId) continue;
            int current = u.Current;
            if (FlaskFills(u.Pool) && filled.Add(u.Pool)) current = PoolToTell(u.Pool, now);
            (current, float part) = WithPart(u.Pool, current, now);
            if (current <= 0 || (current, part) == (u.Current, 0f)) continue;
            changed ??= [.. sent];
            changed[i] = InstanceCombatPoe2.LifeUpdate(PlayerId, current, u.Pool, u.Reason, part);
        }
        return changed ?? sent;
    }

    // A pool with what the client is not told of yet: a cost still owed, the rest of one that runs.
    private int PoolToTell(byte pool, double now) => _untold.Where(c => c.Pool == pool).Sum(c => c.Amount)
        + (pool == InstanceCombatPoe2.LifePool ? _playerLife : _playerMana + (_manaRun?.Left(now) ?? 0));
}
