using Godot;
using System;

public partial class InventoryTest : TrainwreckedLevel
{
    public override void _Ready()
    {
        base._Ready();
        Assertions.AssertAll(
            () => Assertions.AssertEquals(1, 1),
            () => Assertions.AssertNotEquals(5, 9),
            () => Assertions.Fail("Intentional fail"),
            () => Assertions.AssertEquals(expected: 8, actual: 2)
        );
    }

}
