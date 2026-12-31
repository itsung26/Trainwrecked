using System;
using Godot;
using YARD;

/// <summary>
/// Autoload that loads <see cref="ItemDefinition"/> resources from the YARD item registry.
/// </summary>
/// <remarks>
/// Registered as <c>ItemDatabaseAccessor</c> in <c>project.godot</c>.
/// Lookups require <see cref="_Ready"/> to have run so <see cref="Instance"/> is assigned
/// and the registry at <c>res://assets/databases/item_db.tres</c> is open.
/// Use <see cref="Get"/> when the id must exist; use <see cref="TryGet"/> when a missing
/// id is expected, as inventory queries do.
/// </remarks>
[Icon("res://addons/at-icons/node/click.svg")]
public partial class ItemDatabaseAccessor : Node
{
    /// <summary>Path to the YARD registry that indexes <see cref="ItemDefinition"/> assets.</summary>
    private const string ItemDbPath = "res://assets/databases/item_db.tres";

    /// <summary>
    /// Singleton assigned in <see cref="_Ready"/>.
    /// </summary>
    public static ItemDatabaseAccessor Instance { get; private set; }

    /// <summary>YARD wrapper around the item registry loaded from <see cref="ItemDbPath"/>.</summary>
    private Registry<ItemDefinition> _items;

    /// <summary>
    /// Assigns <see cref="Instance"/> and opens the item registry at <see cref="ItemDbPath"/>.
    /// </summary>
    public override void _Ready()
    {
        Instance = this;
        _items = new Registry<ItemDefinition> (ItemDbPath);
    }

    /// <summary>
    /// Loads the <see cref="ItemDefinition"/> registered under <paramref name="entry"/>.
    /// </summary>
    /// <param name="entry">
    /// Registry identifier: a string id such as <c>scrap_rusty</c>, or a UID of the form <c>uid://...</c>.
    /// </param>
    /// <returns>The loaded definition. Never <see langword="null"/>.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="entry"/> is unknown or the resource cannot be loaded.
    /// </exception>
    /// <remarks>
    /// Requires <see cref="_Ready"/> to have assigned <see cref="Instance"/>.
    /// <see cref="InventoryItem.Definition"/> uses this method so a missing id fails immediately.
    /// </remarks>
    public static ItemDefinition Get(string entry)
    {        
        ItemDefinition retrievedItem = Instance._items.LoadEntry(entry);
        if (retrievedItem is null)
        {
            throw new InvalidOperationException($"Unknown item id '{entry}'.");
        }

        return retrievedItem;
    }

    /// <summary>
    /// Attempts to load the <see cref="ItemDefinition"/> registered under <paramref name="entry"/>.
    /// </summary>
    /// <param name="entry">
    /// Registry identifier: a string id such as <c>scrap_rusty</c>, or a UID of the form <c>uid://...</c>.
    /// </param>
    /// <param name="definition">
    /// When this method returns <see langword="true"/>, the loaded definition.
    /// When it returns <see langword="false"/>, <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the registry returned a loaded definition;
    /// otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Requires <see cref="_Ready"/> to have assigned <see cref="Instance"/>.
    /// Does not throw for an unknown id. <see cref="InventoryComponent.Contains(string)"/>
    /// and <see cref="InventoryComponent.NumberOf(string)"/> treat a failed lookup as absent.
    /// </remarks>
    public static bool TryGet(string entry, out ItemDefinition definition)
    {
        definition = Instance._items.LoadEntry(entry);
        return definition is not null;
    }
}
