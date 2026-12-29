using Godot;
using Godot.Collections;
using System;

[GlobalClass, Tool, Icon("res://addons/at-icons/node/grid_coarse.svg")]
public partial class GridInventoryComponent : InventoryComponent
{
    private Vector2I _gridSize = new(8, 6);
    private Array<Vector2I> _itemPositions = new();
    private Array<bool> _itemRotations = new();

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

    // Emitted when GridSize changes to a different value.
    [Signal] public delegate void SizeChangedEventHandler();
    // Emitted when the last free cell becomes occupied.
    [Signal] public delegate void FilledEventHandler();

    public override void Add(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        bool rotated = false;
        if (!TryFindFreeSpot(item.Size, out Vector2I freeSpot))
        {
            if (!TryFindFreeSpot(item.GetRotatedSize(), out freeSpot))
            {
                throw new InvalidOperationException("No space in inventory. Cannot add.");
            }
            rotated = true;
        }

        _itemPositions.Add(freeSpot);
        _itemRotations.Add(rotated);
        // Base adds the item and emits ItemAdded and the deferred PropertyChanged.
        base.Add(item);
        if (IsFull())
        {
            EmitSignal(SignalName.Filled);
        }
    }

    public override void Discard(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);

        int indexToRemove = IndexOfItem(itemId);
        if (indexToRemove == -1)
        {
            throw new InvalidOperationException("Item not found in inventory.");
        }

        // Clear grid data first so listeners see a consistent state.
        _itemPositions.RemoveAt(indexToRemove);
        _itemRotations.RemoveAt(indexToRemove);
        // Base removes the item and emits ItemRemoved, Emptied when none remain,
        // and the deferred PropertyChanged.
        base.Discard(itemId);
    }

    public override void DiscardAll()
    {
        _itemPositions.Clear();
        _itemRotations.Clear();
        // Base clears the items and emits ItemRemoved for each, plus the deferred
        // PropertyChanged. Does nothing when already empty.
        base.DiscardAll();
    }

    // If item can be fit, adds it and returns true.
    // If it cannot, returns false and does not add.
    public bool TryAdd(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (CanFit(item))
        {
            Add(item);
            return true;
        }

        return false;
    }

    // Returns true if item can be fit anywhere when rotated or upright.
    // Returns false otherwise.
    public bool CanFit(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return TryFindFreeSpot(item.Size, out _) || TryFindFreeSpot(item.GetRotatedSize(), out _);
    }

    // Returns true if every cell in the grid is occupied.
    // Returns false otherwise.
    public bool IsFull()
    {
        return !TryFindFreeSpot(Vector2I.One, out _);
    }

    public Array<Vector2I> GetItemPositionsSnapshot()
    {
        return new(_itemPositions);
    }

    public Array<bool> GetItemRotationsSnapshot()
    {
        return new(_itemRotations);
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
    private bool RectFree(Rect2I rect)
    {
        Rect2I outerGrid = new(Vector2I.Zero, _gridSize);
        if (!outerGrid.Encloses(rect))
        {
            return false;
        }

        for (int i = 0; i < _items.Count; i++)
        {
            ItemDefinition item = _items[i];
            Vector2I itemPos = _itemPositions[i];
            Vector2I itemSize = Vector2I.Zero;
            if (_itemRotations[i] == true)
            {
                itemSize = item.GetRotatedSize();
            }
            else
            {
                itemSize = item.Size;
            }

            Rect2I itemRect = new(itemPos, itemSize);
            if (itemRect.Intersects(rect))
            {
                return false;
            }
        }

        return true;
    }

}
