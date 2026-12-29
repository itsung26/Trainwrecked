using Godot;
using System;

/// <summary>
/// Abstract scene-tree base for attachable gameplay components under a parent <see cref="Node"/>.
/// </summary>
/// <remarks>
/// Subclasses such as <see cref="HealthComponent"/> live as direct children of the owning node and
/// are resolved with <see cref="NodeComponentExtensions.GetComponent{T}(Node)"/>.
/// After a property changes, subclasses must call <see cref="QueuePropertyChanged"/>.
/// </remarks>
[GlobalClass, Tool, Icon("res://addons/at-icons/node/jigsaw_piece.svg")]
public abstract partial class Component : Node
{
    /// <summary>
    /// Emitted when a subclass property that listeners should observe has changed.
    /// </summary>
    /// <remarks>
    /// Emit lazily via <see cref="QueuePropertyChanged"/>; several changes may share one emission,
    /// so listeners should re-read the current state.
    /// </remarks>
    [Signal] public delegate void PropertyChangedEventHandler();

    // True while a deferred PropertyChanged emission is pending.
    private bool _propertyChangedQueued;

    /// <summary>
    /// Queues a single deferred <see cref="PropertyChanged"/> emission.
    /// Further calls do nothing until the pending one has been emitted.
    /// </summary>
    protected void QueuePropertyChanged()
    {
        if (_propertyChangedQueued)
        {
            return;
        }

        _propertyChangedQueued = true;
        CallDeferred(MethodName.FlushPropertyChanged);
    }

    private void FlushPropertyChanged()
    {
        // Clear first so changes made by listeners queue a new emission.
        _propertyChangedQueued = false;
        EmitSignal(SignalName.PropertyChanged);
    }
}
