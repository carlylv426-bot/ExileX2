using GameServer.Core.Protocol;

namespace GameServer.Core.Tests;

[Collection(SharedState.Name)]
public class FeatureDefaultsPoe2Tests : SharedState
{
    [Fact]
    public void What_the_environment_does_not_name_is_on_and_a_0_stays()
    {
        var set = Poe2FeatureDefaults.Missing(n => n switch { "Game_POE2_BOSSES" => "0", "Game_POE2_GUILDS" => "1", _ => null }).ToList();
        Assert.Equal(Poe2FeatureDefaults.On.Count - 2, set.Count);
        Assert.All(set, s => Assert.Equal("1", s.Value));
        Assert.Contains(set, s => s.Name == "Game_POE2_LATER_ACTS");
        Assert.DoesNotContain(set, s => s.Name is "Game_POE2_BOSSES" or "Game_POE2_GUILDS");
    }

    [Fact]
    public void Only_the_started_server_gets_them()
    {
        string? before = Environment.GetEnvironmentVariable("Game_POE2_BOSSES");
        Poe2FeatureDefaults.Apply(typeof(Poe2FeatureDefaults).Assembly);
        Assert.Equal(before, Environment.GetEnvironmentVariable("Game_POE2_BOSSES"));
    }
}
