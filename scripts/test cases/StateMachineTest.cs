using Godot;
using System;

/// <summary>
/// Harness for exercising <see cref="StateMachine"/> with on-screen status and buttons.
/// </summary>
public partial class StateMachineTest : TrainwreckedLevel
{
	[Export] public StateMachine Machine { get; set; }
	[Export] public Label CurrentStateLabel { get; set; }
	[Export] public Label PreviousStateLabel { get; set; }
	[Export] public Label StatesStatusLabel { get; set; }
	[Export] public RichTextLabel TransitionLog { get; set; }
	[Export] public Button IdleButton { get; set; }
	[Export] public Button RunningButton { get; set; }
	[Export] public Button CooldownButton { get; set; }
	[Export] public Button ReenterButton { get; set; }

	const int MaxLogLines = 24;

	public override void _Ready()
	{
		base._Ready();

		Input.SetMouseMode(Input.MouseModeEnum.Visible);

		Machine.StateChanged += _on_machine_state_changed;
		IdleButton.Pressed += () => Machine.EnterState("Idle");
		RunningButton.Pressed += () => Machine.EnterState("Running");
		CooldownButton.Pressed += () => Machine.EnterState("Cooldown");
		ReenterButton.Pressed += () =>
		{
			if (Machine.CurrentState is not null)
			{
				Machine.EnterState(Machine.CurrentState);
			}
		};

		AppendLog("[color=gray]Ready. Initial state entered by machine.[/color]");
		RefreshSummaryLabels();
	}

	public override void _ExitTree()
	{
		if (Machine is not null)
		{
			Machine.StateChanged -= _on_machine_state_changed;
		}

		base._ExitTree();
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey key || !key.Pressed || key.Echo)
		{
			return;
		}

		switch (key.Keycode)
		{
			case Key.Key1:
				Machine.EnterState("Idle");
				break;
			case Key.Key2:
				Machine.EnterState("Running");
				break;
			case Key.Key3:
				Machine.EnterState("Cooldown");
				break;
			case Key.R:
				if (Machine.CurrentState is not null)
				{
					Machine.EnterState(Machine.CurrentState);
				}
				break;
		}
	}

	public override void _Process(double delta)
	{
		base._Process(delta);
		RefreshStatusPanel();
	}

	void _on_machine_state_changed(State newState, State oldState)
	{
		string oldName = oldState is null ? "null" : oldState.Name;
		string newName = newState is null ? "null" : newState.Name;
		AppendLog($"[color=yellow]{oldName}[/color] → [color=lime]{newName}[/color]");
		RefreshSummaryLabels();
	}

	void RefreshSummaryLabels()
	{
		string current = Machine.CurrentState is null ? "null" : Machine.CurrentState.Name;
		string previous = Machine.PreviousState is null ? "null" : Machine.PreviousState.Name;
		CurrentStateLabel.Text = $"Current: {current}";
		PreviousStateLabel.Text = $"Previous: {previous}";
	}

	void RefreshStatusPanel()
	{
		var lines = new System.Text.StringBuilder();
		lines.AppendLine("State | Active | Process | Physics | ProcTicks | PhysTicks");
		lines.AppendLine("------+--------+---------+---------+-----------+----------");

		foreach (State state in Machine.States)
		{
			int processTicks = 0;
			int physicsTicks = 0;
			if (state is CountingState counting)
			{
				processTicks = counting.ProcessTicks;
				physicsTicks = counting.PhysicsTicks;
			}

			lines.AppendLine(
				$"{state.Name,-6} | {BoolCell(state.IsActive)} | {BoolCell(state.IsProcessing())} | {BoolCell(state.IsPhysicsProcessing())} | {processTicks,9} | {physicsTicks,8}");
		}

		lines.AppendLine();
		lines.AppendLine("1 Idle · 2 Running · 3 Cooldown · R re-enter current");
		lines.AppendLine("Cooldown has CanBeReentered; Idle/Running ignore re-enter.");
		StatesStatusLabel.Text = lines.ToString();
	}

	static string BoolCell(bool value)
	{
		return value ? "  yes  " : "   no  ";
	}

	void AppendLog(string line)
	{
		string existing = TransitionLog.Text;
		string next = string.IsNullOrEmpty(existing) ? line : existing + "\n" + line;
		string[] parts = next.Split('\n');
		if (parts.Length > MaxLogLines)
		{
			next = string.Join("\n", parts, parts.Length - MaxLogLines, MaxLogLines);
		}

		TransitionLog.Text = next;
	}
}
