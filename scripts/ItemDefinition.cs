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
    public readonly string Id;
    /// <summary>
    /// Formal name of the item. Displayed to user.
    /// </summary>
    public readonly string Name;
    public readonly string Description;
    public readonly Texture2D Icon;
    public readonly Vector2I Size;

    public ItemDefinition(string id, string name)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(name);

        Id = id;
        Name = name;
        Size = new(1, 1);
    }

    /// <returns>Size with width and height swapped.</returns>
    public Vector2I GetRotatedSize()
    {
        return new(Size.Y, Size.X);
    }

    /// <summary>
    /// Returns true if this and other have the same Id or point to the same object,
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

        return ReferenceEquals(this, other) || Id == other.Id;
    }


    public override string ToString()
    {
        return $"<{Id}:{Name}>";
    }

}
