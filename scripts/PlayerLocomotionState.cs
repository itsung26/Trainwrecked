using Godot;

/// <summary>
/// <see cref="State"/> subclass for player locomotion modes under <see cref="Player"/>'s
/// locomotion <see cref="StateMachine"/>.
/// </summary>
[GlobalClass]
public partial class PlayerLocomotionState : State
{
	/// <summary>
	/// Owning <see cref="Player"/> (parent of <see cref="State.Machine"/>).
	/// </summary>
	protected Player Player { get; private set; }

	public override void _Ready()
	{
		base._Ready();
		if (Engine.IsEditorHint())
		{
			return;
		}

		Player = Machine?.GetParent() as Player;
		if (Player is null)
		{
			Debug.LogError($"Locomotion state '{Name}' expected Player as state machine parent.");
		}
	}

	/// <summary>
	/// Move vector from Left/Right/Forwards/Backwards, or zero when input is disabled.
	/// </summary>
	protected Vector2 GetMoveInput()
	{
		if (Player.InputDisabled)
		{
			return Vector2.Zero;
		}

		return Input.GetVector("Left", "Right", "Forwards", "Backwards");
	}
}
