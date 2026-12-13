using Godot;

/// <summary>
/// Floor locomotion at walk speed, with jump and transitions to fall / sprint.
/// </summary>
[GlobalClass]
public partial class GroundedState : PlayerLocomotionState
{
	public override void _PhysicsProcess(double delta)
	{
		if (!Player.IsOnFloor())
		{
			TransitionTo("FallingState");
		}
		else if (Input.IsActionPressed("Sprint") && !Player.InputDisabled && GetMoveInput() != Vector2.Zero)
		{
			TransitionTo("SprintingState");
		}
		else
		{
			float groundedSpeed = Player.Speed * Player.GlobalSpeedModifier;
			Vector2 inputDir = GetMoveInput();
			Vector3 direction = (Player.Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();
			Vector3 velocity = Player.Velocity;

			if (direction != Vector3.Zero)
			{
				velocity.X = direction.X * groundedSpeed;
				velocity.Z = direction.Z * groundedSpeed;
			}
			else
			{
				velocity.X = Mathf.MoveToward(Player.Velocity.X, 0, groundedSpeed);
				velocity.Z = Mathf.MoveToward(Player.Velocity.Z, 0, groundedSpeed);
			}

			// Handle jump AFTER lateral movement to avoid b-hopping.
			if (Input.IsActionJustPressed("Jump") && !Player.InputDisabled)
			{
				velocity.Y = Player.JumpVelocity;
			}

			Player.Velocity = velocity;
		}

		Player.MoveAndSlide();
	}
}
