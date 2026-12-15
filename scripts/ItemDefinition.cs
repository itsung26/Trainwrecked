using Godot;
using System;

/// <summary>
/// Abstract representation of a single item.
/// </summary>
[GlobalClass, Icon("res://addons/at-icons/node/coin.svg")]
public partial class ItemDefinition : Resource 
{
    /// <summary>
    /// Id of the item.
    /// </summary>
    [Export] public string ItemId { get; set; }
    /// <summary>
    /// Formal name of the item.
    /// </summary>
    [Export] public string ItemName { get; set; }
    /// <summary>
    /// How many of this item is allowed in an item stack.
    /// </summary>
    [Export] public int MaxStackSize { get; set; }
}
