using System;
using Godot;

// Do not set visibility directly. Set the parent CanvasLayer's visibility instead.
[GlobalClass, Icon("res://addons/at-icons/control/backpack.svg")]
public partial class PlayerInventoryMenu : Control
{
	[Export] private Player Player { get; set; }

	private CanvasLayer CanvasLayerParent { get; set; }

	private SessionChat SessionChat => LevelLoader.GetLoadedLevel().SessionChat;

	public override void _Ready()
	{
		CanvasLayerParent = GetParent() as CanvasLayer ?? throw new InvalidOperationException();
		CanvasLayerParent.VisibilityChanged += _on_canvas_layer_visibility_changed;
		CanvasLayerParent.Visible = false;
	}

	public override void _ExitTree()
	{
		if (CanvasLayerParent is not null)
		{
			CanvasLayerParent.VisibilityChanged -= _on_canvas_layer_visibility_changed;
		}
	}
	
    public override void _UnhandledInput(InputEvent @event)
    {
		if (GetParent()?.GetParent() is Player player && !player.IsMultiplayerAuthority())
		{
			return;
		}

		if (!@event.IsActionPressed("Toggle Inventory"))
		{
			return;
		}

		CanvasLayerParent.Visible = !CanvasLayerParent.Visible;
		GetViewport().SetInputAsHandled();
    }

	private void _on_canvas_layer_visibility_changed()
	{
		if (CanvasLayerParent is null)
		{
			return;
		}

		if (CanvasLayerParent.Visible)
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
			Player.InputDisabled = true;
			Player.LookDisabled = true;
			if (SessionChat is not null)
			{
				SessionChat.CanEnterChat = false;
			}
		}
		else
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
			Player.InputDisabled = false;
			Player.LookDisabled = false;
			if (SessionChat is not null)
			{
				SessionChat.CanEnterChat = true;
			}
		}
	}

	private void _on_player_inventory_contents_changed(GridInventoryComponent playerInventory)
	{
	}

}
