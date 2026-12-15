using Godot;
using System;

/// <summary>
/// A quantity of one item type held together in an inventory slot.
/// </summary>
[GlobalClass, Icon("res://addons/at-icons/node/coins.svg")]
public partial class ItemStack : Resource
{
    /// <summary>
    /// Id of the item in the stack. Matches <see cref="ItemDefinition.ItemId"/>.
    /// </summary>
    [Export] public string ItemId { get; set; }

    /// <summary>
    /// How many units of <see cref="ItemId"/> are in this stack.
    /// </summary>
    /// <remarks>
    /// Should stay within <c>1</c>..<see cref="ItemDefinition.MaxStackSize"/> for the matching definition.
    /// </remarks>
    [Export] public int Count { get; set; }
}
