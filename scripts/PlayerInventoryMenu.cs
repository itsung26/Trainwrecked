using System;
using Godot;

// Do not set visibility directly. Set the parent CanvasLayer's visibility instead.
[GlobalClass, Icon("res://addons/at-icons/control/backpack.svg")]
public partial class PlayerInventoryMenu : Control
{
    private GridInventoryComponent _boundContainerInventory;

    private CanvasLayer CanvasLayerParent => GetParent() as CanvasLayer ?? throw new InvalidOperationException();
	private SessionChat SessionChat => LevelLoader.GetLoadedLevel().SessionChat;

	[ExportGroup("Node References")]
	[Export] public PanelContainer ContainerSection { get; private set; }
	[Export] public GridInventoryView ContainerInventoryView { get; private set; }
	[Export] public GridInventoryView PlayerInventoryView { get; private set; }

	[ExportGroup("Node References (set from player scene)")]
	[Export] public GridInventoryComponent PlayerInventoryComponent { get; private set; }
	[Export] public Player Player { get; private set; }

	[ExportCategory("Menu Properties")]
	[Export] public GridInventoryComponent BoundContainerInventory
	{
		get => _boundContainerInventory;
		set
		{
			if (_boundContainerInventory == value)
			{
				return;
			}

			if (value is null)
			{
				ContainerSection.Hide();
			}
			else
			{
				ContainerSection.Show();
			}

			ContainerInventoryView.Inventory = value;
			_boundContainerInventory = value;
		}
	}

	public override void _Ready()
	{
		CanvasLayerParent.VisibilityChanged += _on_canvas_layer_visibility_changed;
		CanvasLayerParent.Visible = false;
		PlayerInventoryView.Inventory = PlayerInventoryComponent;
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
