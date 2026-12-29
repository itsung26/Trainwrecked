using System;
using System.Linq;
using Godot;
using Godot.Collections;
using YARD;

[GlobalClass, Icon("res://addons/at-icons/node3d/hand.svg")]
public partial class ItemPickup : Interactable
{
    // Used to resolve the item definition that belongs to this pickup.
    [Export] public string ItemId { get; set; }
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

    public override void _Process(double delta)
    {
        base._Process(delta);

        if (!NetworkManager.IsServer())
        {
            return;
        }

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

        // Add the virtual item to the player's inventory.
        TrainwreckedLevel level = (TrainwreckedLevel)GetTree().CurrentScene;
        int senderId = Multiplayer.GetRemoteSenderId();
        // Handle the singleplayer case.
        senderId = senderId == 0 ? NetworkManager.GetUniqueId() : senderId;
        Player interactor = level.GetPlayerByPeerId(senderId);
        if (interactor is not null)
        {
            // Add the item def to the player's inventory.
            ItemDefinition toAdd = ItemDatabaseAccessor.Get(ItemId);
            GridInventoryComponent interactorInventory = interactor.GetComponent<GridInventoryComponent>("PlayerInventoryComponent");

            if (interactorInventory is null)
            {
                throw new InvalidOperationException("Player missing GridInventoryComponent.");
            }

            // Prevent two clients from double selecting.
            if (!Selectable || _travelling)
            {
                return;
            }
            
            bool succeeded = interactorInventory.TryAdd(toAdd);
            if (succeeded == true)
            {

                // Prevent interaction from ocurring twice.
                Selectable = false;
                Colliding = false;
                // Set the destination and zoom to player mesh center point.
                _destination = interactor.GetChestCenterPoint();
                _travelling = true;
            }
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