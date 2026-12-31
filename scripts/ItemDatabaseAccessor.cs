using System;
using Godot;
using YARD;

[Icon("res://addons/at-icons/node/click.svg")]
public partial class ItemDatabaseAccessor : Node
{
    private const string ItemDbPath = "res://assets/databases/item_db.tres";

    public static ItemDatabaseAccessor Instance { get; private set; }

    private Registry<ItemDefinition> _items;

    public override void _Ready()
    {
        Instance = this;
        _items = new Registry<ItemDefinition> (ItemDbPath);
    }

    public static ItemDefinition Get(string entry)
    {        
        ItemDefinition retrievedItem = Instance._items.LoadEntry(entry);
        if (retrievedItem is null)
        {
            throw new InvalidOperationException($"Unknown item id '{entry}'.");
        }

        return retrievedItem;
    }

    public static ItemDefinition Get(string entry, ItemDefinition fallback)
    {
        ItemDefinition retrievedItem = Instance._items.LoadEntry(entry);
        if (retrievedItem is null)
        {
            return fallback;
        }

        return retrievedItem;
    }
}