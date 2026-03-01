using Game.Domain;

namespace Game.Application;

public interface IEventBus { void Publish<T>(T evt); void Subscribe<T>(Action<T> handler); }
public sealed class InProcessEventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();
    public void Publish<T>(T evt) { if (_handlers.TryGetValue(typeof(T), out var hs)) foreach (var h in hs) ((Action<T>)h)(evt); }
    public void Subscribe<T>(Action<T> handler) => (_handlers.TryGetValue(typeof(T), out var hs) ? hs : _handlers[typeof(T)] = []).Add(handler);
}
public interface ICommitStore { void Commit(string txId, string payload); }
public sealed class TransactionRunner(IEventBus bus, ICommitStore store)
{
    public void Run<T>(string txId, string idempotencyKey, Func<T> apply)
    {
        var result = apply();
        bus.Publish(result!);
        store.Commit(txId, idempotencyKey);
    }
}

public sealed record PlayerState(List<ItemInstance> Inventory, Dictionary<string, ItemInstance?> Equipment, Dictionary<string, string> Hotbar, PassiveTreeState PassiveTree, List<FlaskInstance> Flasks);

public sealed record PickupLootCommand(WorldDropModel Drop);
public sealed class PickupLootUseCase(TransactionRunner tx, PlayerState player)
{ public void Execute(PickupLootCommand c)=>tx.Run($"pickup-{c.Drop.ItemId}",c.Drop.ItemId.ToString(),()=>player.Inventory.Add(new ItemInstance{BaseId="loot",Ilvl=1})); }

public sealed record EquipItemCommand(string Slot, ItemInstance Item);
public sealed class EquipItemUseCase(TransactionRunner tx, PlayerState player) { public void Execute(EquipItemCommand c)=>tx.Run(Guid.NewGuid().ToString(),$"equip-{c.Item.Guid}",()=>player.Equipment[c.Slot]=c.Item); }
public sealed record UnequipItemCommand(string Slot);
public sealed class UnequipItemUseCase(TransactionRunner tx, PlayerState player) { public void Execute(UnequipItemCommand c)=>tx.Run(Guid.NewGuid().ToString(),$"unequip-{c.Slot}",()=>player.Equipment[c.Slot]=null); }

public sealed record InsertGemCommand(ItemInstance Item, int SocketIndex, string GemId);
public sealed class InsertGemUseCase(TransactionRunner tx){ public void Execute(InsertGemCommand c)=>tx.Run(Guid.NewGuid().ToString(),$"insert-{c.GemId}",()=>c.Item.Sockets[c.SocketIndex]=c.Item.Sockets[c.SocketIndex] with { GemRef = c.GemId }); }
public sealed record RemoveGemCommand(ItemInstance Item, int SocketIndex);
public sealed class RemoveGemUseCase(TransactionRunner tx){ public void Execute(RemoveGemCommand c)=>tx.Run(Guid.NewGuid().ToString(),$"remove-{c.SocketIndex}",()=>c.Item.Sockets[c.SocketIndex]=c.Item.Sockets[c.SocketIndex] with { GemRef = null }); }

public sealed record AssignSkillToHotbarCommand(string Slot, string SkillId);
public sealed class AssignSkillToHotbarUseCase(TransactionRunner tx, PlayerState player) { public void Execute(AssignSkillToHotbarCommand c)=>tx.Run(Guid.NewGuid().ToString(),$"hotbar-{c.Slot}",()=>player.Hotbar[c.Slot]=c.SkillId); }

public sealed record AllocatePassiveNodeCommand(PassiveTreeDefinition Def, string NodeId);
public sealed class AllocatePassiveNodeUseCase(TransactionRunner tx, PlayerState player) { public bool Execute(AllocatePassiveNodeCommand c){ var ok=false; tx.Run(Guid.NewGuid().ToString(),$"alloc-{c.NodeId}",()=>ok=player.PassiveTree.Allocate(c.Def,c.NodeId)); return ok; } }
public sealed record RespecPassiveNodeCommand(PassiveTreeDefinition Def, string NodeId);
public sealed class RespecPassiveNodeUseCase(TransactionRunner tx, PlayerState player) { public bool Execute(RespecPassiveNodeCommand c){ var ok=false; tx.Run(Guid.NewGuid().ToString(),$"respec-{c.NodeId}",()=>ok=player.PassiveTree.Respec(c.Def,c.NodeId)); return ok; } }

public sealed record ApplyCurrencyActionCommand(string TxId, CurrencyActionDefinition Action, ItemInstance Item);
public sealed class ApplyCurrencyActionUseCase(TransactionRunner tx, CurrencyActionEngine engine, IRng rng){ public LedgerEntry? Last{get;private set;} public void Execute(ApplyCurrencyActionCommand c)=>tx.Run(c.TxId,c.Action.Id,()=>Last=engine.Apply(c.TxId,c.Action,rng,c.Item)); }

public sealed record UseFlaskCommand(int Index);
public sealed class UseFlaskUseCase(TransactionRunner tx, PlayerState player) { public bool Execute(UseFlaskCommand c){ var ok=false; tx.Run(Guid.NewGuid().ToString(),$"flask-{c.Index}",()=>ok=player.Flasks[c.Index].Use()); return ok; } }
