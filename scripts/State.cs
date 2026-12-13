using Godot;
using Godot.Collections;
using System;
using System.Linq;

/// <summary>
/// Named scene-tree node that a <see cref="StateMachine"/> can enter and exit.
/// </summary>
/// <remarks>
/// Subclasses put mode-specific behavior in <see cref="OnEnter"/>, <see cref="OnExit"/>,
/// <see cref="_Process"/>, and <see cref="_PhysicsProcess"/>. Inactive states keep
/// process and physics process disabled so Godot does not tick them; the active state
/// enables both when entered.
/// <para>
/// <see cref="Machine"/> is the parent <see cref="StateMachine"/>, resolved in
/// <see cref="_Ready"/>. Use <see cref="TransitionTo(string)"/> /
/// <see cref="TransitionTo(State)"/> to request a change from inside a state.
/// </para>
/// <para>
/// Equality, including <c>==</c> and <c>!=</c>, treats two states as the same when they are
/// the same instance or share a <see cref="Node.Name"/>. A <see langword="null"/> operand
/// compares unequal to any instance, and two null operands compare equal.
/// </para>
/// </remarks>
[GlobalClass, Tool]
public partial class State : Node, IEquatable<State>
{
	/// <summary>
	/// <see langword="true"/> after <see cref="OnEnter"/> and <see langword="false"/> after <see cref="OnExit"/>.
	/// </summary>
	public bool IsActive { get; private set; }

	/// <summary>
	/// Parent <see cref="StateMachine"/> that owns this state, or <see langword="null"/> when
	/// the parent is missing or not a machine.
	/// </summary>
	public StateMachine Machine => GetParent() as StateMachine;

	/// <summary>
	/// <see langword="true"/> when <see cref="StateMachine.EnterState(State)"/> may exit and enter
	/// this state again while it is already <see cref="StateMachine.CurrentState"/>.
	/// </summary>
	/// <remarks>
	/// When <see langword="false"/>, a request to enter the already current state returns
	/// before <see cref="OnEnter"/> or <see cref="OnExit"/> runs.
	/// </remarks>
	[Export] public bool CanBeReentered { get; set; }

	/// <summary>
	/// Creates a state and assigns <see cref="Node.Name"/>.
	/// </summary>
	/// <param name="name">Node name used for lookup and equality.</param>
	public State(string name)
	{
		Name = name;
	}

	public State()
	{
	}

    public override string[] _GetConfigurationWarnings()
    {
        string[] baseWarnings = base._GetConfigurationWarnings();
        Array<string> warnings = new ();

        if (baseWarnings is not null)
        {
            warnings.AddRange(baseWarnings);
        }

        if (!HasMachineParent())
        {
            warnings.Add("Must have state machine parent.");
        }

        return warnings.ToArray();
    }

	/// <summary>
	/// Resolves <see cref="Machine"/> from the parent and disables processing until entered.
	/// </summary>
	public override void _Ready()
	{
        if (Engine.IsEditorHint())
        {
            return;
        }

		// Inactive until the machine enters this state.
		SetProcess(false);
		SetPhysicsProcess(false);
	}

	/// <summary>
	/// Marks this state active and enables process / physics process for the node.
	/// </summary>
	/// <remarks>
	/// Overrides should call this base implementation so <see cref="IsActive"/> and
	/// process flags stay correct. Put per-frame work in <see cref="_Process"/> /
	/// <see cref="_PhysicsProcess"/> overrides.
	/// </remarks>
	public virtual void OnEnter()
	{
		IsActive = true;
		SetProcess(true);
		SetPhysicsProcess(true);
	}

	/// <summary>
	/// Marks this state inactive and disables process / physics process for the node.
	/// </summary>
	/// <remarks>
	/// Overrides should call this base implementation so <see cref="IsActive"/> and
	/// process flags stay correct.
	/// </remarks>
	public virtual void OnExit()
	{
		IsActive = false;
		SetProcess(false);
		SetPhysicsProcess(false);
	}

	/// <summary>
	/// Asks <see cref="Machine"/> to enter the collected state named <paramref name="stateName"/>.
	/// </summary>
	/// <param name="stateName">Node name of a sibling state on <see cref="Machine"/>.</param>
	protected void TransitionTo(string stateName)
	{
		Machine.EnterState(stateName);
	}

	/// <summary>
	/// Asks <see cref="Machine"/> to enter <paramref name="state"/>.
	/// </summary>
	/// <param name="state">Sibling state on <see cref="Machine"/>.</param>
	protected void TransitionTo(State state)
	{
		Machine.EnterState(state);
	}

	/// <summary>
	/// Asks <see cref="Machine"/> to enter the state at <paramref name="stateIndex"/>.
	/// </summary>
	/// <param name="stateIndex">Zero-based index in <see cref="StateMachine.States"/>.</param>
	protected void TransitionTo(int stateIndex)
	{
		Machine.EnterState(stateIndex);
	}

    private bool HasMachineParent()
    {
        if (GetParent() as StateMachine is not null)
        {
            return true;
        }

        return false;
    }

	/// <summary>
	/// Returns the debug instance string for this state.
	/// </summary>
	/// <returns>The string produced by <see cref="Debug.GenerateInstanceToString"/>.</returns>
	public override string ToString()
	{
		return Debug.GenerateInstanceToString(this);
	}

	/// <summary>
	/// Returns whether <paramref name="obj"/> is a <see cref="State"/> equal to this instance.
	/// </summary>
	/// <param name="obj">Object to compare. A non-state or <see langword="null"/> compares unequal.</param>
	/// <returns>
	/// <see langword="true"/> when <paramref name="obj"/> is a <see cref="State"/> that passes
	/// <see cref="Equals(State)"/>; otherwise <see langword="false"/>.
	/// </returns>
	public override bool Equals(object obj)
	{
		return Equals(obj as State);
	}

	/// <summary>
	/// Returns whether <paramref name="other"/> is this instance or has the same <see cref="Node.Name"/>.
	/// </summary>
	/// <param name="other">State to compare. May be <see langword="null"/>.</param>
	/// <returns>
	/// <see langword="false"/> when <paramref name="other"/> is <see langword="null"/>;
	/// otherwise <see langword="true"/> when both refer to the same instance or share a name.
	/// </returns>
	public bool Equals(State other)
	{
		if (other is null)
		{
			return false;
		}

		return ReferenceEquals(this, other) || Name == other.Name;
	}

	/// <summary>
	/// Returns a hash code derived from <see cref="Node.Name"/>.
	/// </summary>
	/// <returns>The name's hash code, or <c>0</c> when <see cref="Node.Name"/> is <see langword="null"/>.</returns>
	public override int GetHashCode()
	{
		return Name?.GetHashCode() ?? 0;
	}

	/// <summary>
	/// Returns whether <paramref name="a"/> and <paramref name="b"/> are the same instance or share a <see cref="Node.Name"/>.
	/// </summary>
	/// <param name="a">Left operand. May be <see langword="null"/>.</param>
	/// <param name="b">Right operand. May be <see langword="null"/>.</param>
	/// <returns>
	/// <see langword="true"/> when both are the same instance (including both <see langword="null"/>)
	/// or both are non-null and have the same name; otherwise <see langword="false"/>.
	/// </returns>
	public static bool operator ==(State a, State b)
	{
		if (ReferenceEquals(a, b))
		{
			return true;
		}

		if (a is null || b is null)
		{
			return false;
		}

		return a.Name == b.Name;
	}

	/// <summary>
	/// Returns whether <paramref name="a"/> and <paramref name="b"/> fail <see cref="op_Equality"/>.
	/// </summary>
	/// <param name="a">Left operand. May be <see langword="null"/>.</param>
	/// <param name="b">Right operand. May be <see langword="null"/>.</param>
	/// <returns>The negation of <see cref="op_Equality"/> for the same operands.</returns>
	public static bool operator !=(State a, State b)
	{
		return !(a == b);
	}
}
