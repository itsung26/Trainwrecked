using Godot;
using Godot.Collections;
using System;

[GlobalClass, Tool, Icon("res://addons/at-icons/node/archive.svg")]
public partial class InventoryComponent : Component
{
    public int Count => _items.Count;

    [Export] public int Capacity
    {
        get => _capacity;
        set
        {
            if (!Engine.IsEditorHint())
            {
                // Abort if items would be clipped from the resize.
                if (value < Count)
                {
                    return;
                }
            }

            _capacity = Mathf.Max(1, value);
            EmitSignal(SignalName.PropertyChanged);
        }
    }

    protected readonly NonNullableArray<ItemDefinition> _items = new();
    private int _capacity = 64;

    [Signal]
    public delegate void RequestDropItemEventHandler(string id);

    public void Add(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (IsFull())
        {
            throw new InvalidOperationException("Inventory is full. Cannot add.");
        }

        _items.Add(item);
        EmitSignal(SignalName.PropertyChanged);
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

    public bool IsFull()
    {
        return _items.Count >= Capacity;
    }

    public bool IsEmpty()
    {
        return _items.Count == 0;
    }

    public void Discard(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);
        if (NumberOf(itemId) == 0)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        int i = IndexOfItem(itemId);
        _items.RemoveAt(i);
        EmitSignal(SignalName.PropertyChanged);
    }

    public void DiscardAll()
    {
        _items.Clear();
        EmitSignal(SignalName.PropertyChanged);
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
    private int IndexOfItem(string itemId)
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
