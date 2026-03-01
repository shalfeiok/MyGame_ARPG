using FluentAssertions;
using Game.Domain;

namespace Game.Domain.Tests;

public class DeterministicRngTests
{
    [Fact] public void SameSeedProducesSameSequence()
    {
        var p1 = new RngProvider(42); var p2 = new RngProvider(42);
        var a = Enumerable.Range(0, 100).Select(_ => p1.For(RngStreamId.Combat).NextUInt()).ToArray();
        var b = Enumerable.Range(0, 100).Select(_ => p2.For(RngStreamId.Combat).NextUInt()).ToArray();
        a.Should().Equal(b);
    }
}

public class ModifierAlgebraTests
{
    [Fact] public void IncreasedSumsAndMoreMultiplies()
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
    [Fact] public void RespectsPrefixSuffixCaps()
    {
        var gen = new PoeItemGenerator();
        var baseDef = new ItemBaseDefinition("sword",1,6,[]);
        var pool = Enumerable.Range(0,20).Select(i=>new ModDefinition($"m{i}", i%2==0,1,$"g{i}",1,TagSet.Attack,1,2,10)).ToArray();
        var item = gen.Generate(new XorShift32(1), baseDef, pool, 80);
        item.Prefixes.Count.Should().BeLessOrOrEqualTo(3);
        item.Suffixes.Count.Should().BeLessOrOrEqualTo(3);
    }
}

public class SkillBuildCompilerTests
{
    [Fact] public void ExplainsRejectedSupports()
    {
        var c = new SkillBuildCompiler();
        var skill = new SkillGemDefinition("fireball", TagSet.Spell|TagSet.Fire, 10, 5);
        var compiled = c.Compile(skill,[new("proj",TagSet.Projectile,TagSet.None,SupportEffectKind.MoreDamage,.5f,1)]);
        compiled.Rejected.Should().ContainSingle();
    }
}

public class PassiveTreeRulesTests
{
    [Fact] public void RequiresAdjacency()
    {
        var def = new PassiveTreeDefinition{StartNodeId="A",Nodes=new(){["A"]=new("A","Start",0,0,[],TagSet.None),["B"]=new("B","B",0,0,[],TagSet.None)},Edges=new(){["A"]=new(){"B"},["B"]=new(){"A"}}};
        var s = new PassiveTreeState();
        s.Allocate(def,"A").Should().BeTrue();
        s.Allocate(def,"B").Should().BeTrue();
    }
}

public class CurrencyActionEngineTests
{
    [Fact] public void ProducesLedgerEntry()
    {
        var item = new ItemInstance{BaseId="x",Ilvl=1};
        var action = new CurrencyActionDefinition("reroll", _ => true, (rng, i) => i.Sockets.Add(new(SocketColor.R,null)), false);
        var e = new CurrencyActionEngine().Apply("tx", action, new XorShift32(2), item);
        e.ActionId.Should().Be("reroll");
    }
}
