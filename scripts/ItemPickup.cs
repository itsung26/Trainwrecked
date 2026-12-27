using System;
using System.Linq;
using Godot;
using Godot.Collections;

[GlobalClass, Tool, Icon("res://addons/at-icons/node3d/hand.svg")]
public partial class ItemPickup : Interactable
{
    private bool _colliding = true;

    [Export] public bool Colliding
    {
        get => _colliding;
        set
        {
            SetCollisionLayerValue(1, value);
            _colliding = value;
        }
    }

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
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    public override void Interact()
    {
        if (!NetworkManager.IsServer())
        {
            return;
        }

        Debug.Log(Multiplayer.GetRemoteSenderId());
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
}