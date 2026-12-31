using Godot;
using System;

/// <summary>
/// Holds static definitions for items. Does not hold per-item instance
/// data, which is held by InventoryItem.
/// </summary>
[GlobalClass, Icon("res://addons/at-icons/node/file_box.svg")]
public partial class ItemDefinition : Resource, IEquatable<ItemDefinition>
{
    private Vector2I _size = Vector2I.One;

    [Export] public string Id { get; set; } = "";
    [Export] public string Name { get; set; } = "";
    [Export] public string Description { get; set; } = "";
    [Export] public Texture2D Icon { get; set; }
    [Export] public Vector2I Size
    {
        get => _size;
        set => _size = new Vector2I(Mathf.Max(1, value.X), Mathf.Max(1, value.Y));
    }
    [Export] public PackedScene ItemPickupScene { get; set; }

    // For godot bridge instancing.
    private ItemDefinition()
    {
    }

    public ItemDefinition(string id, string name, string description, Texture2D icon) : this(id, name, description, icon, Vector2I.One)
    {
    }

    public ItemDefinition(string id, string name, string description, Texture2D icon, Vector2I size)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(description);

        Id = id;
        Name = name;
        Description = description;
        Icon = icon;
        Size = size;
    }

    public Vector2I GetRotatedSize()
    {
        return new(Size.Y, Size.X);
    }

    public ItemPickup InstantiateItemScene()
    {
        if (ItemPickupScene is null)
        {
            throw new InvalidOperationException("No ItemPickup scene assigned.");
        }

        Node rootNode = ItemPickupScene.Instantiate();
        if (rootNode is not ItemPickup pickup)
        {
            rootNode.Free();
            throw new InvalidOperationException("ItemPickupScene root must be an ItemPickup.");
        }

        return pickup;
    }

    public override bool Equals(object obj)
    {
        return obj is ItemDefinition other && Equals(other);
    }

    public override int GetHashCode()
    {
        return (Id ?? string.Empty).GetHashCode();
    }

    public override string ToString()
    {
        return $"<{Id}:{Name}>";
    }

    // Two are considered equal if they have the same Id.
    // Identical Ids and different other properties is considered
    // illegal state.
    public bool Equals(ItemDefinition other)
    {
        if (other is null)
        {
            return false;
        }

        return Id == other.Id;
    }

    public static bool operator ==(ItemDefinition left, ItemDefinition right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(ItemDefinition left, ItemDefinition right)
    {
        return !(left == right);
    }

}
