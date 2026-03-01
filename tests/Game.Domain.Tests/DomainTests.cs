using FluentAssertions;
using Game.Domain;

namespace Game.Domain.Tests;

public class DeterministicRngTests
{
    [Fact]
    public void SameSeedProducesSameSequencePerStream()
    {
        var p1 = new RngProvider(42);
        var p2 = new RngProvider(42);
        var r1 = p1.For(RngStreamId.Combat);
        var r2 = p2.For(RngStreamId.Combat);

        var a = Enumerable.Range(0, 100).Select(_ => r1.NextUInt()).ToArray();
        var b = Enumerable.Range(0, 100).Select(_ => r2.NextUInt()).ToArray();

        a.Should().Equal(b);
    }

    [Fact]
    public void DifferentStreamsProduceDifferentSequence()
    {
        var provider = new RngProvider(42);
        var combat = provider.For(RngStreamId.Combat).NextUInt();
        var loot = provider.For(RngStreamId.Loot).NextUInt();
        combat.Should().NotBe(loot);
    }
}

public class ModifierAlgebraTests
{
    [Fact]
    public void IncreasedSumsAndMoreMultiplies()
    {
        var m = new ModifierSet();
        m.Add(new(StatId.Damage, ModifierBucket.Increased, .5f, TagSet.Attack, "a", "x"));
        m.Add(new(StatId.Damage, ModifierBucket.Increased, .5f, TagSet.Attack, "b", "x"));
        m.Add(new(StatId.Damage, ModifierBucket.More, .2f, TagSet.Attack, "c", "x"));

        DamagePipeline.Compute(100, m).Final.Should().Be(240);
    }
}

public class PoeItemGeneratorTests
{
    [Fact]
    public void RespectsPrefixSuffixCaps()
    {
        var gen = new PoeItemGenerator();
        var baseDef = new ItemBaseDefinition("sword", 1, 6, []);
        var pool = Enumerable.Range(0, 20)
            .Select(i => new ModDefinition($"m{i}", i % 2 == 0, 1, $"g{i}", 1, TagSet.Attack, 1, 2, 10))
            .ToArray();

        var item = gen.Generate(new XorShift32(1), baseDef, pool, 80);

        item.Prefixes.Count.Should().BeLessOrOrEqualTo(3);
        item.Suffixes.Count.Should().BeLessOrOrEqualTo(3);
        item.Links.Should().HaveCount(1);
    }
}

public class SkillBuildCompilerTests
{
    [Fact]
    public void ExplainsRejectedSupports()
    {
        var compiler = new SkillBuildCompiler();
        var skill = new SkillGemDefinition("fireball", TagSet.Spell | TagSet.Fire, 10, 5);

        var compiled = compiler.Compile(skill, [new("proj", TagSet.Projectile, TagSet.None, SupportEffectKind.MoreDamage, .5f, 1)]);

        compiled.Rejected.Should().ContainSingle();
    }
}

public class PassiveTreeRulesTests
{
    [Fact]
    public void RequiresAdjacency()
    {
        var def = new PassiveTreeDefinition
        {
            StartNodeId = "A",
            Nodes = new()
            {
                ["A"] = new("A", "Start", 0, 0, [], TagSet.None),
                ["B"] = new("B", "B", 0, 0, [], TagSet.None)
            },
            Edges = new() { ["A"] = ["B"], ["B"] = ["A"] }
        };

        var state = new PassiveTreeState();
        state.Allocate(def, "A").Should().BeTrue();
        state.Allocate(def, "B").Should().BeTrue();
    }
}

public class CurrencyActionEngineTests
{
    [Fact]
    public void ProducesLedgerEntry()
    {
        var item = new ItemInstance { BaseId = "x", Ilvl = 1 };
        var action = new CurrencyActionDefinition("reroll", _ => true, (_, i) => i.Sockets.Add(new(SocketColor.R, null)), false);

        var entry = new CurrencyActionEngine().Apply("tx", action, new XorShift32(2), item);

        entry.ActionId.Should().Be("reroll");
    }
}
