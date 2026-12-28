using Godot;
using Godot.Collections;
using System;

[GlobalClass, Icon("res://addons/at-icons/node/grid_coarse.svg")]
public partial class GridInventoryComponent : InventoryComponent
{
    private Array<Vector2I> _itemPositions;
    private Array<bool> _itemRotations;

}
