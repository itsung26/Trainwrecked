using Godot;
using System;

public partial class PlayerCamera : TrainwreckedCamera
{
	[ExportGroup("Node References")]
	[Export] public Player Player { get; set; }
	[Export] public Node3D PlayerCameraPivot { get; set; }

	public override void _Ready()
	{
		base._Ready();

		if (!IsMultiplayerAuthority())
		{
			Current = false;
			return;
		}
		else
		{
			Current = true;
		}

		if (Position != Vector3.Zero)
		{
			GD.PushWarning("PlayerCamera is not at the origin.");
		}
	}

    public override void _Input(InputEvent @event)
    {
        base._Input(@event);

		if (!IsMultiplayerAuthority())
		{
			return;
		}

		if (@event is InputEventMouseMotion && !Player.LookDisabled)
		{
			// store the relative movement of the mouse from the last frame
			InputEventMouseMotion NewMouseMotionEvent = @event as InputEventMouseMotion;
			Vector2 RelativeMovement = NewMouseMotionEvent.Relative;

			float NewPlayerRotation = Player.Rotation.Y - RelativeMovement.X * Player.MouseSensitivity / 10.0f;
			Player.Rotation = new Vector3(Player.Rotation.X, NewPlayerRotation, Player.Rotation.Z);

			float NewCameraPivotRotation = PlayerCameraPivot.Rotation.X - RelativeMovement.Y * Player.MouseSensitivity / 10.0f;
			PlayerCameraPivot.Rotation = new Vector3(Math.Clamp(NewCameraPivotRotation, Mathf.DegToRad(Player.MaxLookDownAngle), Mathf.DegToRad(Player.MaxLookUpAngle)), PlayerCameraPivot.Rotation.Y, PlayerCameraPivot.Rotation.Z);

		}
    }

	public override void _Process(double delta)
	{
		base._Process(delta);

		if (!IsMultiplayerAuthority())
		{
			return;
		}
	}
}
