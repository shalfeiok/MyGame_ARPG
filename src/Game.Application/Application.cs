using Game.Domain;

namespace Game.Application;

public interface IEventBus
{
    void Publish<T>(T evt);
    void Subscribe<T>(Action<T> handler);
}

public sealed class InProcessEventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();

    public void Publish<T>(T evt)
    {
        if (!_handlers.TryGetValue(typeof(T), out var handlers)) return;
        foreach (var handler in handlers) ((Action<T>)handler)(evt);
    }

    public void Subscribe<T>(Action<T> handler)
    {
        if (!_handlers.TryGetValue(typeof(T), out var list)) _handlers[typeof(T)] = list = [];
        list.Add(handler);
    }
}

public interface ICommitStore { void Commit(string txId, string payload); }
public sealed record TransactionContext(string TxId, string IdempotencyKey);

public sealed class TransactionRunner(IEventBus eventBus, ICommitStore commitStore)
{
    public T Run<T>(string txId, string idempotencyKey, Func<T> apply, Action<T>? validate = null)
    {
        var context = Begin(txId, idempotencyKey);
        var result = apply();
        validate?.Invoke(result);
        eventBus.Publish(result!);
        commitStore.Commit(context.TxId, context.IdempotencyKey);
        return result;
    }

    private static TransactionContext Begin(string txId, string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(txId)) throw new ArgumentException("txId is required", nameof(txId));
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new ArgumentException("idempotency key is required", nameof(idempotencyKey));
        return new TransactionContext(txId, idempotencyKey);
    }
}

public sealed record PlayerState(
    List<ItemInstance> Inventory,
    Dictionary<string, ItemInstance?> Equipment,
    Dictionary<string, string> Hotbar,
    PassiveTreeState PassiveTree,
    List<FlaskInstance> Flasks);

public sealed record PickupLootCommand(WorldDropModel Drop);
public sealed class PickupLootUseCase(TransactionRunner tx, PlayerState player)
{
    public void Execute(PickupLootCommand command) =>
        tx.Run($"pickup-{command.Drop.ItemId}", command.Drop.ItemId.ToString(), () =>
        {
            player.Inventory.Add(new ItemInstance { BaseId = "loot", Ilvl = 1 });
            return command.Drop.ItemId;
        });
}

public sealed record EquipItemCommand(string Slot, ItemInstance Item);
public sealed class EquipItemUseCase(TransactionRunner tx, PlayerState player)
{ public void Execute(EquipItemCommand command) => tx.Run(Guid.NewGuid().ToString(), $"equip-{command.Item.Guid}", () => player.Equipment[command.Slot] = command.Item); }

public sealed record UnequipItemCommand(string Slot);
public sealed class UnequipItemUseCase(TransactionRunner tx, PlayerState player)
{ public void Execute(UnequipItemCommand command) => tx.Run(Guid.NewGuid().ToString(), $"unequip-{command.Slot}", () => player.Equipment[command.Slot] = null); }

public sealed record InsertGemCommand(ItemInstance Item, int SocketIndex, string GemId);
public sealed class InsertGemUseCase(TransactionRunner tx)
{ public void Execute(InsertGemCommand command) => tx.Run(Guid.NewGuid().ToString(), $"insert-{command.GemId}", () => command.Item.Sockets[command.SocketIndex] = command.Item.Sockets[command.SocketIndex] with { GemRef = command.GemId }); }

public sealed record RemoveGemCommand(ItemInstance Item, int SocketIndex);
public sealed class RemoveGemUseCase(TransactionRunner tx)
{ public void Execute(RemoveGemCommand command) => tx.Run(Guid.NewGuid().ToString(), $"remove-{command.SocketIndex}", () => command.Item.Sockets[command.SocketIndex] = command.Item.Sockets[command.SocketIndex] with { GemRef = null }); }

public sealed record AssignSkillToHotbarCommand(string Slot, string SkillId);
public sealed class AssignSkillToHotbarUseCase(TransactionRunner tx, PlayerState player)
{ public void Execute(AssignSkillToHotbarCommand command) => tx.Run(Guid.NewGuid().ToString(), $"hotbar-{command.Slot}", () => player.Hotbar[command.Slot] = command.SkillId); }

public sealed record AllocatePassiveNodeCommand(PassiveTreeDefinition Definition, string NodeId);
public sealed class AllocatePassiveNodeUseCase(TransactionRunner tx, PlayerState player)
{ public bool Execute(AllocatePassiveNodeCommand command) => tx.Run(Guid.NewGuid().ToString(), $"alloc-{command.NodeId}", () => player.PassiveTree.Allocate(command.Definition, command.NodeId)); }

public sealed record RespecPassiveNodeCommand(PassiveTreeDefinition Definition, string NodeId);
public sealed class RespecPassiveNodeUseCase(TransactionRunner tx, PlayerState player)
{ public bool Execute(RespecPassiveNodeCommand command) => tx.Run(Guid.NewGuid().ToString(), $"respec-{command.NodeId}", () => player.PassiveTree.Respec(command.Definition, command.NodeId)); }

public sealed record ApplyCurrencyActionCommand(string TxId, CurrencyActionDefinition Action, ItemInstance Item);
public sealed class ApplyCurrencyActionUseCase(TransactionRunner tx, CurrencyActionEngine engine, IRng rng)
{
    public LedgerEntry? Last { get; private set; }
    public void Execute(ApplyCurrencyActionCommand command) => Last = tx.Run(command.TxId, command.Action.Id, () => engine.Apply(command.TxId, command.Action, rng, command.Item));
}

public sealed record UseFlaskCommand(int Index);
public sealed class UseFlaskUseCase(TransactionRunner tx, PlayerState player)
{ public bool Execute(UseFlaskCommand command) => tx.Run(Guid.NewGuid().ToString(), $"flask-{command.Index}", () => player.Flasks[command.Index].Use()); }
