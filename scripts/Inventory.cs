using Godot;
using Godot.Collections;
using System;

[GlobalClass, Icon("res://addons/at-icons/node/archive.svg")]
public partial class Inventory : Node
{
    public int Capacity { get; set; } = 64;
    public bool IsEmpty => _stacks.Count == 0;
    private Array<ItemStack> _stacks = new();

    public void Add(ItemStack item)
    {
        throw new NotImplementedException();
    }

    public void Remove(string itemId, int amount)
    {
        throw new NotImplementedException();
    }

    public void RemoveStack(string stackId)
    {
        throw new NotImplementedException();
    }

    public void Transfer(Inventory destination, string stackId, int amount)
    {
        throw new NotImplementedException();
    }

    // Implementations TBD.
    // public void Split(Inventory with)
    // {
    //     throw new NotImplementedException();
    // }

    // public void Merge(Inventory with)
    // {
    //     throw new NotImplementedException();
    // }

    public bool Contains(ItemDefinition item)
    {
        throw new NotImplementedException();
    }

    public bool CanAdd(ItemDefinition item)
    {
        throw new NotImplementedException();
    }

    public void Clear()
    {
        throw new NotImplementedException();
    }

    public int GetAmount(string itemId)
    {
        throw new NotImplementedException();
    }

    public ItemStack GetStack(string stackId)
    {
        throw new NotImplementedException();
    }

    public override string ToString()
    {
        return Debug.GenerateInstanceToString(this);
    }

}
