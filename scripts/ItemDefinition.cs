using Godot;
using System;

/// <summary>
/// Shared data for one kind of inventory item.
/// </summary>
/// <remarks>
/// This is a Godot <see cref="Resource"/>, so it can be created in the inspector
/// or from a saved <c>.tres</c> / <c>.res</c> file. Inspector and default construction
/// leave <see cref="Id"/>, <see cref="Name"/>, and <see cref="Description"/> as empty
/// strings, <see cref="Icon"/> as <see langword="null"/>, and <see cref="Size"/> as
/// <c>(1, 1)</c>. Scripted construction uses the constructors, which validate
/// <see cref="Id"/>, <see cref="Name"/>, and <see cref="Description"/>.
/// <see cref="InventoryComponent"/> stores these references and matches, counts,
/// and removes entries by <see cref="Id"/> rather than object identity.
/// Two definitions with the same <see cref="Id"/> compare equal even when
/// <see cref="Name"/> or other fields differ. <see cref="Equals(object)"/>
/// and <see cref="GetHashCode"/> both use <see cref="Id"/> with ordinal, case-sensitive comparison.
/// </remarks>
[GlobalClass, Tool, Icon("res://addons/at-icons/node/coin.svg")]
public partial class ItemDefinition : Resource
{
    /// <summary>
    /// Stable identifier used to match this item kind.
    /// </summary>
    /// <remarks>
    /// <see cref="InventoryComponent"/> queries and <see cref="Equals(object)"/>
    /// use this value, not <see cref="Name"/>. Comparison is ordinal and case-sensitive.
    /// Constructors reject <see langword="null"/>, empty, or whitespace-only values.
    /// Inspector-created instances may still hold an empty string.
    /// </remarks>
    [Export] public string Id { get; set; } = "";
    /// <summary>
    /// Player-facing display name of the item.
    /// </summary>
    /// <remarks>
    /// Not used for equality or inventory matching.
    /// Constructors reject <see langword="null"/>, empty, or whitespace-only values.
    /// </remarks>
    [Export] public string Name { get; set; } = "";
    /// <summary>
    /// Optional longer text describing the item.
    /// </summary>
    /// <remarks>
    /// May be an empty string. Constructors reject <see langword="null"/>.
    /// Not used for equality or inventory matching.
    /// </remarks>
    [Export] public string Description { get; set; } = "";
    /// <summary>
    /// Optional texture used to draw the item in UI.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> when the item has no icon.
    /// Not used for equality or inventory matching.
    /// </remarks>
    [Export] public Texture2D Icon { get; set; }
    private Vector2I _size = Vector2I.One;

    /// <summary>
    /// Inventory grid footprint in cells, as <c>(width, height)</c>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>(1, 1)</c>. The setter clamps each component to at least <c>1</c>.
    /// See <see cref="GetRotatedSize"/>.
    /// Not used for equality or inventory matching.
    /// </remarks>
    [Export] public Vector2I Size
    {
        get => _size;
        set => _size = new Vector2I(Mathf.Max(1, value.X), Mathf.Max(1, value.Y));
    }

    // For godot bridge instancing.
    private ItemDefinition()
    {
    }

    /// <summary>
    /// Creates a definition with a <c>(1, 1)</c> footprint.
    /// </summary>
    /// <param name="id">Stable item kind identifier. Must be non-empty and not whitespace.</param>
    /// <param name="name">Player-facing display name. Must be non-empty and not whitespace.</param>
    /// <param name="description">Longer item text. May be empty; must not be <see langword="null"/>.</param>
    /// <param name="icon">UI texture, or <see langword="null"/> when the item has no icon.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="id"/> or <paramref name="name"/> is <see langword="null"/>,
    /// empty, or whitespace, or when <paramref name="description"/> is <see langword="null"/>.
    /// </exception>
    public ItemDefinition(string id, string name, string description, Texture2D icon) : this(id, name, description, icon, Vector2I.One)
    {
    }

    /// <summary>
    /// Creates a definition with an explicit inventory footprint.
    /// </summary>
    /// <param name="id">Stable item kind identifier. Must be non-empty and not whitespace.</param>
    /// <param name="name">Player-facing display name. Must be non-empty and not whitespace.</param>
    /// <param name="description">Longer item text. May be empty; must not be <see langword="null"/>.</param>
    /// <param name="icon">UI texture, or <see langword="null"/> when the item has no icon.</param>
    /// <param name="size">Footprint assigned to <see cref="Size"/>. Each component is clamped to at least <c>1</c>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="id"/> or <paramref name="name"/> is <see langword="null"/>,
    /// empty, or whitespace, or when <paramref name="description"/> is <see langword="null"/>.
    /// </exception>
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

    /// <summary>
    /// Returns the footprint after a 90-degree rotation.
    /// </summary>
    /// <returns>
    /// A new <see cref="Vector2I"/> with <see cref="Size"/> width and height swapped.
    /// This instance's <see cref="Size"/> is unchanged.
    /// </returns>
    /// <remarks>
    /// For a square footprint, including the default <c>(1, 1)</c>, the result equals
    /// <see cref="Size"/>.
    /// </remarks>
    public Vector2I GetRotatedSize()
    {
        return new(Size.Y, Size.X);
    }

    /// <summary>
    /// Returns whether <paramref name="obj"/> is an <see cref="ItemDefinition"/> of the same item kind.
    /// </summary>
    /// <param name="obj">Object to compare. A non-definition or <see langword="null"/> compares unequal.</param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="obj"/> is an <see cref="ItemDefinition"/> that is
    /// the same instance or has the same <see cref="Id"/>; otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// <see cref="Id"/> is compared with ordinal, case-sensitive equality.
    /// A <see langword="null"/> <see cref="Id"/> equals another <see langword="null"/> <see cref="Id"/>.
    /// <see cref="Name"/>, <see cref="Description"/>, <see cref="Icon"/>, and <see cref="Size"/>
    /// are not compared.
    /// </remarks>
    public override bool Equals(object obj)
    {
        if (obj is not ItemDefinition other)
        {
            return false;
        }

        return ReferenceEquals(this, other) || Id == other.Id;
    }

    /// <summary>
    /// Returns a hash code derived from <see cref="Id"/>.
    /// </summary>
    /// <returns>
    /// The hash code of <see cref="Id"/>, or of an empty string when <see cref="Id"/> is
    /// <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// Consistent with <see cref="Equals(object)"/>: definitions that share an <see cref="Id"/> produce the same hash.
    /// A <see langword="null"/> <see cref="Id"/> hashes the same as an empty <see cref="Id"/>.
    /// </remarks>
    public override int GetHashCode()
    {
        return (Id ?? string.Empty).GetHashCode();
    }

    /// <summary>
    /// Returns a debug string of the form <c>&lt;{Id}:{Name}&gt;</c>.
    /// </summary>
    /// <returns>A string such as <c>&lt;coal:Coal&gt;</c>.</returns>
    public override string ToString()
    {
        return $"<{Id}:{Name}>";
    }

    /// <summary>
    /// Returns whether two definitions represent the same item kind.
    /// </summary>
    /// <param name="left">Left-hand definition, or <see langword="null"/>.</param>
    /// <param name="right">Right-hand definition, or <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> when both are <see langword="null"/>, or both are non-null
    /// and equal by <see cref="Equals(object)"/>; otherwise <see langword="false"/>.
    /// </returns>
    public static bool operator ==(ItemDefinition left, ItemDefinition right)
    {
        return Equals(left, right);
    }

    /// <summary>
    /// Returns whether two definitions represent different item kinds.
    /// </summary>
    /// <param name="left">Left-hand definition, or <see langword="null"/>.</param>
    /// <param name="right">Right-hand definition, or <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="left"/> and <paramref name="right"/>
    /// are not equal by <see cref="operator ==(ItemDefinition, ItemDefinition)"/>;
    /// otherwise <see langword="false"/>.
    /// </returns>
    public static bool operator !=(ItemDefinition left, ItemDefinition right)
    {
        return !(left == right);
    }

}
