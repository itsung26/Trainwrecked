using System;
using Godot;

public partial class ItemWidget : Panel
{
    private bool _initialized;
    private GridInventoryView _gridInventoryViewParent;
    private Vector2I _cellPosition;

    public ItemDefinition BoundItem { get; private set; }

    public void Initialize(ItemDefinition itemDefinition, Vector2I cellPosition)
    {
        ArgumentNullException.ThrowIfNull(itemDefinition);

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
        BoundItem = itemDefinition;
        _cellPosition = cellPosition;
        Vector2I boundItemSize = BoundItem.Size;
        float parentDefaultCellSize = _gridInventoryViewParent.DefaultCellSize;
        Size = new(boundItemSize.X * parentDefaultCellSize, boundItemSize.Y * parentDefaultCellSize);

        GridContainer cellGrid = _gridInventoryViewParent.GetNodeOrNull<GridContainer>("CellGrid");
        if (cellGrid is null)
        {
            throw new InvalidOperationException();
        }

        float hSeparation = cellGrid.GetThemeConstant("h_separation");
        float vSeparation = cellGrid.GetThemeConstant("v_separation");
        Position = new(
            _cellPosition.X * (parentDefaultCellSize + hSeparation),
            _cellPosition.Y * (parentDefaultCellSize + vSeparation));

        _initialized = true;
    }
    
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