using Game.Application;
using Game.Domain;

namespace Game.UI;

public readonly record struct WindowId(string Value);
public sealed record WindowState(WindowId Id, bool Open, int Z, bool Focused);
public sealed class LayoutState { public Dictionary<string, WindowState> Windows { get; } = new(); }
public sealed class UiRefreshBatcher(TimeSpan throttle)
{
    private DateTime _next = DateTime.MinValue;
    public bool ShouldRefresh() { if (DateTime.UtcNow < _next) return false; _next = DateTime.UtcNow.Add(throttle); return true; }
}

public sealed class UiController
{
    public LayoutState Layout { get; } = new();
    public bool AltLabels { get; private set; }
    public void Toggle(string id){ var key=id; Layout.Windows[key]=Layout.Windows.TryGetValue(key,out var w)?w with { Open=!w.Open }:new(new WindowId(key),true,Layout.Windows.Count+1,true); }
    public void SetAlt(bool state) => AltLabels = state;
    public string RenderInventory(PlayerState s) => $"Inventory: {s.Inventory.Count}";
    public string RenderCharacter(PlayerState s) => $"Equipment: {s.Equipment.Count}";
    public string RenderSocketInspector(ItemInstance item) => $"Sockets: {item.Sockets.Count}";
    public string RenderSkills(IEnumerable<CompiledSkill> c) => string.Join(';', c.Select(x=>x.Explain));
    public string RenderPassive(PassiveTreeState t) => $"Allocated: {t.Allocated.Count}";
    public string RenderCraft() => "Craft actions";
    public string RenderHud(int hp, int mp) => $"HP {hp} MP {mp} ALT={AltLabels}";
}
