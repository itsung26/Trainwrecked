using Godot;
using System;

[GlobalClass, Tool, Icon("res://addons/at-icons/node/coin.svg")]
public partial class ItemDefinition : Resource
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
        if (obj is not ItemDefinition other)
        {
            return false;
        }

        return ReferenceEquals(this, other) || Id == other.Id;
    }

    public override int GetHashCode()
    {
        return (Id ?? string.Empty).GetHashCode();
    }

    public override string ToString()
    {
        return $"<{Id}:{Name}>";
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
