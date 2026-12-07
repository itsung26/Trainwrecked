using Godot;
using System;

/// <summary>
/// Local pause overlay that toggles its parent <see cref="CanvasLayer"/> and freezes player input while open.
/// </summary>
/// <remarks>
/// <para>
/// Must be parented under a <see cref="CanvasLayer"/>. Only the multiplayer-authority peer handles the
/// <c>Pause</c> action on key events; toggle is suppressed while
/// <see cref="Player.SessionChat"/>.<see cref="SessionChat.GetIsTyping"/> reports typing.
/// </para>
/// <para>
/// Opening or closing the parent layer syncs mouse capture, <see cref="Player.InputDisabled"/>,
/// <see cref="Player.LookDisabled"/>, and <see cref="SessionChat.CanEnterChat"/> so gameplay and
/// chat entry stay blocked while paused.
/// </para>
/// </remarks>
public partial class PauseMenu : Control
{
	/// <summary>
	/// Local player whose movement and look input are disabled while the pause layer is visible.
	/// </summary>
	[Export] private Player Player { get; set; }

	/// <summary>
	/// Parent canvas layer whose <see cref="CanvasItem.Visible"/> state is the pause menu open/closed flag.
	/// </summary>
	private CanvasLayer CanvasLayerParent { get; set; }

    /// <summary>
    /// Level <see cref="global::SessionChat"/> used to gate chat entry while the pause menu is open.
    /// </summary>
    /// <remarks>
    /// Resolved from <see cref="LevelLoader.GetLoadedLevel"/>; may be <see langword="null"/> if the
    /// loaded level has no session chat.
    /// </remarks>
    private SessionChat SessionChat => LevelLoader.GetLoadedLevel().SessionChat;

	/// <summary>
	/// Resolves the parent <see cref="CanvasLayer"/>, hooks visibility changes, and starts hidden.
	/// </summary>
	/// <exception cref="InvalidOperationException">
	/// Thrown when the immediate parent is not a <see cref="CanvasLayer"/>.
	/// </exception>
	public override void _Ready()
	{
		CanvasLayerParent = GetParent<CanvasLayer>();
		if (CanvasLayerParent is null)
		{
			throw new InvalidOperationException("Expected CanvasLayer parent.");
		}

		CanvasLayerParent.VisibilityChanged += _on_canvas_layer_visibility_changed;
		CanvasLayerParent.Visible = false;
	}

	/// <summary>
	/// Unsubscribes from the parent layer's <see cref="CanvasItem.VisibilityChanged"/> signal.
	/// </summary>
	public override void _ExitTree()
	{

		if (CanvasLayerParent is not null)
		{
			CanvasLayerParent.VisibilityChanged -= _on_canvas_layer_visibility_changed;
		}
	}

	/// <summary>
	/// Toggles the parent layer when the <c>Pause</c> action is just pressed on the authority peer
	/// and the player is not typing in chat.
	/// </summary>
	/// <param name="event">Incoming input event; non-key events are ignored for the pause toggle.</param>
	/// <remarks>
	/// Non-authority peers return immediately. Typing state comes from
	/// <see cref="Player.SessionChat"/>.<see cref="SessionChat.GetIsTyping"/>.
	/// </remarks>
	public override void _Input(InputEvent @event)
	{
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		bool isTyping = LevelLoader.GetLoadedLevel().SessionChat.IsTyping;

		if (@event is InputEventKey)
		{
			if (Input.IsActionJustPressed(new StringName("Pause")) && !isTyping)
			{
				CanvasLayerParent.Visible = !CanvasLayerParent.Visible;
			}
		}
	}

	/// <summary>
	/// Applies mouse mode, player input locks, and chat-entry gating to match the parent layer's visibility.
	/// </summary>
	/// <remarks>
	/// When visible: mouse is <see cref="Input.MouseModeEnum.Visible"/>,
	/// <see cref="Player.InputDisabled"/> / <see cref="Player.LookDisabled"/> are
	/// <see langword="true"/>, and <see cref="SessionChat.CanEnterChat"/> is
	/// <see langword="false"/> when a session chat exists. When hidden: mouse is captured,
	/// both player flags are <see langword="false"/>, and chat entry is re-enabled.
	/// </remarks>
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
}
