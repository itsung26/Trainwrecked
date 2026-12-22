using Godot;
using System;

public partial class InventoryTest : TrainwreckedLevel
{
    [Export] public Inventory TestInventory { get; set; }

    // PRECONDITION: TestInventory points to a valid Inventory node in the scene tree.
    public override void _Ready()
    {
        base._Ready();
        Assertions.AssertAll(
            // TODO: write tests...
        );
    }

}
