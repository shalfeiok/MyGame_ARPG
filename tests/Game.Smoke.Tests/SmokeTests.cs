using Game.Domain;
using Game.Engine;
using Game.Platform;

namespace Game.Smoke.Tests;

public class SmokeTests
{
    [Fact]
    public void MainLoopRunsWithoutExceptions()
    {
        var window = new AppWindow("smoke", 800, 600);
        var loop = new MainLoop(window, new FixedTickScheduler(), () => { }, () => { });
        loop.RunFrames(2);
        Assert.True(true);
    }

    [Fact]
    public void LootAndCraftFlow()
    {
        var rng = new XorShift32(123);
        var loot = new LootGenerator().Generate(rng, "Witch", 0, 0);
        Assert.NotEqual(Guid.Empty, loot.ItemId);
    }
}
