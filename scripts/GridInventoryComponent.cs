using Godot;
using Godot.Collections;
using System;

[GlobalClass, Icon("res://addons/at-icons/node/grid_coarse.svg")]
public partial class GridInventoryComponent : InventoryComponent
{
    private Vector2I _gridSize = new(8, 6);
    private Array<Vector2I> _itemPositions;
    private Array<bool> _itemRotations;

    [Export]
    public Vector2I GridSize
    {
        get => _gridSize;
        set => _gridSize = new Vector2I(Mathf.Max(1, value.X), Mathf.Max(1, value.Y));
    }

    public override void Add(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!CanFit(item.Size))
        {
            throw new InvalidOperationException();
        }


    }

    public override bool IsFull()
    {
        throw new NotImplementedException();
    }

    public override void Discard(string itemId)
    {
        throw new NotImplementedException();
    }

    public override void DiscardAll()
    {
        throw new NotImplementedException();
    }

    private bool CanFit(Vector2I size)
    {
        throw new NotImplementedException();
    }

    private Vector2I FindFreeSpot(Vector2I size)
    {
        throw new NotImplementedException();
    }

}
