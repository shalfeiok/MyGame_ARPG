# MyGame_ARPG (.NET 8)

Минимальный ARPG каркас без Unity/UE: Veldrid + SDL2 + ImGui.NET, многослойная архитектура, детерминированный domain core (PoE/D3-inspired).

## Prerequisites
- .NET 8 SDK
- Windows x64 (рекомендован D3D11 backend)

## Build
```bash
dotnet restore
 dotnet build Game.sln -c Release
```

## Run demo
```bash
dotnet run --project src/Game.Demo/Game.Demo.csproj
```

## Hotkeys
- `I` Inventory
- `C` Character
- `P` Passive Tree
- `K` Skills
- `O` Craft
- `Alt` toggle loot labels

## Known limitations
- Рендер-пайплайн и ImGui интеграция реализованы как минимальный каркас API/слоёв.
- Smoke test без реального GPU окна в CI headless режиме.
