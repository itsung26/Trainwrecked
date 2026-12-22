using Godot;
using System;

/// <summary>
/// Abstract representation of a single item.
/// </summary>
[GlobalClass, Icon("res://addons/at-icons/node/coin.svg")]
public partial class ItemDefinition : Resource 
{
    /// <summary>
    /// Internal ID of the item.
    /// </summary>
    [Export] public string ItemId { get; set; }
    /// <summary>
    /// Formal name of the item.
    /// </summary>
    [Export] public string ItemName { get; set; }
}
