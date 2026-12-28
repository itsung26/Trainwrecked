using System;
using System.Linq;
using Godot;
using Godot.Collections;

[GlobalClass, Tool, Icon("res://addons/at-icons/node3d/hand.svg")]
public partial class ItemPickup : Interactable
{
    [Export] public ItemDefinition ItemDefinition { get; set; }
    [Export] public float TravelSpeed { get; set; } = 5.0f;
    [Export] public bool Colliding
    {
        get => _colliding;
        set
        {
            SetCollisionLayerValue(1, value);
            _colliding = value;
        }
    }

    private bool _colliding = true;
    private bool _travelling;
    private Vector3 _destination;

    public override string[] _GetConfigurationWarnings()
    {
        string[] baseWarnings = base._GetConfigurationWarnings() ?? [];
        Array<string> warnings = new(baseWarnings);

        if (GetFirstOfType<MultiplayerSynchronizer>() is null)
        {
            warnings.Add("Synchronizer must be present.");
        }

        return warnings.ToArray();
    }

    public override void _Ready()
    {
        base._Ready();
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        if (GlobalPosition == _destination && _travelling == true)
        {
            _travelling = false;
            Despawn();
        }

        if (_travelling)
        {
            GlobalPosition = GlobalPosition.MoveToward(_destination, TravelSpeed * (float)delta);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    public override void Interact()
    {
        if (!NetworkManager.IsServer())
        {
            return;
        }

        // Prevent interaction from ocurring twice.
        Selectable = false;
        Colliding = false;

        // Add the virtual item to the player's inventory.
        TrainwreckedLevel level = (TrainwreckedLevel)GetTree().CurrentScene;
        Player interactor = level.GetPlayerByPeerId(Multiplayer.GetRemoteSenderId());
        if (interactor is not null)
        {
            // Add the item def to the player's inventory.
            if (ItemDefinition is not null)
            {
                InventoryComponent inventory = interactor.GetComponent<InventoryComponent>();
                if (inventory is not null)
                {
                    if (inventory is not GridInventoryComponent grid || grid.CanFit(ItemDefinition))
                    {
                        inventory.Add(ItemDefinition);
                    }
                }
                else
                {
                    throw new InvalidOperationException("Interactor has no InventoryComponent.");
                }
            }
            else
            {
                throw new InvalidOperationException("ItemPickup has no ItemDefinition.");
            }

            _destination = interactor.GetChestCenterPoint();
            _travelling = true;
        }
    }

    // Returns the first direct child with type matching T.
    private Node GetFirstOfType<T>() where T : Node
    {
        foreach (Node child in GetChildren())
        {
            if (child is T match)
            {
                return match;
            }
        }

        return null;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    private void DespawnLocal()
    {
        QueueFree();
    }

    private void Despawn()
    {
        Rpc(MethodName.DespawnLocal);
    }
}