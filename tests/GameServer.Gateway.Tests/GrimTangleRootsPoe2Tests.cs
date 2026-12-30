using GameServer.Core.World;
using Xunit;

namespace GameServer.Gateway.Tests;

/// <summary>The roots across the Grim Tangle's way on as the player sees them (Poe2QuestBlocking.GrimTangleRootsDrawn), in the generated levels of G1_6.</summary>
[Collection("Private campaign")]
public sealed class GrimTangleRootsPoe2Tests(LocalBundles bundles) : IClassFixture<LocalBundles>
{
    sealed class LocalWorldFactAttribute : FactAttribute { public LocalWorldFactAttribute() => Skip = RealWorldPoe2Tests.SkipReason; }

    [LocalWorldFact]
    public void Each_generated_Grim_Tangle_has_two_beside_its_four_blockers()
    {
        for (uint seed = 1; seed <= 5; seed++)
        {
            var layout = ServerLevelsPoe2.From(bundles.Generate("G1_6", seed));
            var blockers = layout.Objects!.Where(o => o.Type == Poe2QuestBlocking.GrimTangleRoots).ToList();
            var drawn = layout.QuestTiles.Where(o => o.Type == Poe2QuestBlocking.GrimTangleRootsDrawn).ToList();
            Assert.Equal((4, 2), (blockers.Count, drawn.Count));
            Assert.All(drawn, o => Assert.EndsWith(".ao", o.Model));
            // The official level of 28 Dec: 22 cells and 4 cells apart, 37 to 53 cells from the nearest blocker.
            Assert.Equal((4, 22), (Math.Min(Math.Abs(drawn[0].X - drawn[1].X), Math.Abs(drawn[0].Y - drawn[1].Y)),
                Math.Max(Math.Abs(drawn[0].X - drawn[1].X), Math.Abs(drawn[0].Y - drawn[1].Y))));
            Assert.All(drawn, o => Assert.InRange(blockers.Min(b => Math.Max(Math.Abs(b.X - o.X), Math.Abs(b.Y - o.Y))), 30, 60));
        }
    }
}
