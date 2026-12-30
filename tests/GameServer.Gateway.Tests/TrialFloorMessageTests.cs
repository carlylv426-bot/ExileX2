using GameServer.Core.World;
using GameServer.Data.Terrain.Generation;

namespace GameServer.Gateway.Tests;

public sealed class TrialFloorMessageTests
{
    // The client builds a trial floor in its foyer from the rooms it is told; the seed, the level and all else stay the floor's.
    [Fact]
    public void A_trial_floor_is_sent_as_its_foyer_with_the_rooms()
    {
        var types = new Dictionary<string, Poe2ServerObjects.ObjectType>();
        var floor = new Poe2Areas.Area("Sanctum_1", 0x1234, 22, ["G2_13"]);
        var plain = Program.Poe2AreaInstance(floor.Hash, 7, 5, [], types, floor, 9);
        Assert.Null(plain.Plugin);
        var told = Program.Poe2AreaInstance(floor.Hash, 7, 5, [], types, floor, 9, new Poe2TrialTerrain.FloorMessage(0x5ae9, 0x20b5, [1, 35, 0, 0xff, 0xff]));
        Assert.Equal((0x5ae9, 0x20b5), (told.AreaHash, told.Plugin!.Id));
        Assert.Equal([1, 35, 0, 0xff, 0xff], told.Plugin.Data);
        Assert.Equal(plain, told with { AreaHash = floor.Hash, Plugin = null });
    }
}
