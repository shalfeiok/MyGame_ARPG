using System.Diagnostics;
namespace Game.Platform;

public interface IGameClock { double NowSeconds { get; } }
public sealed class HighResClock : IGameClock { public double NowSeconds => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency; }

public sealed class FixedTickScheduler
{
    private readonly double _fixedStep;
    private double _accumulator;
    public long TickIndex { get; private set; }
    public FixedTickScheduler(double fixedStep = 1.0 / 60.0) => _fixedStep = fixedStep;
    public int Accumulate(double frameDt)
    {
        _accumulator += frameDt;
        var ticks = 0;
        while (_accumulator >= _fixedStep)
        {
            _accumulator -= _fixedStep;
            TickIndex++;
            ticks++;
        }
        return ticks;
    }
}

public sealed record InputState(HashSet<string> KeysDown, bool LeftMouseDown, float MouseX, float MouseY)
{
    public bool IsKeyDown(string key) => KeysDown.Contains(key);
}

public sealed class AppWindow
{
    public bool Exists { get; private set; } = true;
    public string Title { get; }
    public int Width { get; }
    public int Height { get; }
    public AppWindow(string title, int width = 1280, int height = 720) { Title = title; Width = width; Height = height; }
    public void PollEvents(InputState _) { }
    public void Close() => Exists = false;
}
