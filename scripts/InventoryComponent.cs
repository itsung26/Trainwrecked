using Godot;
using System;
using System.Reflection.Metadata.Ecma335;

[GlobalClass, Tool, Icon("res://addons/at-icons/node/archive.svg")]
public partial class InventoryComponent : Component
{
    public int Count => _items.Count;

    protected readonly NonNullableArray<InventoryItem> _items = new();

    [Signal] public delegate void RequestDropItemEventHandler(InventoryItem itemToDrop);
    [Signal] public delegate void ItemAddedEventHandler(InventoryItem itemAdded);
    [Signal] public delegate void ItemRemovedEventHandler(InventoryItem itemRemoved);
    [Signal] public delegate void EmptiedEventHandler();

    public virtual void Add(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        // No items in the inventory are allowed to point to the same object.
        if (Contains(item))
        {
            throw new InvalidOperationException("Item is already in inventory.");
        }

        _items.Add(item);
        EmitSignal(SignalName.ItemAdded, item);
        QueuePropertyChanged();
    }

    // Moves {item} from this inventory to {destination}.
    public void Transfer(InventoryItem item, InventoryComponent destination)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(destination);

        if (!Contains(item))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        if (destination == this)
        {
            return;
        }

        destination.Add(item);
        Discard(item);
    }

    // If {item} can be moved to {destination}, transfers it and returns true.
    // If it cannot, returns false and does not transfer.
    public bool TryTransfer(InventoryItem item, InventoryComponent destination)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(destination);

        if (!Contains(item))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        if (destination == this)
        {
            return true;
        }

        if (destination.Contains(item))
        {
            return false;
        }

        if (destination is GridInventoryComponent gridDestination)
        {
            if (!gridDestination.TryAdd(item))
            {
                return false;
            }
        }
        else
        {
            destination.Add(item);
        }

        Discard(item);
        return true;
    }

    public bool Contains(InventoryItem item)
    {
        if (item is null)
        {
            return false;
        }

        foreach (var inventoryItem in _items)
        {
            if (ReferenceEquals(inventoryItem, item))
            {
                return true;
            }
        }

        return false;
    }

    public bool Contains(ItemDefinition itemDef)
    {
        if (itemDef is null)
        {
            return false;
        }

        return NumberOf(itemDef) > 0;
    }

    public bool Contains(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        bool succeeded = ItemDatabaseAccessor.TryGet(itemId, out ItemDefinition item);
        if (succeeded)
        {
            return Contains(item);
        }

        return false;
    }

    // Returns the number of items in the inventory that are
    // bound to the same item definition as {itemDef}.
    public int NumberOf(ItemDefinition itemDef)
    {
        if (itemDef is null)
        {
            return 0;
        }

        int t = 0;
        foreach (var item in _items)
        {
            if (itemDef.Equals(item.Definition))
            {
                t += 1;
            }
        }
        
        return t;
    }

    public int NumberOf(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return 0;
        }

        bool succeeded = ItemDatabaseAccessor.TryGet(itemId, out ItemDefinition item);
        if (succeeded)
        {
            return NumberOf(item);
        }

        return 0;
    }

    public bool IsEmpty()
    {
        return _items.Count == 0;
    }

    public virtual void Discard(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!Contains(item))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        int i = IndexOfItem(item);
        _items.RemoveAt(i);
        EmitSignal(SignalName.ItemRemoved, item);
        if (IsEmpty())
        {
            EmitSignal(SignalName.Emptied);
        }
        QueuePropertyChanged();
    }

    public virtual void DiscardAll()
    {
        if (IsEmpty())
        {
            return;
        }

        NonNullableArray<InventoryItem> snapshot = new(_items);
        _items.Clear();

        foreach (var item in snapshot)
        {
            EmitSignal(SignalName.ItemRemoved, item);
        }
        EmitSignal(SignalName.Emptied);
        QueuePropertyChanged();
    }

    public NonNullableArray<InventoryItem> GetItemsSnapshot()
    {
        return new(_items);
    }

    // Triggers a {RequestDropItem} signal emission. Does not modify the
    // inventory contents.
    public void Drop(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!Contains(item))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        EmitSignal(SignalName.RequestDropItem, item);
    }

    public override string ToString()
    {
        string prefix = $"{Name}: ";
        return prefix + _items.ToString();
    }

    // Returns the first index of item, or -1 if none match.
    protected int IndexOfItem(InventoryItem item)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (ReferenceEquals(item, _items[i]))
            {
                return i;
            }
        }

        return -1;
    }
}
