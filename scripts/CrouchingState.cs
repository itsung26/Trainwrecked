using Godot;

/// <summary>
/// Placeholder crouch locomotion. No crouch behavior is implemented yet.
/// </summary>
[GlobalClass]
public partial class CrouchingState : PlayerLocomotionState
{
	public override void _PhysicsProcess(double delta)
	{
		if (!Player.IsOnFloor())
		{
			TransitionTo("FallingState");
		}
		else
		{
			Vector3 velocity = Player.Velocity;
			velocity.X = Mathf.MoveToward(velocity.X, 0, Player.Speed * Player.GlobalSpeedModifier);
			velocity.Z = Mathf.MoveToward(velocity.Z, 0, Player.Speed * Player.GlobalSpeedModifier);
			Player.Velocity = velocity;
		}

		Player.MoveAndSlide();
	}
}
