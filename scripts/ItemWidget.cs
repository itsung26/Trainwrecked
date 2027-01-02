using System;
using Godot;

public partial class ItemWidget : Panel
{
    private bool _initialized;
    private GridInventoryView _gridInventoryViewParent;
    private Vector2I _cellPosition;
    private bool _rotated;
    private StyleBoxFlat _normalStyle;
    private StyleBoxFlat _hoverStyle;
    private bool _mouseInside;

    [Export] public InventoryItem BoundItem { get; private set; }

    [Signal] public delegate void DragStartedEventHandler(ItemWidget widget);
    [Signal] public delegate void DragStoppedEventHandler(ItemWidget widget);

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb)
        {
            if (mb.Pressed && mb.ButtonIndex == MouseButton.Left)
            {
                EmitSignal(SignalName.DragStarted, this);
                AcceptEvent();
            }
            else if (!mb.Pressed && mb.ButtonIndex == MouseButton.Left)
            {
                EmitSignal(SignalName.DragStopped, this);
                AcceptEvent();
            }
        }
    }

    public override void _ExitTree()
    {
        DisconnectMouseSignals();
    }

    public void Initialize(
        InventoryItem inventoryItem,
        Vector2I cellPosition,
        bool rotated,
        StyleBoxFlat normalStyle,
        StyleBoxFlat hoverStyle)
    {
        ArgumentNullException.ThrowIfNull(inventoryItem);

        if (_initialized)
        {
            throw new InvalidOperationException();
        }

        _gridInventoryViewParent = GetParent() as GridInventoryView;
        if (_gridInventoryViewParent is null)
        {
            throw new InvalidOperationException();
        }

        if (!IsInsideTree())
        {
            throw new InvalidOperationException();
        }

        GridContainer cellGrid = _gridInventoryViewParent.GetNodeOrNull<GridContainer>("CellGrid");
        if (cellGrid is null)
        {
            throw new InvalidOperationException();
        }

        ConnectMouseSignals();

        _normalStyle = normalStyle;
        _hoverStyle = hoverStyle;
        BoundItem = inventoryItem;
        _cellPosition = cellPosition;
        _rotated = rotated;
        ItemDefinition boundDefinition = BoundItem.Definition;
        Vector2I boundItemSize = _rotated ? boundDefinition.GetRotatedSize() : boundDefinition.Size;
        float parentDefaultCellSize = _gridInventoryViewParent.DefaultCellSize;

        SetStyleBoxThemeOverride(normalStyle);

        float hSeparation = cellGrid.GetThemeConstant("h_separation");
        float vSeparation = cellGrid.GetThemeConstant("v_separation");
        Size = new(
            boundItemSize.X * parentDefaultCellSize + (boundItemSize.X - 1) * hSeparation,
            boundItemSize.Y * parentDefaultCellSize + (boundItemSize.Y - 1) * vSeparation);
        Position = new(
            _cellPosition.X * (parentDefaultCellSize + hSeparation),
            _cellPosition.Y * (parentDefaultCellSize + vSeparation));
        DrawIcon();

        _initialized = true;
    }

    // Adds a TextureRect that shows the bound item's icon filling the panel.
    private void DrawIcon()
    {
        TextureRect iconRect = new()
        {
            Name = "Icon",
            MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Texture = GetIconTexture(),
        };

        iconRect.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(iconRect);
    }

    private StyleBoxFlat GetActiveStyleBox()
    {
        throw new NotImplementedException();
    }

    private void SetStyleBoxThemeOverride(StyleBoxFlat styleBoxFlat)
    {
        if (styleBoxFlat is null)
        {
            RemoveThemeStyleboxOverride("panel");
            return;
        }

        AddThemeStyleboxOverride("panel", styleBoxFlat);
    }

    private Texture2D GetIconTexture()
    {
        Texture2D icon = BoundItem.Definition.Icon;
        if (icon is null)
        {
            return null;
        }

        if (!_rotated)
        {
            return icon;
        }

        Image image = icon.GetImage();
        if (image is null)
        {
            return icon;
        }

        image.Rotate90(ClockDirection.Clockwise);
        return ImageTexture.CreateFromImage(image);
    }

    private void ConnectMouseSignals()
    {
        MouseEntered += _on_widget_mouse_entered;
        MouseExited += _on_widget_mouse_exited;
    }
    
    private void DisconnectMouseSignals()
    {
        MouseEntered -= _on_widget_mouse_entered;
        MouseExited -= _on_widget_mouse_exited;
    }

    private void _on_widget_mouse_entered()
    {
        _mouseInside = true;
        if (!_gridInventoryViewParent.DraggingWidget)
        {
            SetStyleBoxThemeOverride(_hoverStyle);
        }
    }

    private void _on_widget_mouse_exited()
    {
        _mouseInside = false;
        if (!_gridInventoryViewParent.DraggingWidget)
        {
            SetStyleBoxThemeOverride(_normalStyle);
        }
    }
}