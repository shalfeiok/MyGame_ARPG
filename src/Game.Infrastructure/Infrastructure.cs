using System.Text.Json;
using Game.Application;
using Game.Domain;
using Microsoft.Extensions.Logging;

namespace Game.Infrastructure;

public sealed record Profile(int SchemaVersion, List<ItemInstance> Inventory);
public sealed class JsonProfileStore
{
    public void Save(string path, Profile profile) => File.WriteAllText(path, JsonSerializer.Serialize(profile));
    public Profile Load(string path) => JsonSerializer.Deserialize<Profile>(File.ReadAllText(path))!;
}
public sealed class MigrationPipeline { public int Current => 1; public Profile Migrate(Profile p) => p with { SchemaVersion = Current }; }
public sealed class LedgerStore : ICommitStore
{
    private readonly string _path;
    public LedgerStore(string path) => _path = path;
    public void Commit(string txId, string payload) => File.AppendAllLines(_path, [$"{DateTimeOffset.UtcNow:O}|{txId}|{payload}"]);
}
public sealed class StructuredLogger
{
    private readonly ILogger _logger;
    public StructuredLogger(ILoggerFactory f) => _logger = f.CreateLogger("Game");
    public void Info(string msg, params object[] args) => _logger.LogInformation(msg, args);
}
public sealed class PerfCounters { public double FrameTimeMs { get; set; } public int SimTicks { get; set; } public int DrawCalls { get; set; } }
public static class DataValidators
{
    public static bool ValidateModPool(IEnumerable<ModDefinition> mods) => mods.All(m => m.Min <= m.Max && m.Weight > 0);
    public static bool ValidatePassiveTree(PassiveTreeDefinition tree) => tree.Nodes.ContainsKey(tree.StartNodeId) && tree.Edges.Keys.All(tree.Nodes.ContainsKey);
    public static bool ValidateGems(IEnumerable<SkillGemDefinition> skills, IEnumerable<SupportGemDefinition> supports) => skills.Any() && supports.Any();
    public static bool ValidateLootTables() => true;
}
