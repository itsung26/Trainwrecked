using Godot;
using System;

[GlobalClass, Tool, Icon("res://addons/at-icons/node/archive.svg")]
public partial class InventoryComponent : Component
{
    public int Count => _items.Count;

    protected readonly NonNullableArray<ItemDefinition> _items = new();

    [Signal] public delegate void RequestDropItemEventHandler(string id);
    [Signal] public delegate void ItemAddedEventHandler(string id);
    [Signal] public delegate void ItemRemovedEventHandler(string id);
    [Signal] public delegate void EmptiedEventHandler();

    public virtual void Add(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        _items.Add(item);
        EmitSignal(SignalName.ItemAdded, item.Id);
        QueuePropertyChanged();
    }

    public bool Contains(string itemId)
    {
        if (itemId is null)
        {
            return false;
        }

        return IndexOfItem(itemId) != -1;
    }

    public int NumberOf(string itemId)
    {
        int t = 0;
        foreach (var ItemDef in _items)
        {
            if (string.Equals(ItemDef.Id, itemId))
            {
                t += 1;
            }
        }
        
        return t;
    }

    public bool IsEmpty()
    {
        return _items.Count == 0;
    }

    public virtual void Discard(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);
        if (NumberOf(itemId) == 0)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        int i = IndexOfItem(itemId);
        _items.RemoveAt(i);
        EmitSignal(SignalName.ItemRemoved, itemId);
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

        NonNullableArray<ItemDefinition> snapshot = new(_items);
        _items.Clear();

        foreach (var item in snapshot)
        {
            EmitSignal(SignalName.ItemRemoved, item.Id);
        }
        EmitSignal(SignalName.Emptied);
        QueuePropertyChanged();
    }

    public NonNullableArray<ItemDefinition> GetItemsSnapshot()
    {
        return new(_items);
    }

    public void Drop(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);
        if (NumberOf(itemId) == 0)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        EmitSignal(SignalName.RequestDropItem, itemId);
    }
    public override string ToString()
    {
        string prefix = $"{Name}: ";
        return prefix + _items.ToString();
    }

    // Returns the first index of itemId, or -1 if none match.
    protected int IndexOfItem(string itemId)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, itemId))
            {
                return i;
            }
        }

        return -1;
    }
}
