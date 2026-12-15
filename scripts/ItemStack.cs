using Godot;
using System;

[GlobalClass, Icon("res://addons/at-icons/node/coins.svg")]
public partial class ItemStack : Resource
{
    /// <summary>
    /// Id of the item in the stack.
    /// </summary>
    [Export] public string ItemId { get; set; }

    [Export] public int Count { get; set; }
}
