using GameServer.Core.Protocol;
using GameServer.Core.World;
using Xunit;

namespace GameServer.Gateway.Tests;

public class Poe2ServerDefaultsTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("PoE2", true)]
    [InlineData("poe1", false)]
    [InlineData("other", false)]
    public void Only_the_local_Poe2_profile_is_accepted(string? client, bool accepted) =>
        Assert.Equal(accepted, Poe2Build.AcceptsClient(client));

    [Fact]
    public void Camp_is_shared_by_league_while_Clearfell_is_private_by_default()
    {
        var registry = new InstanceRegistry { SeedFor = _ => 27 };
        ushort camp = Poe2Areas.ById("G1_town")!.Hash, field = Poe2Areas.ById("G1_2")!.Hash;
        var first = registry.Enter(camp, "One", "Standard");
        Assert.Same(first, registry.Enter(camp, "Two", "Standard"));
        Assert.NotSame(first, registry.Enter(camp, "Three", "Hardcore"));
        var solo = registry.Enter(field, "One", "Standard");
        Assert.NotSame(solo, registry.Enter(field, "Two", "Standard"));
        Assert.Equal(27u, solo.Seed);
        Assert.Same(solo, registry.Enter(field, "One", "Standard"));
    }

    [Fact]
    public void Level_starts_come_from_the_staged_Poe2_table_in_level_order()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            Assert.Equal(0u, Poe2Experience.ExperienceFor(2, root.FullName));
            string folder = root.CreateSubdirectory("tables").FullName;
            File.WriteAllText(Path.Combine(folder, "ExperienceLevels.json"),
                """[{"Level":2,"Experience":525},{"Level":1,"Experience":0},{"Level":3,"Experience":3200000000}]""");
            Assert.Equal(0u, Poe2Experience.ExperienceFor(0, root.FullName));
            Assert.Equal(525u, Poe2Experience.ExperienceFor(2, root.FullName));
            Assert.Equal(3200000000u, Poe2Experience.ExperienceFor(3, root.FullName));
            Assert.Equal(0u, Poe2Experience.ExperienceFor(4, root.FullName));
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("""[{"Level":4,"Experience":40},{"Level":1,"Experience":0},{"Level":2,"Experience":20}]""",
        "level 3 is missing")]
    [InlineData("""[{"Level":4,"Experience":40},{"Level":2,"Experience":20},{"Level":1,"Experience":0},{"Level":4,"Experience":41},{"Level":3,"Experience":30}]""",
        "level 4 is there twice")]
    [InlineData("""[{"Level":4,"Experience":40},{"Level":2,"Experience":20},{"Level":1,"Experience":0},{"Level":2,"Experience":21}]""",
        "level 2 is there twice")]
    [InlineData("""[{"Level":4,"Experience":40},{"Level":3,"Experience":30},{"Level":1,"Experience":0},{"Level":4,"Experience":41}]""",
        "level 2 is missing")]
    [InlineData("""[{"Level":3,"Experience":30},{"Level":2,"Experience":20}]""", "level 1 is missing")]
    [InlineData("""[{"Level":2,"Experience":20},{"Level":0,"Experience":5},{"Level":1,"Experience":10}]""",
        "level 0 is below 1")]
    public void A_level_table_with_a_gap_or_a_duplicate_is_refused(string table, string fault)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(root.CreateSubdirectory("tables").FullName, "ExperienceLevels.json");
            File.WriteAllText(path, table);
            string message = $"{path}: {fault}";
            Assert.Equal(message, Assert.Throws<InvalidDataException>(() => Poe2Experience.LoadExperience(root.FullName)).Message);
            Assert.Equal(message, Assert.Throws<InvalidDataException>(() => Poe2Experience.ExperienceFor(2, root.FullName)).Message);
        }
        finally { root.Delete(recursive: true); }
    }
}
