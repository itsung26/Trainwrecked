using System;
using Godot;

[GlobalClass, Icon("res://addons/at-icons/node/pouch.svg")]
public partial class InventoryItem : Resource
{
    [Export] public string DefinitionId { get; private set; }
    public ItemDefinition Definition => ItemDatabaseAccessor.Get(DefinitionId);

    // Parameterless constructor for godot bridge.
    private InventoryItem()
    {
    }

    public InventoryItem(string itemId)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(itemId);

        DefinitionId = itemId;
    }
}