using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using GameServer.Core.Protocol;

namespace GameServer.Core.World;

/// <summary>Making the game data again is step 1 after every update of the server: a started Gateway or Auth refuses data that is older than it,
/// or that lacks a file its features need, before it opens a save or a key. What is needed stands in data-formats.json (beside the Gateway's sources,
/// built in here); install_data.py leaves the numbers of the data it makes in data/poe2/stage.json.</summary>
public static class Poe2DataRequired
{
    /// <summary>For developers: "1" starts with any data, with the refusal as a warning at every start.</summary>
    public const string Override = "Game_POE2_ALLOW_OLD_DATA";

    /// <summary>A file of data/poe2: the number of its format, what goes wrong in play with an older one and what without it, and the switches
    /// (<c>Game_POE2_…</c>) that need it: any of them that is on; null: always.</summary>
    public sealed record Needed(int Format, string? Older = null, string? Missing = null, IReadOnlyList<string>? For = null);

    /// <summary>What is wrong with a data folder. With <paramref name="Whole"/> (there is no usable data at all) or anything in the first two lists the
    /// server does not start; <paramref name="Unjudged"/> and <paramref name="Uniques"/> (uniques.json is missing) only warn.</summary>
    public sealed record Finding(string? Whole, IReadOnlyList<string> Older, IReadOnlyList<string> Missing, IReadOnlyList<string> Unjudged, bool Uniques)
    {
        public bool Refused => Whole is not null || Older.Count + Missing.Count > 0;
    }

    /// <summary>The list this server was built with, by file name.</summary>
    public static readonly Lazy<IReadOnlyDictionary<string, Needed>> Files = new(() =>
    {
        using var list = typeof(Poe2DataRequired).Assembly.GetManifestResourceStream("data-formats.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, Needed>>(list, JsonSerializerOptions.Web)!;
    });

    private const string Experience = "tables/ExperienceLevels.json";

    /// <summary>Looks at the folder and changes nothing. A stamp without numbers is from before they were kept: every file has 1. A file written again
    /// since the stamp, by a single script, is not judged, for its format is not known.</summary>
    public static Finding Judge(string data, IReadOnlyDictionary<string, Needed> needed, Func<string, string?> environment)
    {
        string folder = Path.Combine(data, "poe2"), stamp = Path.Combine(folder, "stage.json");
        bool uniques = !File.Exists(Path.Combine(folder, "uniques.json"));
        Finding Nothing(string why) => new(why, [], [], [], uniques);
        List<string> older = [], missing = [], unjudged = [];
        try
        {
            if (!Directory.Exists(folder) || !Directory.EnumerateFiles(folder, "*.json").Any()) return Nothing($"There is no game data in {Path.GetFullPath(folder)}.");
            if (!File.Exists(stamp)) return Nothing("data/poe2 has no stage.json, so its age is not known: it was made before 26 December 2026, or by single scripts only.");
            using var made = JsonDocument.Parse(File.ReadAllText(stamp));
            var files = made.RootElement.GetProperty("files");
            bool numbered = made.RootElement.TryGetProperty("formats", out var numbers);
            foreach (var (name, need) in needed.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                if (need.For is { Count: > 0 } switches && !switches.Any(s => IsOn(s, environment(s)))) continue;
                string key = $"poe2/{name}", path = Path.Combine(folder, name);
                if (!File.Exists(path)) { missing.Add(Line(name, need.Missing)); continue; }
                if ((numbered && numbers.TryGetProperty(key, out var number) ? number.GetInt32() : 1) >= need.Format) continue;
                (files.TryGetProperty(key, out var hash) && hash.GetString() == HashOf(path) ? older : unjudged).Add(Line(name, need.Older));
            }
            if (!File.Exists(Path.Combine(data, Experience))) missing.Add(Line(Experience, "characters have no experience of their level"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return Nothing($"data/poe2/stage.json, which says how old the data is, cannot be used: {e.Message.Split('\n')[0].Trim()}");
        }
        return new(null, older, missing, unjudged, uniques);

        static string Line(string name, string? why) => why is null ? name : $"{name}: {why}";
    }

    /// <summary>Whether a started server has the feature on (<see cref="Poe2FeatureDefaults"/>).</summary>
    private static bool IsOn(string name, string? value) =>
        string.IsNullOrEmpty(value) || (Poe2FeatureDefaults.On.Any(n => name == "Game_POE2_" + n) ? value == "1" : value != "0");

    /// <summary>What makes the data and puts it in place, as in Agents/docs/poe2-1.0.md ("Step 1 after every update").</summary>
    public static readonly IReadOnlyList<string> Commands =
    [
        "dotnet build scripts/re/poe2/steamdump/SteamDump.csproj -c Release",
        "dotnet build scripts/re/levelgen/LevelGen.csproj -c Release",
        "npm ci --prefix Tools/ooz --ignore-scripts --no-audit --no-fund",
        "Remove-Item artifacts/poe2-trial -Recurse -ErrorAction SilentlyContinue",
        "python -B scripts/re/poe2/install_data.py --stage artifacts/poe2-trial --later-acts --endgame --client-tables --late-bosses",
        "python -B scripts/re/poe2/install_data.py --verify artifacts/poe2-trial; if ($?) { robocopy data data-before /E; robocopy artifacts/poe2-trial/data data /E } else { 'NOT COPIED: the new data is not complete.' }",
    ];

    public static string Refusal(Finding found) => $"""
        NOT STARTED: the game data does not fit this server.

        {What(found)}

        Making new game data is step 1 after every update. Without it you see bugs that are not there.
        Nothing was opened or changed: your characters and keys are as they were.

        Do this now, in PowerShell, in the server's main folder (the one with GameServer.slnx). It reads your installed game and does not start it:

        {string.Join("\n", Commands.Select(c => "  " + c))}

        The last line checks the new files and copies them OVER your old data folder. Do NOT delete or replace the folder: your characters, your login
        keys and uniques.json are in it. It keeps a copy of the old one in data-before.
        If a line ends with an error, stop there. Then start the server again. More: Agents/docs/poe2-1.0.md, "Step 1 after every update".
        """.ReplaceLineEndings("\n") + string.Concat(Warnings(found).Select(w => "\n\n" + w));

    private static string What(Finding found)
    {
        List<string> lines = [];
        if (found.Whole is not null) lines.Add(found.Whole);
        void List(string title, IReadOnlyList<string> files)
        {
            if (files.Count == 0) return;
            lines.Add($"{title} ({files.Count}):");
            lines.AddRange(files.Select(f => "  " + f));
        }
        List("Older than this server, in data/poe2", found.Older);
        List("Missing in data/poe2", found.Missing);
        return string.Join("\n", lines);
    }

    /// <summary>What does not stop the start.</summary>
    public static IReadOnlyList<string> Warnings(Finding found)
    {
        List<string> lines = [];
        if (found.Unjudged.Count > 0)
            lines.Add($"WARNING: not known whether these files of data/poe2 are as new as this server, for a single script wrote them: {string.Join("; ", found.Unjudged)}");
        if (found.Uniques)
            lines.Add("WARNING: data/poe2/uniques.json is missing: no unique item is known. The commands for the game data do not make it. Copy it from your older data folder, or run: python -B scripts/re/poe2/uniques.py");
        return lines;
    }

    /// <summary>Asked by Gateway and Auth as the first thing of a start: whether to end it. Only the program that was started asks, not a test
    /// that loads its assembly.</summary>
    public static bool StopsStart(Assembly server, string name) =>
        Assembly.GetEntryAssembly() == server && Stops(name, "data", Environment.GetEnvironmentVariable, Console.Out, Console.Error);

    public static bool Stops(string server, string data, Func<string, string?> environment, TextWriter log, TextWriter errors)
    {
        var found = Judge(data, Files.Value, environment);
        bool allowed = found.Refused && environment(Override) == "1";
        if (found.Refused && !allowed)
        {
            errors.WriteLine($"[{server}] {Refusal(found)}");
            return true;
        }
        if (allowed)
            log.WriteLine($"[{server}] WARNING: started with game data that does not fit this server ({Override}=1). What looks like a bug may come from it.\n{What(found)}");
        foreach (string warning in Warnings(found)) log.WriteLine($"[{server}] {warning}");
        return false;
    }

    public static string HashOf(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(file));
    }
}
