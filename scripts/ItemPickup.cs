using System;
using Godot;
using Godot.Collections;


public partial class ItemPickup : Interactable
{
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
    public override void Interact()
    {
        throw new NotImplementedException();
    }
}