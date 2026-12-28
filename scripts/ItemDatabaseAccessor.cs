using System;
using Godot;
using YARD;

[GlobalClass, Icon("res://addons/at-icons/node/click.svg")]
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
        ArgumentNullException.ThrowIfNullOrWhiteSpace(entry);
        
        ItemDefinition retrievedItem = Instance._items.LoadEntry(entry);
        if (retrievedItem is null)
        {
            throw new InvalidOperationException($"Unknown item id '{entry}'.");
        }

        return retrievedItem;
    }
}