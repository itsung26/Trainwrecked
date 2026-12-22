using Godot;
using System;

/// <summary>
/// Abstract representation of a single item.
/// </summary>
[GlobalClass, Icon("res://addons/at-icons/node/coin.svg")]
public partial class ItemDefinition : Resource, IEquatable<ItemDefinition>
{
    /// <summary>
    /// Internal ID of the item.
    /// </summary>
    public readonly string ItemId;
    /// <summary>
    /// Formal name of the item. Displayed to user.
    /// </summary>
    public readonly string ItemName;

    public ItemDefinition(string itemId, string itemName)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemName);

        ItemId = itemId;
        ItemName = itemName;
    }

    /// <summary>
    /// Returns true if this and other have the same ItemId or point to the same object,
    /// and false otherwise.
    /// </summary>
    /// <param name="other"></param>
    /// <returns></returns>
    public bool Equals(ItemDefinition other)
    {
        if (other is null)
        {
            return false;
        }

        return ReferenceEquals(this, other) || ItemId == other.ItemId;
    }


    public override string ToString()
    {
        return $"<{ItemId}:{ItemName}>";
    }

}
