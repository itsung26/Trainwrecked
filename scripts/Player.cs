using Godot;
using System;

public partial class Player : CharacterBody3D
{
	#region Regular Variables
	// The interactable that the player is currently looking at. Can be a button, a holdable object, etc.
	public Interactable CurrentSelection { get; private set; }
	public PickupableBody CurrentHeldBody { get; set; }
	#endregion

	#region Exported Variables
	[ExportGroup("Node References")]
	[Export] private Node3D PlayerCameraPivot { get; set; }
	[Export] private Camera3D PlayerCamera { get; set; }
	[Export] private StateMachine LocomotionStateMachine { get; set; }
	[Export] private RayCast3D InteractRaycast { get; set; }
	[Export] private Label3D PlayerIdLabel { get; set; }
	[Export] public Node3D PickupableBodyTarget { get; set; }
	/// <summary>Level session chat; used to block input while typing.</summary>
	private SessionChat SessionChat => LevelLoader.GetLoadedLevel().SessionChat;
	[Export] private Node3D PlayerModelTreeRoot { get; set; }

	[ExportGroup("Movement")]
	[Export] public float Speed = 5.0f;
	[Export] public float MaxAirSpeed { get; set; } = 7.0f;
	[Export] public float AirAcceleration { get; set; } = 10.0f;
	[Export] public float GlobalSpeedModifier { get; set; } = 1.0f;
	[Export] public float JumpVelocity = 4.5f;
	[Export] public float SprintSpeedMultiplier = 1.5f;

	[ExportGroup("Input")]
	[Export] public float MouseSensitivity = 1.0f;
	[Export] public bool InputDisabled = false;
	[Export] public bool LookDisabled = false;
	#endregion

	#region Signals
	[Signal]
	public delegate void SelectionChangedEventHandler(Interactable previous, Interactable current);
	#endregion

	// MultiplayerSpawner requires authority changes here (not in _Ready / after AddChild),
	// or MultiplayerSynchronizer fails to process the pending spawn.
	public override void _EnterTree()
	{
		if (int.TryParse(Name, out int peerId))
		{
			SetMultiplayerAuthority(peerId);
		}
	}

	public override void _Ready()
	{
		PlayerIdLabel.Text = Name;
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		if (SessionChat is not null)
		{
			SessionChat.TypingChanged += _on_session_chat_typing_changed;
			_on_session_chat_typing_changed(SessionChat.IsTyping);
		}

		Input.SetMouseMode(Input.MouseModeEnum.Captured);
		// Initialize locomotion state
		if (!IsOnFloor())
		{
			LocomotionStateMachine.EnterState("FallingState");
		}
		else
		{
			LocomotionStateMachine.EnterState("GroundedState");
		}
		PlayerIdLabel.Visible = false;
		PlayerModelTreeRoot.Visible = false;
	}

	public override void _ExitTree()
	{
		if (SessionChat is not null)
		{
			SessionChat.TypingChanged -= _on_session_chat_typing_changed;
		}
	}


	public override void _Input(InputEvent NewEvent)
	{
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		if (NewEvent is InputEventMouseMotion && !LookDisabled)
		{
			// store the relative movement of the mouse from the last frame
			InputEventMouseMotion NewMouseMotionEvent = NewEvent as InputEventMouseMotion;
			Vector2 RelativeMovement = NewMouseMotionEvent.Relative;

			float NewPlayerRotation = Rotation.Y - RelativeMovement.X * MouseSensitivity / 10.0f;
			Rotation = new Vector3(Rotation.X, NewPlayerRotation, Rotation.Z);

			float NewCameraPivotRotation = PlayerCameraPivot.Rotation.X - RelativeMovement.Y * MouseSensitivity / 10.0f;
			PlayerCameraPivot.Rotation = new Vector3(Math.Clamp(NewCameraPivotRotation, -1.5f, 1.5f), PlayerCameraPivot.Rotation.Y, PlayerCameraPivot.Rotation.Z);

		}

		else if (NewEvent is InputEventKey NewKeyEvent)
		{
			if (Input.IsActionJustPressed("Interact") && !InputDisabled)
			{
				// Drop logic for held body
				if (CurrentHeldBody is not null)
				{
					CurrentHeldBody.Rpc(Interactable.MethodName.Interact);
				}
				// interact logic for currently highlighted selectable.
				else if (CurrentSelection is not null)
				{
					CurrentSelection.Rpc(Interactable.MethodName.Interact);
				}
			}
		}
	}

	public override void _Process(double delta)
	{
		// Skip player logic if this player is a peer puppet.
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		UpdateInteractableSelection();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		LocomotionStateMachine.CurrentState?.OnPhysicsUpdate(delta);
		MoveAndSlide();
	}

	public void UpdateInteractableSelection()
	{
		Interactable hitInteractable = InteractRaycast.GetCollider() as Interactable;

		// Prevent selection of invalid objects.
		if (!GodotObject.IsInstanceValid(hitInteractable))
		{
			hitInteractable = null;
		}

		Interactable previous = CurrentSelection;

		// Prevent previous from referencing invalid objects.
		if (!GodotObject.IsInstanceValid(previous))
		{
			previous = null;
		}

		// Treat non-selectable hits as empty space so the old selection clears.
		// Must run before the same-target early out: Selectable can flip to false
		// while still looking at the current selection (e.g. pickup hold).
		if (hitInteractable is not null && !hitInteractable.Selectable)
		{
			hitInteractable = null;
		}

		// selected object -> same selected object: abort
		if (CurrentSelection is not null && CurrentSelection.Equals(hitInteractable))
		{
			return;
		}

		// selected object -> nothing
		if (hitInteractable is null && CurrentSelection is not null)
		{
			CurrentSelection.Selected = false;

			CurrentSelection = hitInteractable;
		}
		// Selected object -> different selected object
		else if (hitInteractable is not null && CurrentSelection is not null)
		{
			CurrentSelection.Selected = false;
			hitInteractable.Selected = true;
			
			CurrentSelection = hitInteractable;
		}
		// nothing -> selected object
		else if (hitInteractable is not null && CurrentSelection is null)
		{
			hitInteractable.Selected = true;

			CurrentSelection = hitInteractable;
		}

		if (!ReferenceEquals(previous, CurrentSelection))
		{
			EmitSignal(SignalName.SelectionChanged, previous, CurrentSelection);
		}
	}

	public Camera3D GetPlayerCamera()
	{
		if (PlayerCamera is null)
		{
			throw new InvalidOperationException();
		}

		return PlayerCamera;
	}

	private void _on_session_chat_typing_changed(bool isTyping)
	{
		InputDisabled = isTyping;
		LookDisabled = isTyping;
	}

}
