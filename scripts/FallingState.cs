using Godot;

/// <summary>
/// Airborne locomotion: soft air steer, gravity, and landing into walk or sprint.
/// </summary>
[GlobalClass]
public partial class FallingState : PlayerLocomotionState
{
	public override void _PhysicsProcess(double delta)
	{
		if (Player.IsOnFloor())
		{
			if (Input.IsActionPressed("Sprint") && !Player.InputDisabled)
			{
				TransitionTo("SprintingState");
			}
			else
			{
				TransitionTo("GroundedState");
			}
		}
		else
		{
			Vector3 velocity = Player.Velocity;
			Vector2 inputDir = GetMoveInput();

			// Soft air steering: ease XZ toward wish velocity; preserve momentum with no input.
			if (inputDir != Vector2.Zero)
			{
				Vector3 wishDir = (Player.Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();
				Vector3 wishVelocity = wishDir * (Player.MaxAirSpeed * Player.GlobalSpeedModifier);
				float steer = Player.AirAcceleration * (float)delta;
				velocity.X = Mathf.MoveToward(velocity.X, wishVelocity.X, steer);
				velocity.Z = Mathf.MoveToward(velocity.Z, wishVelocity.Z, steer);
			}

			velocity += Player.GetGravity() * (float)delta;
			Player.Velocity = velocity;
		}

		Player.MoveAndSlide();
	}
}
