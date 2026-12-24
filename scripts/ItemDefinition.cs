using Godot;
using System;

/// <summary>
/// Shared data for one kind of inventory item.
/// </summary>
/// <remarks>
/// This is a Godot <see cref="Resource"/>. <see cref="InventoryComponent"/> stores these references
/// and matches, counts, and removes entries by <see cref="Id"/> rather than object identity.
/// Two definitions with the same <see cref="Id"/> compare equal even when
/// <see cref="Name"/> or other fields differ. <see cref="Equals(object)"/>
/// and <see cref="GetHashCode"/> both use <see cref="Id"/> with ordinal, case-sensitive comparison.
/// The constructors assign <see cref="Id"/>, <see cref="Name"/>, <see cref="Description"/>,
/// and <see cref="Icon"/>; <see cref="Size"/> is always <c>(1, 1)</c>, including when a
/// <c>size</c> argument is supplied.
/// Fields are readonly after construction.
/// </remarks>
[GlobalClass, Icon("res://addons/at-icons/node/coin.svg")]
public partial class ItemDefinition : Resource
{
    /// <summary>
    /// Stable identifier used to match this item kind.
    /// </summary>
    /// <remarks>
    /// Set once by the constructor and never empty or whitespace.
    /// <see cref="InventoryComponent"/> queries and <see cref="Equals(object)"/>
    /// use this value, not <see cref="Name"/>. Comparison is ordinal and case-sensitive.
    /// </remarks>
    public readonly string Id;
    /// <summary>
    /// Player-facing display name of the item.
    /// </summary>
    /// <remarks>
    /// Set once by the constructor and never empty or whitespace.
    /// Not used for equality or inventory matching.
    /// </remarks>
    public readonly string Name;
    /// <summary>
    /// Optional longer text describing the item.
    /// </summary>
    /// <remarks>
    /// Set by the constructor. May be an empty string; must not be <see langword="null"/>.
    /// Not used for equality or inventory matching.
    /// </remarks>
    public readonly string Description;
    /// <summary>
    /// Optional texture used to draw the item in UI.
    /// </summary>
    /// <remarks>
    /// Set by the constructor. Overloads that omit an icon assign <see langword="null"/>.
    /// Not used for equality or inventory matching.
    /// </remarks>
    public readonly Texture2D Icon;
    /// <summary>
    /// Inventory grid footprint in cells, as <c>(width, height)</c>.
    /// </summary>
    /// <remarks>
    /// The constructor sets this to <c>(1, 1)</c>. See <see cref="GetRotatedSize"/>.
    /// </remarks>
    public readonly Vector2I Size;

    /// <summary>
    /// Creates an item with <paramref name="id"/>, <paramref name="name"/>, and <paramref name="description"/>.
    /// </summary>
    /// <param name="id">Stable identifier. Must not be <see langword="null"/>, empty, or whitespace.</param>
    /// <param name="name">Display name. Must not be <see langword="null"/>, empty, or whitespace.</param>
    /// <param name="description">Longer item text. Must not be <see langword="null"/>. An empty string is allowed.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="id"/>, <paramref name="name"/>, or <paramref name="description"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="id"/> or <paramref name="name"/> is empty or whitespace.
    /// </exception>
    /// <remarks>
    /// <see cref="Icon"/> is <see langword="null"/> and <see cref="Size"/> is <c>(1, 1)</c>.
    /// </remarks>
    public ItemDefinition(string id, string name, string description) : this(id, name, description, null, Vector2I.One)
    {
    }

    /// <summary>
    /// Creates an item with <paramref name="id"/>, <paramref name="name"/>, <paramref name="description"/>,
    /// <paramref name="icon"/>, and <paramref name="size"/>.
    /// </summary>
    /// <param name="id">Stable identifier. Must not be <see langword="null"/>, empty, or whitespace.</param>
    /// <param name="name">Display name. Must not be <see langword="null"/>, empty, or whitespace.</param>
    /// <param name="description">Longer item text. Must not be <see langword="null"/>. An empty string is allowed.</param>
    /// <param name="icon">UI texture, or <see langword="null"/> when the item has no icon.</param>
    /// <param name="size">
    /// Intended footprint. Currently unused; <see cref="Size"/> is assigned <c>(1, 1)</c> regardless of this value.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="id"/>, <paramref name="name"/>, or <paramref name="description"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="id"/> or <paramref name="name"/> is empty or whitespace.
    /// </exception>
    /// <remarks>
    /// <see cref="Size"/> is always <c>(1, 1)</c>. The <paramref name="size"/> argument is not stored.
    /// </remarks>
    public ItemDefinition(string id, string name, string description, Texture2D icon, Vector2I size)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(description);

        Id = id;
        Name = name;
        Description = description;
        Icon = icon;
        Size = new(1, 1);
    }

    /// <summary>
    /// Returns the footprint after a 90-degree rotation.
    /// </summary>
    /// <returns>
    /// A new <see cref="Vector2I"/> with <see cref="Size"/> width and height swapped.
    /// This instance's <see cref="Size"/> is unchanged.
    /// </returns>
    /// <remarks>
    /// With the current constructor behavior, <see cref="Size"/> is <c>(1, 1)</c>, so the result is also <c>(1, 1)</c>.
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
    /// <returns>The hash code of <see cref="Id"/>.</returns>
    /// <remarks>
    /// Consistent with <see cref="Equals(object)"/>: definitions that share an <see cref="Id"/> produce the same hash.
    /// </remarks>
    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }

    /// <summary>
    /// Returns a debug string of the form <c>&lt;{Id}:{Name}&gt;</c>.
    /// </summary>
    /// <returns>A string such as <c>&lt;coal:Coal&gt;</c>.</returns>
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
