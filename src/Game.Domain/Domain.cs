namespace Game.Domain;

public readonly record struct SimTime(long TickIndex, float FixedDeltaTime);
public enum RngStreamId { Combat, Loot, AI, World, Craft }
public interface IRng { uint NextUInt(); int NextInt(int min, int max); float NextFloat(); }

public sealed class XorShift32(uint seed) : IRng
{
    private uint _state = seed == 0 ? 2463534242u : seed;
    public uint NextUInt() { var x = _state; x ^= x << 13; x ^= x >> 17; x ^= x << 5; _state = x; return x; }
    public int NextInt(int min, int max) => min + (int)(NextUInt() % (uint)(max - min));
    public float NextFloat() => (NextUInt() & 0xFFFFFF) / (float)0x1000000;
}

public sealed class RngProvider
{
    private readonly uint _seed;
    public RngProvider(uint seed) => _seed = seed;
    public IRng For(RngStreamId id) => new XorShift32(_seed ^ ((uint)id + 1) * 2654435761u);
}

public enum StatId { Life, Mana, Armor, Damage, CritChance }
[Flags] public enum TagSet { None = 0, Attack = 1, Spell = 2, Fire = 4, Cold = 8, Physical = 16, Projectile = 32, Minion = 64 }
public enum ModifierBucket { Base, Add, Increased, More, Conversion, GainAsExtra, Cap }
public sealed record Modifier(StatId StatId, ModifierBucket Bucket, float Value, TagSet ScopeTags, string SourceId, string SourceType);
public sealed class ModifierSet { public List<Modifier> Items { get; } = []; public void Add(Modifier m) => Items.Add(m); }

public sealed class StatSheet
{
    public float Compute(StatId id, float baseValue, ModifierSet mods)
    {
        var rel = mods.Items.Where(m => m.StatId == id).ToList();
        var add = rel.Where(m => m.Bucket == ModifierBucket.Add).Sum(m => m.Value);
        var inc = rel.Where(m => m.Bucket == ModifierBucket.Increased).Sum(m => m.Value);
        var more = rel.Where(m => m.Bucket == ModifierBucket.More).Aggregate(1f, (acc, m) => acc * (1f + m.Value));
        var cap = rel.LastOrDefault(m => m.Bucket == ModifierBucket.Cap)?.Value ?? float.MaxValue;
        return MathF.Min((baseValue + add) * (1f + inc) * more, cap);
    }
}

public sealed record DamageBreakdown(float Base, float Add, float Increased, float More, float Final, string Explain);
public static class DamagePipeline
{
    public static DamageBreakdown Compute(float baseDamage, ModifierSet mods)
    {
        var add = mods.Items.Where(x => x.StatId == StatId.Damage && x.Bucket == ModifierBucket.Add).Sum(x => x.Value);
        var inc = mods.Items.Where(x => x.StatId == StatId.Damage && x.Bucket == ModifierBucket.Increased).Sum(x => x.Value);
        var more = mods.Items.Where(x => x.StatId == StatId.Damage && x.Bucket == ModifierBucket.More).Aggregate(1f, (acc, m) => acc * (1 + m.Value));
        var final = (baseDamage + add) * (1 + inc) * more;
        return new(baseDamage, add, inc, more, final, $"Base→Add→Inc→More: {final:0.###}");
    }
}

public enum ItemRarity { Common, Magic, Rare, Legendary }
public sealed record WorldDropModel(Guid ItemId, ItemRarity Rarity, float X, float Y, string Label, bool ShowLabel);

public sealed class LootGenerator
{
    public WorldDropModel Generate(IRng rng, string playerClass, float x, float y, bool showLabels = false)
    {
        var rarityRoll = rng.NextFloat();
        var rarity = rarityRoll > .98f ? ItemRarity.Legendary : rarityRoll > .85f ? ItemRarity.Rare : rarityRoll > .55f ? ItemRarity.Magic : ItemRarity.Common;
        Span<byte> guidBytes = stackalloc byte[16];
        for (var i = 0; i < 16; i++) guidBytes[i] = (byte)(rng.NextUInt() & 0xFF);
        var itemId = new Guid(guidBytes);
        return new(itemId, rarity, x, y, $"{playerClass} drop {rarity}", showLabels);
    }
}

public enum SocketColor { R, G, B, W }
public sealed record SocketModel(SocketColor Color, string? GemRef);
public sealed record LinkGroup(int[] SocketIndices);
public sealed record ItemBaseDefinition(string Id, int ReqLevel, int SocketMax, Modifier[] ImplicitMods);
public sealed record ModDefinition(string Id, bool IsPrefix, int Tier, string GroupId, int RequiredIlvl, TagSet Tags, float Min, float Max, int Weight);

public sealed class ItemInstance
{
    public Guid Guid { get; init; } = Guid.NewGuid();
    public required string BaseId { get; init; }
    public int Ilvl { get; init; }
    public List<Modifier> Prefixes { get; } = [];
    public List<Modifier> Suffixes { get; } = [];
    public List<SocketModel> Sockets { get; } = [];
    public List<LinkGroup> Links { get; } = [];
}

public sealed class PoeItemGenerator
{
    public ItemInstance Generate(IRng rng, ItemBaseDefinition itemBase, IReadOnlyList<ModDefinition> pool, int ilvl)
    {
        var item = new ItemInstance { BaseId = itemBase.Id, Ilvl = ilvl };
        var usedGroups = new HashSet<string>();

        foreach (var md in pool.Where(m => m.RequiredIlvl <= ilvl).OrderByDescending(m => m.Weight))
        {
            if (usedGroups.Contains(md.GroupId)) continue;
            var roll = md.Min + (md.Max - md.Min) * rng.NextFloat();
            var mod = new Modifier(StatId.Damage, md.IsPrefix ? ModifierBucket.Add : ModifierBucket.Increased, roll, md.Tags, md.Id, md.IsPrefix ? "Prefix" : "Suffix");
            if (md.IsPrefix && item.Prefixes.Count < 3) { item.Prefixes.Add(mod); usedGroups.Add(md.GroupId); }
            if (!md.IsPrefix && item.Suffixes.Count < 3) { item.Suffixes.Add(mod); usedGroups.Add(md.GroupId); }
            if (item.Prefixes.Count >= 3 && item.Suffixes.Count >= 3) break;
        }

        var socketCount = Math.Min(itemBase.SocketMax, 1 + rng.NextInt(0, itemBase.SocketMax));
        for (var i = 0; i < socketCount; i++) item.Sockets.Add(new SocketModel((SocketColor)rng.NextInt(0, 4), null));
        item.Links.Add(new LinkGroup(Enumerable.Range(0, socketCount).ToArray()));
        return item;
    }
}

public sealed record SkillGemDefinition(string Id, TagSet Tags, float BaseDamage, float ManaCost);
public enum SupportEffectKind { AddFlatDamage, IncreasedDamage, MoreDamage, ManaMultiplier }
public sealed record SupportGemDefinition(string Id, TagSet RequiredTags, TagSet ForbiddenTags, SupportEffectKind Kind, float Value, int Order);
public sealed record CompiledSkill(string SkillId, TagSet Tags, float Damage, float ManaCost, string Explain, IReadOnlyList<string> Applied, IReadOnlyList<string> Rejected);

public sealed class SkillBuildCompiler
{
    public CompiledSkill Compile(SkillGemDefinition skill, IEnumerable<SupportGemDefinition> supports)
    {
        var dmg = skill.BaseDamage;
        var mana = skill.ManaCost;
        var applied = new List<string>();
        var rejected = new List<string>();

        foreach (var support in supports.OrderBy(x => x.Order).ThenBy(x => x.Id))
        {
            if ((skill.Tags & support.RequiredTags) != support.RequiredTags || (skill.Tags & support.ForbiddenTags) != 0)
            {
                rejected.Add($"{support.Id}: tag mismatch");
                continue;
            }

            applied.Add(support.Id);
            switch (support.Kind)
            {
                case SupportEffectKind.AddFlatDamage: dmg += support.Value; break;
                case SupportEffectKind.IncreasedDamage: dmg *= 1 + support.Value; break;
                case SupportEffectKind.MoreDamage: dmg *= 1 + support.Value; break;
                case SupportEffectKind.ManaMultiplier: mana *= support.Value; break;
            }
        }

        return new(skill.Id, skill.Tags, dmg, mana, $"Applied[{string.Join(',', applied)}] Damage={dmg:0.##}, Mana={mana:0.##}", applied, rejected);
    }
}

public sealed record PassiveNode(string Id, string Name, int X, int Y, Modifier[] Effects, TagSet Tags);
public sealed class PassiveTreeDefinition
{
    public required string StartNodeId { get; init; }
    public required Dictionary<string, PassiveNode> Nodes { get; init; }
    public required Dictionary<string, HashSet<string>> Edges { get; init; }
}

public sealed class PassiveTreeState
{
    public HashSet<string> Allocated { get; } = [];

    public bool Allocate(PassiveTreeDefinition definition, string nodeId)
    {
        if (!definition.Nodes.ContainsKey(nodeId)) return false;
        if (Allocated.Count == 0 && nodeId == definition.StartNodeId) { Allocated.Add(nodeId); return true; }
        if (Allocated.Any(allocated => definition.Edges[allocated].Contains(nodeId))) { Allocated.Add(nodeId); return true; }
        return false;
    }

    public bool Respec(PassiveTreeDefinition definition, string nodeId)
    {
        if (!Allocated.Contains(nodeId) || nodeId == definition.StartNodeId) return false;
        var candidate = Allocated.ToHashSet();
        candidate.Remove(nodeId);
        if (!IsConnected(definition, candidate)) return false;
        return Allocated.Remove(nodeId);
    }

    private static bool IsConnected(PassiveTreeDefinition definition, HashSet<string> allocated)
    {
        if (!allocated.Contains(definition.StartNodeId)) return false;
        var queue = new Queue<string>();
        var visited = new HashSet<string> { definition.StartNodeId };
        queue.Enqueue(definition.StartNodeId);
        while (queue.TryDequeue(out var node))
            foreach (var edge in definition.Edges[node])
                if (allocated.Contains(edge) && visited.Add(edge)) queue.Enqueue(edge);

        return allocated.All(visited.Contains);
    }

    public IEnumerable<PassiveNode> Search(PassiveTreeDefinition definition, string query) =>
        definition.Nodes.Values.Where(node => node.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                              node.Tags.ToString().Contains(query, StringComparison.OrdinalIgnoreCase));
}

public sealed record CurrencyActionDefinition(string Id, Func<ItemInstance, bool> TargetFilter, Action<IRng, ItemInstance> Transform, bool Irreversible);
public sealed record LedgerEntry(string TxId, string ActionId, Guid ItemGuid, int BeforeHash, int AfterHash, long Timestamp);

public sealed class CurrencyActionEngine
{
    public LedgerEntry Apply(string txId, CurrencyActionDefinition action, IRng rng, ItemInstance item)
    {
        if (!action.TargetFilter(item)) throw new InvalidOperationException("Target filter failed");
        var before = item.GetHashCode();
        action.Transform(rng, item);
        var after = item.GetHashCode();
        return new(txId, action.Id, item.Guid, before, after, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }
}

public sealed record FlaskDefinition(string Id, int MaxCharges, int ConsumeCharges, float DurationSeconds, Modifier[] Effects);
public sealed class FlaskInstance(FlaskDefinition definition)
{
    public int Charges { get; private set; } = definition.MaxCharges;
    public bool Active { get; private set; }
    public float Remaining { get; private set; }

    public bool Use()
    {
        if (Charges < definition.ConsumeCharges) return false;
        Charges -= definition.ConsumeCharges;
        Active = true;
        Remaining = definition.DurationSeconds;
        return true;
    }

    public void Tick(float dt)
    {
        if (!Active) return;
        Remaining -= dt;
        if (Remaining <= 0) { Active = false; Remaining = 0; }
    }

    public void Gain(int amount) => Charges = Math.Min(definition.MaxCharges, Charges + amount);
}
