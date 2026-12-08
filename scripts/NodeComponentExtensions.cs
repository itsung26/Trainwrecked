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
}
