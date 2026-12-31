using System;
using Godot;

public partial class ItemWidget : Panel
{
    private bool _initialized;
    private GridInventoryView _gridInventoryViewParent;
    private Vector2I _cellPosition;
    private bool _rotated;
    private InventoryItem _boundItem;

    public void Initialize(InventoryItem inventoryItem, Vector2I cellPosition, bool rotated)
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

        AddThemeStyleboxOverride("panel", GetStyle());
        _boundItem = inventoryItem;
        _cellPosition = cellPosition;
        _rotated = rotated;
        ItemDefinition boundDefinition = _boundItem.Definition;
        Vector2I boundItemSize = _rotated ? boundDefinition.GetRotatedSize() : boundDefinition.Size;
        float parentDefaultCellSize = _gridInventoryViewParent.DefaultCellSize;

        GridContainer cellGrid = _gridInventoryViewParent.GetNodeOrNull<GridContainer>("CellGrid");
        if (cellGrid is null)
        {
            throw new InvalidOperationException();
        }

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

    // Adds a TextureRect that shows the bound item's icon inside the panel inset.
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

        StyleBoxFlat style = GetStyle();
        iconRect.SetAnchorsPreset(LayoutPreset.FullRect);
        iconRect.OffsetLeft = style.ContentMarginLeft;
        iconRect.OffsetTop = style.ContentMarginTop;
        iconRect.OffsetRight = -style.ContentMarginRight;
        iconRect.OffsetBottom = -style.ContentMarginBottom;
        AddChild(iconRect);
    }

    // Returns the bound item's icon, rotated clockwise when the widget is rotated.
    // Returns null when the bound item has no icon.
    private Texture2D GetIconTexture()
    {
        Texture2D icon = _boundItem.Definition.Icon;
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
    
    // Returns the panel style matching GridInventoryView cells.
    private StyleBoxFlat GetStyle()
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(0.16f, 0.17f, 0.18f, 1),
            BorderColor = new Color(0.32f, 0.31f, 0.26f, 1),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 2,
            CornerRadiusTopRight = 2,
            CornerRadiusBottomRight = 2,
            CornerRadiusBottomLeft = 2,
            ContentMarginLeft = 2,
            ContentMarginTop = 2,
            ContentMarginRight = 2,
            ContentMarginBottom = 2,
        };
    }
}