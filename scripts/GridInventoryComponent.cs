using Godot;
using Godot.Collections;
using System;

[GlobalClass, Tool, Icon("res://addons/at-icons/node/grid_coarse.svg")]
public partial class GridInventoryComponent : InventoryComponent
{
    #region Fields
    private Vector2I _gridSize = new(8, 6);
    private Array<Vector2I> _itemPositions = new();
    private Array<bool> _itemRotations = new();
    #endregion

    #region Properties
    [ExportGroup("Runtime Constants")]
    [Export]
    public Vector2I GridSize
    {
        get => _gridSize;
        set
        {
            Vector2I clamped = new(Mathf.Max(1, value.X), Mathf.Max(1, value.Y));
            if (_gridSize == clamped)
            {
                return;
            }

            bool wasFull = IsFull();
            _gridSize = clamped;
            EmitSignal(SignalName.SizeChanged);
            // Shrinking can remove the last free cells.
            if (!wasFull && IsFull())
            {
                EmitSignal(SignalName.Filled);
            }
            QueuePropertyChanged();
        }
    }
    #endregion

    #region Signals
    // Emitted when GridSize changes to a different value.
    [Signal] public delegate void SizeChangedEventHandler();
    // Emitted when the last free cell becomes occupied.
    [Signal] public delegate void FilledEventHandler();
    #endregion

    #region Public Methods
    public override void Add(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (Contains(item))
        {
            throw new InvalidOperationException("Item is already in inventory.");
        }

        bool rotated = false;
        if (!TryFindFreeSpot(item.Definition.Size, out Vector2I freeSpot))
        {
            if (!TryFindFreeSpot(item.Definition.GetRotatedSize(), out freeSpot))
            {
                throw new InvalidOperationException("No space in inventory. Cannot add.");
            }
            rotated = true;
        }

        base.Add(item);
        _itemPositions.Add(freeSpot);
        _itemRotations.Add(rotated);
        // Base adds the item and emits ItemAdded and the deferred PropertyChanged.
        if (IsFull())
        {
            EmitSignal(SignalName.Filled);
        }
    }

    // Adds {item} at {cell} with the given rotation.
    // Throws InvalidOperationException when the destination rect is not free.
    public void AddAt(InventoryItem item, Vector2I cell, bool rotated)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (Contains(item))
        {
            throw new InvalidOperationException("Item is already in inventory.");
        }

        Rect2I destRect = GetItemRect(item, cell, rotated);
        if (!RectFree(destRect))
        {
            throw new InvalidOperationException("Cannot transfer item to destination.");
        }

        base.Add(item);
        _itemPositions.Add(cell);
        _itemRotations.Add(rotated);
        if (IsFull())
        {
            EmitSignal(SignalName.Filled);
        }
    }

    // If item can be fit, adds it and returns true.
    // If it cannot, returns false and does not add.
    public bool TryAdd(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (CanFit(item))
        {
            Add(item);
            return true;
        }

        return false;
    }

    public override void Discard(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int indexToRemove = IndexOfItem(item);
        if (indexToRemove == -1)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        // Clear grid data first so listeners see a consistent state.
        _itemPositions.RemoveAt(indexToRemove);
        _itemRotations.RemoveAt(indexToRemove);
        // Base removes the item and emits ItemRemoved, Emptied when none remain,
        // and the deferred PropertyChanged.
        base.Discard(item);
    }

    public override void DiscardAll()
    {
        _itemPositions.Clear();
        _itemRotations.Clear();
        // Base clears the items and emits ItemRemoved for each, plus the deferred
        // PropertyChanged. Does nothing when already empty.
        base.DiscardAll();
    }

    // Transfers {item} to {destination} at {cell}.
    // Throws InvalidOperationException when there is not enough room.
    public void TransferTo(InventoryItem item, GridInventoryComponent destination, Vector2I cell, bool rotated)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(destination);

        if (!Contains(item))
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        if (destination == this)
        {
            Move(item, cell, rotated);
            return;
        }

        if (destination.Contains(item))
        {
            throw new InvalidOperationException("Item is already in destination inventory.");
        }

        destination.AddAt(item, cell, rotated);
        Discard(item);
    }

    public void Move(InventoryItem item, Vector2I destination, bool rotated)
    {
        ArgumentNullException.ThrowIfNull(item);
        Rect2I outerGrid = new(Vector2I.Zero, _gridSize);
        if (!outerGrid.HasPoint(destination))
        {
            throw new ArgumentOutOfRangeException(nameof(destination), "Destination is outside the grid.");
        }

        int index = IndexOfItem(item);
        if (index == -1)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        if (_itemPositions[index] == destination && _itemRotations[index] == rotated)
        {
            return;
        }

        Rect2I destRect = GetItemRect(item, destination, rotated);
        // Ignore this item so it can overlap the cells it currently occupies.
        if (!RectFree(destRect, index))
        {
            throw new InvalidOperationException("Cannot move item to destination.");
        }

        _itemPositions[index] = destination;
        _itemRotations[index] = rotated;
        QueuePropertyChanged();
    }

    // If item can be moved to destination, moves it and returns true.
    // If it cannot, returns false and does not move.
    public bool TryMove(InventoryItem item, Vector2I destination, bool rotated)
    {
        ArgumentNullException.ThrowIfNull(item);

        int index = IndexOfItem(item);
        if (index == -1)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        if (_itemPositions[index] == destination && _itemRotations[index] == rotated)
        {
            return true;
        }

        Rect2I destRect = GetItemRect(item, destination, rotated);
        if (!RectFree(destRect, index))
        {
            return false;
        }

        Move(item, destination, rotated);
        return true;
    }

    // Rotates in item in place.
    // Throws InvalidOperationException if {item}
    // cannot fit after rotation.
    public void Rotate(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int index = IndexOfItem(item);
        if (index == -1)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        Vector2I position = _itemPositions[index];
        bool rotated = !_itemRotations[index];
        Rect2I destRect = GetItemRect(item, position, rotated);
        // Ignore this item so it can overlap the cells it currently occupies.
        if (!RectFree(destRect, index))
        {
            throw new InvalidOperationException("Item cannot fit after rotation.");
        }

        _itemRotations[index] = rotated;
        QueuePropertyChanged();
    }

    // Returns true if {item} can fit after rotating in place.
    // Returns false otherwise.
    public bool CanRotate(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int index = IndexOfItem(item);
        if (index == -1)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        Vector2I position = _itemPositions[index];
        bool rotated = !_itemRotations[index];
        Rect2I destRect = GetItemRect(item, position, rotated);
        return RectFree(destRect, index);
    }

    // Returns the item currently occupying {position}.
    // This does not have to be the origin cell of the item.
    // Returns null if there is no item occupying {position},
    // or if {position} is outside the grid.
    public InventoryItem ItemAt(Vector2I position)
    {
        Rect2I outerGrid = new(Vector2I.Zero, _gridSize);
        if (!outerGrid.HasPoint(position))
        {
            return null;
        }

        for (int i = 0; i < _items.Count; i++)
        {
            InventoryItem item = _items[i];
            Rect2I itemRect = GetItemRect(item, _itemPositions[i], _itemRotations[i]);
            if (itemRect.HasPoint(position))
            {
                return item;
            }
        }

        return null;
    }

    // Returns true if item can be fit anywhere when rotated or upright.
    // Returns false otherwise.
    public bool CanFit(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return TryFindFreeSpot(item.Definition.Size, out _) || TryFindFreeSpot(item.Definition.GetRotatedSize(), out _);
    }

    // Returns true if every cell in the grid is occupied.
    // Returns false otherwise.
    public bool IsFull()
    {
        return !TryFindFreeSpot(Vector2I.One, out _);
    }

    // Returns true if {rect} is unoccupied.
    // Returns false otherwise.
    public bool RectFree(Rect2I rect)
    {
        return RectFree(rect, -1);
    }

    public Array<Vector2I> GetItemPositionsSnapshot()
    {
        return new(_itemPositions);
    }

    public Array<bool> GetItemRotationsSnapshot()
    {
        return new(_itemRotations);
    }
    #endregion

    #region Private Methods
    // Returns the footprint of {item} at {cell} with the given rotation.
    private Rect2I GetItemRect(InventoryItem item, Vector2I cell, bool rotated)
    {
        Vector2I size = rotated ? item.Definition.GetRotatedSize() : item.Definition.Size;
        return new(cell, size);
    }

    // Returns true and sets spot to the position where an item of size can fit.
    // Returns false if none can be found.
    private bool TryFindFreeSpot(Vector2I size, out Vector2I spot)
    {
        for (int y = 0; y <= _gridSize.Y - size.Y; y++)
        {
            for (int x = 0; x <= _gridSize.X - size.X; x++)
            {
                Vector2I pos = new(x, y);
                Rect2I rect = new(pos, size);
                if (RectFree(rect))
                {
                    spot = pos;
                    return true;
                }
            }
        }

        spot = default;
        return false;
    }

    // Returns true if rect is fully unoccupied in the inventory grid.
    // Returns false otherwise.
    // Cells occupied by ignoreIndex are treated as free.
    private bool RectFree(Rect2I rect, int ignoreIndex = -1)
    {
        Rect2I outerGrid = new(Vector2I.Zero, _gridSize);
        if (!outerGrid.Encloses(rect))
        {
            return false;
        }

        for (int i = 0; i < _items.Count; i++)
        {
            if (i == ignoreIndex)
            {
                continue;
            }

            InventoryItem item = _items[i];
            Rect2I itemRect = GetItemRect(item, _itemPositions[i], _itemRotations[i]);
            if (itemRect.Intersects(rect))
            {
                return false;
            }
        }

        return true;
    }
    #endregion
}
