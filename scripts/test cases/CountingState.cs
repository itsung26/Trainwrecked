using Godot;

/// <summary>
/// Test <see cref="State"/> that counts process / physics ticks while active.
/// </summary>
[GlobalClass]
public partial class CountingState : State
{
	/// <summary>Times <see cref="_Process"/> ran since the last enter.</summary>
	public int ProcessTicks { get; private set; }

	/// <summary>Times <see cref="_PhysicsProcess"/> ran since the last enter.</summary>
	public int PhysicsTicks { get; private set; }

	public override void OnEnter()
	{
		base.OnEnter();
		ProcessTicks = 0;
		PhysicsTicks = 0;
	}

	public override void _Process(double delta)
	{
		ProcessTicks++;
	}

	public override void _PhysicsProcess(double delta)
	{
		PhysicsTicks++;
	}
}
