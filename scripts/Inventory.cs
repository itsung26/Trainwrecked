using Godot;
using Godot.Collections;
using System;

/// <summary>
/// Inventory system in the form of a node. Duplicates of a single item definition are allowed.
/// </summary>
[GlobalClass, Icon("res://addons/at-icons/node/archive.svg")]
public partial class Inventory : Node
{
    [Export] public int Capacity { get; set; } = 64;

    private readonly NonNullableArray<ItemDefinition> _items = new();

    public void Add(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (IsFull())
        {
            throw new InvalidOperationException("Inventory is full. Cannot add.");
        }

        _items.Add(item);
    }

    public void Remove(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);

        if (!Contains(itemId))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }
        
        int indexToRemove = IndexOfItem(itemId);
        _items.RemoveAt(indexToRemove);
    }

    public bool Contains(string itemId)
    {
        if (itemId is null)
        {
            return false;
        }

        return IndexOfItem(itemId) != -1;
    }

    /// <summary>
    /// Returns the number of occurances of items with a matching itemId.
    /// </summary>
    /// <param name="itemId"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public int NumberOf(string itemId)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns true if an item cannot be added without exceeding the capacity of this inventory.
    /// </summary>
    /// <param name="item"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public bool IsFull()
    {
        return _items.Count == Capacity;
    }

    public bool IsEmpty()
    {
        return _items.Count == 0;
    }

    public void Clear()
    {
        _items.Clear();
    }

    public override string ToString()
    {
        return _items.ToString();
    }

    private int IndexOfItem(string itemId)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].ItemId, itemId))
            {
                return i;
            }
        }

        return -1;
    }
}
