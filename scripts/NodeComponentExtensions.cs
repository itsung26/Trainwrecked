using Godot;

/// <summary>
/// Extension helpers for resolving <see cref="Component"/> children on a <see cref="Node"/>.
/// </summary>
public static class NodeComponentExtensions
{
    /// <summary>
    /// Returns the first direct child of <paramref name="node"/> that is of type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">Concrete <see cref="Component"/> subtype to find.</typeparam>
    /// <param name="node">Parent whose immediate children are searched.</param>
    /// <returns>
    /// The first matching child in child order, or <see langword="null"/> when none match.
    /// </returns>
    /// <remarks>
    /// Only direct children are considered; nested descendants are not searched.
    /// </remarks>
    public static T GetComponent<T>(this Node node) where T : Component
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is T match)
                return match;
        }
        return null;
    }

    /// <summary>
    /// Returns the direct child of <paramref name="node"/> named <paramref name="componentName"/>
    /// that is of type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">Concrete <see cref="Component"/> subtype to find.</typeparam>
    /// <param name="node">Parent whose immediate children are searched.</param>
    /// <param name="componentName">Exact node name of the component to return.</param>
    /// <returns>
    /// The matching child, or <see langword="null"/> when no direct child has that name and type.
    /// </returns>
    /// <remarks>
    /// Only direct children are considered; nested descendants are not searched.
    /// A child with the requested name is ignored when it is not a <typeparamref name="T"/>.
    /// </remarks>
    public static T GetComponent<T>(this Node node, string componentName) where T : Component
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is T match && match.Name == componentName)
                return match;
        }
        return null;
    }
}
