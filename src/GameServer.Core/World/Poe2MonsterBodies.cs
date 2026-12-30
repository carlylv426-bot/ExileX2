using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.World;

/// <summary>
/// The monsters that the client gives no body, or a body and a drawing by their shared states (PORTING-POE2.md, "Bodies in the player's way"), from
/// data/poe2/monster-bodies.json (scripts/re/poe2/monster_bodies.py). A variety that is not in it is drawn and has a body as long as it lives.
/// </summary>
public sealed class Poe2MonsterBodies
{
    public enum When { Both, Create, Change }

    /// <summary>A handler of the type's StateMachine: with <paramref name="State"/> at <paramref name="Value"/> it has a body (or is drawn) or not.</summary>
    /// <param name="Body">It is about the body; else about the drawing.</param>
    /// <param name="Moment">Run when the object is made with that value, when the state takes it, or both.</param>
    public sealed record Rule(string State, int Value, bool Body, bool On, When Moment);

    /// <param name="Blocking">Positioned's <c>blocking</c>: the body it is made with.</param>
    /// <param name="Starts">The values other than 0 the type gives these states itself.</param>
    public sealed record Entry(bool Blocking, IReadOnlyList<Rule> Rules, IReadOnlyDictionary<string, int> Starts)
    {
        /// <summary>Whether it has a body and is drawn when it is made with these states.</summary>
        public (bool Body, bool Drawn) Made(Func<string, int> state)
        {
            bool body = Blocking, drawn = true;
            foreach (var r in Rules)
                if (r.Moment != When.Change && state(r.State) == r.Value) { if (r.Body) body = r.On; else drawn = r.On; }
            return (body, drawn);
        }

        /// <summary>Whether it has a body once its states went from the one to the other.</summary>
        public bool Changed(bool body, Func<string, int> from, Func<string, int> to)
        {
            foreach (var r in Rules)
                if (r.Body && r.Moment != When.Create && to(r.State) == r.Value && from(r.State) != r.Value) body = r.On;
            return body;
        }

        // The type's own values, where it is drawn and has a body with them. Else the zeros of before: whoever starts unseen by its own values (the risen
        // Perennial King) is shown by a step of its fight, which the server may not have.
        internal bool StartsByItself => Starts.Count > 0 && Made(s => Starts.GetValueOrDefault(s)) == (true, true);
    }

    public const string DefaultPath = "data/poe2/monster-bodies.json";
    public static readonly Poe2MonsterBodies None = new(new Dictionary<string, Entry>());

    private readonly Dictionary<string, Entry> _byVariety;
    public Poe2MonsterBodies(IReadOnlyDictionary<string, Entry> byVariety) => _byVariety = new(byVariety, StringComparer.OrdinalIgnoreCase);

    public int Count => _byVariety.Count;
    public IEnumerable<string> Varieties => _byVariety.Keys;
    public Entry? Find(string varietyId) => _byVariety.GetValueOrDefault(varietyId);

    /// <summary>The monsters with their entries, and their states at the type's own values where those give the body and the drawing: the zeros of before took
    /// the body from 43 varieties on the client alone (the rares of LandmarkRareBase.ot, lr_collidable 1).</summary>
    public IReadOnlyList<Poe2Monster> Apply(IReadOnlyList<Poe2Monster> monsters) => Count == 0 ? monsters : [.. monsters.Select(m => Find(m.VarietyId) is not { } e ? m
        : m with { Body = e, Object = e.StartsByItself && m.Object is { StateValues: null, SharedStates: { } names } o
            ? o with { StateValues = [.. names.Select(n => e.Starts.GetValueOrDefault(n))] } : m.Object })];

    /// <summary>The table from <paramref name="path"/>; empty without the file.</summary>
    public static Poe2MonsterBodies Load(string path = DefaultPath) => File.Exists(path) ? Parse(File.ReadAllText(path)) : None;

    public static Poe2MonsterBodies Parse(string json)
    {
        using var file = JsonDocument.Parse(json);
        return new(file.RootElement.EnumerateObject().ToDictionary(v => v.Name, v => new Entry(
            !v.Value.TryGetProperty("blocking", out var blocking) || blocking.GetBoolean(),
            v.Value.TryGetProperty("states", out var states) ? [.. states.EnumerateArray().Select(s => new Rule(s[0].GetString()!, s[1].GetInt32(),
                s[2].GetString() == "body", s[3].GetBoolean(), s[4].GetString() switch { "create" => When.Create, "change" => When.Change, _ => When.Both }))] : [],
            v.Value.TryGetProperty("starts", out var starts) ? starts.EnumerateObject().ToDictionary(s => s.Name, s => s.Value.GetInt32()) : [])));
    }
}
