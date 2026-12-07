using Godot;

/// <summary>
/// A single wedge of a <see cref="SelectionWheel"/> ring, drawn as a <see cref="Polygon2D"/>.
/// </summary>
/// <remarks>
/// <para>
/// Place instances as children of the wheel's ring node. <see cref="SelectionWheel"/> builds each
/// segment's polygon from its <see cref="SpaceBias"/> and drives <see cref="Selected"/> from hover.
/// </para>
/// <para>
/// At runtime, fill color comes from <see cref="Configuration"/> and lerps between normal and
/// selection colors when <see cref="Selected"/> changes. With no configuration, the fill is white.
/// Editor runs skip color updates so tool mode does not fight scene edits.
/// </para>
/// </remarks>
[GlobalClass, Tool]
public partial class SelectionWheelSegment : Polygon2D
{
    private float _spaceBias = 1.0f;

    /// <summary>
    /// Relative angular weight of this segment on the ring.
    /// </summary>
    /// <remarks>
    /// Values are clamped to be non-negative. <see cref="SelectionWheel"/> normalizes all sibling
    /// biases around the circle; if every bias is zero, segments share equal spans.
    /// </remarks>
    [Export] public float SpaceBias
    {
        get => _spaceBias;
        set => _spaceBias = Mathf.Max(0.0f, value);
    }

    /// <summary>
    /// Whether this segment is the currently highlighted selection.
    /// </summary>
    /// <remarks>
    /// When <see langword="true"/>, color lerps toward
    /// <see cref="SelectionWheelSegmentConfig.SelectionColor"/>; otherwise toward
    /// <see cref="SelectionWheelSegmentConfig.NormalColor"/>.
    /// </remarks>
    [Export] public bool Selected { get; set; }

    /// <summary>
    /// Colors and transition speed used while selected or idle.
    /// </summary>
    /// <remarks>
    /// May be <see langword="null"/>; in that case the segment fill stays white.
    /// </remarks>
    [Export] public SelectionWheelSegmentConfig Configuration { get; set; }

    /// <summary>
    /// Applies the initial fill color from <see cref="Configuration"/> outside the editor.
    /// </summary>
    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        
        if (Configuration is null)
        {
            Color = Colors.White;
        }
        else
        {
            Color col = Selected ? Configuration.SelectionColor : Configuration.NormalColor;
            Color = col;
        }
    }

    /// <summary>
    /// Advances the selected/idle color transition each frame outside the editor.
    /// </summary>
    /// <param name="delta">Elapsed seconds since the previous frame.</param>
    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        
        UpdateColor(delta);
    }

    /// <summary>
    /// Lerps <see cref="Polygon2D.Color"/> toward the target from <see cref="Configuration"/>
    /// using <see cref="SelectionWheelSegmentConfig.ColorChangeSpeed"/>.
    /// </summary>
    /// <param name="delta">Elapsed seconds used to scale the lerp weight.</param>
    private void UpdateColor(double delta)
    {
        if (Configuration is null)
        {
            Color = Colors.White;
            return;
        }

        Color selectedCol = Configuration.SelectionColor;
        Color regularCol = Configuration.NormalColor;
        float changeSpeed = Configuration.ColorChangeSpeed;
        if (Selected && Color != selectedCol)
        {
            Color = Color.Lerp(selectedCol, changeSpeed * (float)delta);
        }
        else if (!Selected && Color != regularCol)
        {
            Color = Color.Lerp(regularCol, changeSpeed * (float)delta);
        }
    }
}
