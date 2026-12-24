using Godot;
using System;

/// <summary>
/// Abstract scene-tree base for attachable gameplay components under a parent <see cref="Node"/>.
/// </summary>
/// <remarks>
/// Subclasses such as <see cref="HealthComponent"/> live as direct children of the owning node and
/// are resolved with <see cref="NodeComponentExtensions.GetComponent{T}"/>.
/// <see cref="PropertyChanged"/> must be emitted manually in subclasses whenever a property changes.
/// </remarks>
[GlobalClass, Tool, Icon("res://addons/at-icons/node/jigsaw_piece.svg")]

public abstract partial class Component : Node
{
    /// <summary>
    /// Emitted when a subclass property that listeners should observe has changed.
    /// </summary>
    [Signal]
    public delegate void PropertyChangedEventHandler();
}
