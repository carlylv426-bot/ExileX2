using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>A started server refuses game data older than itself (<see cref="Poe2DataRequired"/>), on made-up files. The stamp is as
/// scripts/re/poe2/install_data.py writes it.</summary>
public sealed class DataRequiredPoe2Tests : IDisposable
{
    readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory("le2-required-");
    string Data => Path.Combine(_temp.FullName, "data");

    public void Dispose() => _temp.Delete(recursive: true);

    static readonly Dictionary<string, Poe2DataRequired.Needed> Needed = new()
    {
        ["gems.json"] = new(3, "a skill is missing"),
        ["packs.json"] = new(1, Missing: "no packs", For: ["Game_POE2_LATER_ACTS"]),
        ["camps.json"] = new(2, "no small chest", "no camps", ["Game_POE2_SUPPLY_CAMPS", "Game_POE2_ENDGAME"]),
    };

    static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    void Put(string path, string text)
    {
        string full = Path.Combine(Data, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    /// <summary>A whole folder as a run of install_data.py leaves it, with uniques.json from another script.</summary>
    void Staged(int gems = 3, int camps = 2, bool numbered = true)
    {
        string[] names = ["poe2/gems.json", "poe2/packs.json", "poe2/camps.json", "tables/ExperienceLevels.json"];
        foreach (string name in names) Put(name, $"[\"{name}\"]");
        var files = names.ToDictionary(n => n, n => Hash($"[\"{n}\"]"));
        var formats = new Dictionary<string, int> { ["poe2/gems.json"] = gems, ["poe2/packs.json"] = 1, ["poe2/camps.json"] = camps };
        Put("poe2/stage.json", numbered ? JsonSerializer.Serialize(new { files, formats }) : JsonSerializer.Serialize(new { files }));
        Put("poe2/uniques.json", "[]");
    }

    static Func<string, string?> Env(params (string Name, string Value)[] set) => n => set.FirstOrDefault(s => s.Name == n).Value;

    Poe2DataRequired.Finding Judge(params (string, string)[] set) => Poe2DataRequired.Judge(Data, Needed, Env(set));

    (bool Stops, string Log, string Errors) Start(params (string, string)[] set)
    {
        StringWriter log = new(), errors = new();
        bool stops = Poe2DataRequired.Stops("gateway", Data, Env(set), log, errors);
        return (stops, log.ToString(), errors.ToString());
    }

    [Fact]
    public void Data_as_new_as_the_server_starts()
    {
        Staged();
        var found = Judge();
        Assert.False(found.Refused);
        Assert.Empty(Poe2DataRequired.Warnings(found));
        Staged(gems: 4);
        Assert.False(Judge().Refused);
    }

    [Fact]
    public void An_older_file_is_refused_and_named_with_what_goes_wrong()
    {
        Staged(gems: 2);
        Assert.True(Judge().Refused);
        Assert.Equal(["gems.json: a skill is missing"], Judge().Older);
        Assert.Contains("gems.json: a skill is missing", Poe2DataRequired.Refusal(Judge()));
        Staged(numbered: false);    // from before numbers were kept
        Assert.Equal(["camps.json: no small chest", "gems.json: a skill is missing"], Judge().Older);
    }

    [Fact]
    public void A_missing_file_is_refused_unless_the_features_that_need_it_are_off()
    {
        Staged();
        File.Delete(Path.Combine(Data, "poe2", "packs.json"));
        Assert.Equal(["packs.json: no packs"], Judge().Missing);
        Assert.Equal(["packs.json: no packs"], Judge(("Game_POE2_LATER_ACTS", "1")).Missing);
        Assert.False(Judge(("Game_POE2_LATER_ACTS", "0")).Refused);

        File.Delete(Path.Combine(Data, "poe2", "camps.json"));
        Assert.Equal(["camps.json: no camps", "packs.json: no packs"], Judge(("Game_POE2_SUPPLY_CAMPS", "0")).Missing);     // the other one needs it
        Assert.False(Judge(("Game_POE2_SUPPLY_CAMPS", "0"), ("Game_POE2_ENDGAME", "0"), ("Game_POE2_LATER_ACTS", "0")).Refused);

        Staged();
        File.Delete(Path.Combine(Data, "poe2", "gems.json"));
        Assert.Equal(["gems.json"], Judge(("Game_POE2_LATER_ACTS", "0")).Missing);
        Staged();
        File.Delete(Path.Combine(Data, "tables", "ExperienceLevels.json"));
        Assert.Contains("tables/ExperienceLevels.json", Assert.Single(Judge().Missing));
    }

    [Fact]
    public void An_older_file_of_a_feature_that_is_off_is_not_judged()
    {
        Staged(camps: 1);
        Assert.True(Judge().Refused);
        Assert.False(Judge(("Game_POE2_SUPPLY_CAMPS", "0"), ("Game_POE2_ENDGAME", "0")).Refused);
    }

    [Fact]
    public void A_file_of_a_single_script_only_warns()
    {
        Staged(gems: 2);
        Put("poe2/gems.json", "written again since");
        Assert.False(Judge().Refused);
        Assert.Contains("gems.json", Assert.Single(Poe2DataRequired.Warnings(Judge())));
    }

    [Fact]
    public void Uniques_json_only_warns_for_the_stage_does_not_write_it()
    {
        Staged();
        File.Delete(Path.Combine(Data, "poe2", "uniques.json"));
        Assert.False(Judge().Refused);
        string warning = Assert.Single(Poe2DataRequired.Warnings(Judge()));
        Assert.Contains("uniques.json", warning);
        Assert.Contains("python -B scripts/re/poe2/uniques.py", warning);
    }

    [Fact]
    public void A_fresh_clone_and_data_nobody_knows_the_age_of_are_refused()
    {
        Assert.Contains("There is no game data", Judge().Whole);
        Put("schema/schema.min.json", "{}");
        Assert.Contains("There is no game data", Judge().Whole);
        Staged();
        File.Delete(Path.Combine(Data, "poe2", "stage.json"));
        Assert.Contains("stage.json", Judge().Whole);
        foreach (string broken in new[] { "", "{", "[]", "{}", "{\"files\":[]}", "{\"files\":{\"poe2/gems.json\":1}}", "{\"files\":{},\"formats\":[]}" })
        {
            Put("poe2/stage.json", broken);
            Assert.True(Judge().Refused, broken);
        }
    }

    [Fact]
    public void The_refusal_names_the_commands_of_the_guide_and_keeps_the_folder()
    {
        Staged(gems: 2);
        string text = Poe2DataRequired.Refusal(Judge());
        Assert.Contains("NOT STARTED", text);
        Assert.Contains("Do NOT delete or replace", text);
        Assert.Contains(Poe2DataRequired.Commands, c => c.Contains("--later-acts --endgame --client-tables --late-bosses"));
        Assert.Contains(Poe2DataRequired.Commands, c => c.Contains("--verify artifacts/poe2-trial; if ($?) { robocopy data data-before /E;"));
        Assert.All(Poe2DataRequired.Commands, c => Assert.Contains(c, text));
        // test_install_data.py: the guides have the same commands.
    }

    static string Repository([CallerFilePath] string source = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", ".."));

    [Fact]
    public void A_server_stops_with_the_message_and_the_override_only_warns()
    {
        // The list this server was built with: nothing of it is there but the stamp.
        Put("poe2/stage.json", "{\"files\":{}}");
        var (stops, log, errors) = Start();
        Assert.True(stops);
        Assert.Contains("[gateway] NOT STARTED", errors);
        Assert.Contains("gems.json", errors);
        Assert.Empty(log);

        (stops, log, errors) = Start((Poe2DataRequired.Override, "1"));
        Assert.False(stops);
        Assert.Empty(errors);
        Assert.Contains("WARNING", log);
        Assert.Contains(Poe2DataRequired.Override, log);
        Assert.Contains("gems.json", log);
        Assert.DoesNotContain("NOT STARTED", log);
        Assert.True(Start((Poe2DataRequired.Override, "0")).Stops);
    }

    [Fact]
    public void Nothing_in_the_folder_is_opened_for_writing_or_made()
    {
        Staged(gems: 2);
        Put("saves.db", "saves");
        Put("login-keys.json", "keys");
        Dictionary<string, (string, DateTime)> All() => Directory.GetFiles(Data, "*", SearchOption.AllDirectories).ToDictionary(f => f, f => (File.ReadAllText(f), File.GetLastWriteTimeUtc(f)));
        var before = All();
        using (var saves = new FileStream(Path.Combine(Data, "saves.db"), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.True(Start().Stops);
        Assert.Equal(before, All());
    }

    [Fact]
    public void Only_the_started_server_asks()
    {
        Assert.False(Poe2DataRequired.StopsStart(typeof(Poe2DataRequired).Assembly, "gateway"));
    }

    [Fact]
    public void Every_file_of_the_servers_list_says_what_goes_wrong_and_its_switches_are_real()
    {
        var files = Poe2DataRequired.Files.Value;
        Assert.Contains("arrows start one cell too far out", files["player-clips.json"].Older);
        Assert.Contains("old distance", files["monster-bodies.json"].Missing);
        Assert.All(files, f => Assert.True(f.Value.Format > 1 ? f.Value.Older is { Length: > 0 } : f.Value is { Format: 1, Older: null, Missing.Length: > 0 }, f.Key));
        string code = string.Join("\n", Directory.GetFiles(Path.Combine(Repository(), "src"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        Assert.All(files.Values.SelectMany(f => f.For ?? []).Distinct(), name => Assert.Contains($"\"{name}\"", code));
    }
}
