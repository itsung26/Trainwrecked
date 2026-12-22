using Godot;
using Godot.Collections;
using System;

/// <summary>
/// InventoryComponent stored as a <see cref="Component"/>. Holds <see cref="ItemDefinition"/> references up to
/// <see cref="Capacity"/>; several entries may share the same <see cref="ItemDefinition.ItemId"/>.
/// </summary>
/// <remarks>
/// Matching and removal use <see cref="ItemDefinition.ItemId"/>, not object identity.
/// <see cref="Remove"/> and <see cref="Contains"/> consider only the first matching id.
/// <see cref="Capacity"/> defaults to <c>64</c> and cannot shrink below the current <see cref="Count"/>.
/// </remarks>
[GlobalClass, Tool, Icon("res://addons/at-icons/node/archive.svg")]
public partial class InventoryComponent : Component
{
    /// <summary>
    /// Gets the number of item entries currently stored.
    /// </summary>
    public int Count => _items.Count;

    /// <summary>
    /// Gets or sets the maximum number of entries this inventory can hold.
    /// </summary>
    /// <remarks>
    /// Assigning a value less than <see cref="Count"/> is ignored so existing items are not dropped.
    /// Otherwise the stored capacity is at least <c>1</c>.
    /// </remarks>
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

    /// <summary>
    /// Appends <paramref name="item"/> to the inventory.
    /// </summary>
    /// <param name="item">Item definition to store. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="IsFull"/> is <see langword="true"/>.</exception>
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

    /// <summary>
    /// Removes the first entry whose <see cref="ItemDefinition.ItemId"/> equals <paramref name="itemId"/>.
    /// </summary>
    /// <param name="itemId">Id of the item to remove. Must not be <see langword="null"/>, empty, or whitespace.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="itemId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="itemId"/> is empty or whitespace.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no stored item has <paramref name="itemId"/>.</exception>
    public void Remove(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);

        if (!Contains(itemId))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }
        
        int indexToRemove = IndexOfItem(itemId);
        _items.RemoveAt(indexToRemove);
        EmitSignal(SignalName.PropertyChanged);
    }

    /// <summary>
    /// Returns whether any stored item has <see cref="ItemDefinition.ItemId"/> equal to <paramref name="itemId"/>.
    /// </summary>
    /// <param name="itemId">Id to look up. A <see langword="null"/> value is treated as not found.</param>
    /// <returns>
    /// <see langword="true"/> when a matching id is present; otherwise <see langword="false"/>.
    /// </returns>
    public bool Contains(string itemId)
    {
        if (itemId is null)
        {
            return false;
        }

        return IndexOfItem(itemId) != -1;
    }

    /// <summary>
    /// Returns the number of stored items whose <see cref="ItemDefinition.ItemId"/> equals <paramref name="itemId"/>.
    /// </summary>
    /// <param name="itemId">Id to count. Compared with <see cref="string.Equals(string, string)"/>.</param>
    /// <returns>The count of matching entries, or <c>0</c> when none match.</returns>
    public int NumberOf(string itemId)
    {
        int t = 0;
        foreach (var ItemDef in _items)
        {
            if (string.Equals(ItemDef.ItemId, itemId))
            {
                t += 1;
            }
        }
        
        return t;
    }

    /// <summary>
    /// Returns whether <see cref="Count"/> equals <see cref="Capacity"/>.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when no further items can be added; otherwise <see langword="false"/>.
    /// </returns>
    public bool IsFull()
    {
        return _items.Count == Capacity;
    }

    /// <summary>
    /// Returns whether this inventory contains no items.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when <see cref="Count"/> is <c>0</c>; otherwise <see langword="false"/>.
    /// </returns>
    public bool IsEmpty()
    {
        return _items.Count == 0;
    }

    /// <summary>
    /// Removes every stored item. <see cref="Capacity"/> is unchanged.
    /// </summary>
    public void Clear()
    {
        _items.Clear();
        EmitSignal(SignalName.PropertyChanged);
    }

    /// <summary>
    /// Returns a debug string of this node's <see cref="Node.Name"/> followed by the stored items.
    /// </summary>
    /// <returns>
    /// A string of the form <c>{Name}: [item0, item1, ...]</c>, where the bracketed list comes from
    /// <see cref="NonNullableArray{T}.ToString"/>. An empty inventory yields <c>{Name}: []</c>.
    /// </returns>
    public override string ToString()
    {
        string prefix = $"{Name}: ";
        return prefix + _items.ToString();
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
