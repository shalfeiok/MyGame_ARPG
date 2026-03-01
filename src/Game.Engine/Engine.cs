using Game.Platform;

namespace Game.Engine;

public readonly record struct EntityId(int Value);

public sealed class ComponentStore<T> where T : notnull
{
    private readonly Dictionary<int, T> _map = new();
    public void Set(EntityId id, T c) => _map[id.Value] = c;
    public bool TryGet(EntityId id, out T? c) => _map.TryGetValue(id.Value, out c);
    public IEnumerable<KeyValuePair<int,T>> All() => _map;
}

public interface ISystem { void Update(float dt); }

public sealed class EcsWorld
{
    private int _next = 1;
    private readonly List<ISystem> _systems = new();
    public EntityId Create() => new(_next++);
    public void AddSystem(ISystem system) => _systems.Add(system);
    public void Update(float dt) { foreach (var s in _systems) s.Update(dt); }
}

public sealed class JobSystem : IDisposable
{
    private readonly List<Task> _tasks = new();
    public void Enqueue(Action action) => _tasks.Add(Task.Run(action));
    public async Task DrainAsync() { await Task.WhenAll(_tasks); _tasks.Clear(); }
    public void Dispose() { }
}

public sealed class ResourceManager
{
    private readonly Dictionary<string, object> _resources = new();
    public T GetOrAdd<T>(string key, Func<T> factory) where T : notnull => (T)(_resources.TryGetValue(key, out var o) ? o : _resources[key] = factory()!);
}

public sealed class MainLoop
{
    private readonly AppWindow _window;
    private readonly FixedTickScheduler _scheduler;
    private readonly Action _render;
    private readonly Action _fixed;
    public MainLoop(AppWindow window, FixedTickScheduler scheduler, Action fixedUpdate, Action render) { _window = window; _scheduler = scheduler; _fixed = fixedUpdate; _render = render; }
    public void RunFrames(int maxFrames = 3, double dt = 1.0 / 60)
    {
        var input = new InputState(new(), false, 0, 0);
        for (var frame = 0; frame < maxFrames && _window.Exists; frame++)
        {
            _window.PollEvents(input);
            var ticks = _scheduler.Accumulate(dt);
            for (var i = 0; i < ticks; i++) _fixed();
            _render();
        }
    }
}
