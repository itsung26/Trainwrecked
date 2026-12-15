using Godot;
using System;

/// <summary>
/// <see cref="Component"/> that tracks current and maximum hit points for an owning node.
/// </summary>
/// <remarks>
/// Both <see cref="Health"/> and <see cref="MaxHealth"/> are exported for the inspector.
/// Each setter clamps its value, skips work when the clamped value is unchanged, and emits
/// <see cref="Component.PropertyChanged"/> when it does change. Lowering <see cref="MaxHealth"/>
/// below the current <see cref="Health"/> does not automatically reduce <see cref="Health"/>.
/// </remarks>
[GlobalClass, Tool, Icon("res://addons/at-icons/node/heart.svg")]
public partial class HealthComponent : Component
{
    private int _health = 100;
    private int _maxHealth = 100;

    /// <summary>
    /// Upper bound for <see cref="Health"/>. Clamped to be at least <c>0</c>.
    /// </summary>
    /// <remarks>
    /// Changing this value does not clamp an existing <see cref="Health"/> that is already above the new maximum.
    /// </remarks>
    [Export] public int MaxHealth
    {
        get => _maxHealth;
        set
        {
            int clamped = Mathf.Max(0, value);
            if (_maxHealth == clamped)
            {
                return;
            }

            if (clamped < Health)
            {
                Health = clamped;
            }
            _maxHealth = clamped;
            EmitSignal(SignalName.PropertyChanged);
        }
    }

    /// <summary>
    /// Current hit points. Clamped to the inclusive range <c>0</c>..<see cref="MaxHealth"/>.
    /// </summary>
    [Export] public int Health
    {
        get => _health;
        set
        {
            int clamped = Mathf.Clamp(value, 0, MaxHealth);
            if (_health == clamped)
            {
                return;
            }

            _health = clamped;
            EmitSignal(SignalName.PropertyChanged);
        }
    }
    public override string ToString()
    {
        return Debug.GenerateInstanceToString(this);
    }

}
