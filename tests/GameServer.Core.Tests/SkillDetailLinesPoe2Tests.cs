using GameServer.Core.Protocol;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The skill panel's detail lines: the client takes the file with them from active_skill_index, the skill's ActiveSkills
/// row + 1, in the record; the further stat sets' lists inherit it.</summary>
public class SkillDetailLinesPoe2Tests
{
    const uint Index = 0xc81;

    static Poe2Gems.Gem Gem(int? row) => new("Metadata/Items/Gems/SkillGemTestLines", 600, "Test", 0x11112222, 36, 36, 3, Poe2Gems.SkillKind, 1, 0, 0, 100,
        new Poe2Gems.Effect(36, "TestPlayer", 0x33334444, "test_lines", "Test", CastMs: 500, Types: ["Spell"],
            Sets: [new Poe2Gems.StatSet("TestPlayer", [], new Dictionary<string, int>()), new Poe2Gems.StatSet("TestPlayerFurther", [], new Dictionary<string, int>())])
            { ActiveSkillRow = row },
        [new Poe2Gems.Level(1, 100, [200, 201], new(0, 0, [new(0, 0)], 5))]);

    [Fact]
    public void A_skills_record_names_the_skill_whose_lines_it_shows_and_its_further_sets_inherit_it()
    {
        var skill = InstanceGemsPoe2.Skill(Gem(93), 1, 0)!;
        Assert.Equal(94, Assert.Single(skill.RecordStats!, s => s.Key == Index).Value);
        // The client looks a stat its list lacks up in the main list (0x142b60d80).
        Assert.All(skill.FurtherSetStats ?? [], list => Assert.DoesNotContain(list, s => s.Key == Index));
    }

    [Fact]
    public void Data_made_before_the_row_was_written_sends_none()
    {
        var skill = InstanceGemsPoe2.Skill(Gem(null), 1, 0)!;
        Assert.DoesNotContain(skill.RecordStats ?? [], s => s.Key == Index);
        Assert.All(skill.FurtherSetStats ?? [], list => Assert.DoesNotContain(list, s => s.Key == Index));
    }

    [Fact]
    public void The_row_is_read_from_the_gems_file()
    {
        const string Json = """
            {"skills":[{"id":"a","row":1,"name":"A","hash":1,"kind":"skill","effect":{"row":2,"id":"APlayer","hash":3,"activeSkill":"a","activeSkillRow":93,"skillName":"A"},"levels":[[1,100,[200]]]},
              {"id":"b","row":2,"name":"B","hash":2,"kind":"skill","effect":{"row":3,"id":"BPlayer","hash":4,"activeSkill":"b","skillName":"B"},"levels":[[1,100,[200]]]}],"uncut":[]}
            """;
        string dir = Directory.CreateTempSubdirectory("detail-lines").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "gems.json"), Json);
            var gems = Poe2Gems.Load(Path.Combine(dir, "gems.json"));
            Assert.Equal((93, (int?)null), (gems.FindHash(1u)!.Effect.ActiveSkillRow, gems.FindHash(2u)!.Effect.ActiveSkillRow));
        }
        finally { Directory.Delete(dir, true); }
    }
}
