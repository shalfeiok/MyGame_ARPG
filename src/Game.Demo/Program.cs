using Game.Application;
using Game.Domain;
using Game.Engine;
using Game.Infrastructure;
using Game.Platform;
using Game.Render;
using Game.UI;

var window = new AppWindow("MyGame ARPG Demo");
var scheduler = new FixedTickScheduler();
var renderer = new SwapchainRenderer();
var bus = new InProcessEventBus();
var ledger = new LedgerStore("ledger.jsonl");
var tx = new TransactionRunner(bus, ledger);
var player = new PlayerState([], new(), new(), new PassiveTreeState(), []);
var ui = new UiController();

var rngProvider = new RngProvider(12345);
var lootGen = new LootGenerator();
var drop = lootGen.Generate(rngProvider.For(RngStreamId.Loot), "Ranger", 1, 1);
new PickupLootUseCase(tx, player).Execute(new PickupLootCommand(drop));

var world = new EcsWorld();
var playerEntity = world.Create();
var enemyEntity = world.Create();
var lootEntity = world.Create();
_ = (playerEntity, enemyEntity, lootEntity);

var sceneMeshes = new[]
{
    new Mesh("floor", 4, 6),
    new Mesh("player_capsule", 64, 96),
    new Mesh("enemy_capsule", 64, 96),
    new Mesh("loot_cube", 8, 36)
};

var loop = new MainLoop(window, scheduler,
    fixedUpdate: () => { },
    render: () =>
    {
        renderer.BeginFrame();
        _ = sceneMeshes.Length;
        Console.WriteLine(ui.RenderHud(100, 80));
        renderer.EndFrame();
    });
loop.RunFrames();
Console.WriteLine("Demo finished.");
