using Godot;

[GlobalClass, Tool, Icon("res://addons/at-icons/control/backpack.svg")]
public partial class PlayerInventoryMenu : Control
{
	private float _cellSize = 64.0f;
	private Vector2I _gridShape = new(8, 6);

	[ExportGroup("Inventory Menu Properties")]
	[Export] private float CellSize
	{
		get => _cellSize;
		set
		{
			float clamped = Mathf.Max(0.1f, value);
			if (_cellSize == clamped)
			{
				return;
			}

			_cellSize = clamped;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}
	[Export] private Vector2I GridShape
	{
		get => _gridShape;
		set
		{
			Vector2I clamped = new(Mathf.Max(1, value.X), Mathf.Max(1, value.Y));
			if (_gridShape == clamped)
			{
				return;
			}

			_gridShape = clamped;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

	[ExportGroup("Node References")]
	[Export] private GridContainer InventoryGrid { get; set; }

    public override void _Ready()
	{
		UpdateGrid();
	}

	private void UpdateGrid()
	{
		InventoryGrid.Columns = GridShape.X;

		int targetCount = GridShape.X * GridShape.Y;
		Vector2 cellMinSize = new(CellSize, CellSize);
		StyleBox cellStyle = GetGridCellStyle();

		while (InventoryGrid.GetChildCount() < targetCount)
		{
			InventoryGrid.AddChild(CreateGridCell(InventoryGrid.GetChildCount(), cellMinSize, cellStyle));
		}

		while (InventoryGrid.GetChildCount() > targetCount)
		{
			Node extra = InventoryGrid.GetChild(InventoryGrid.GetChildCount() - 1);
			InventoryGrid.RemoveChild(extra);
			extra.QueueFree();
		}

		int index = 0;
		foreach (Node child in InventoryGrid.GetChildren())
		{
			if (child is not Control cell)
			{
				continue;
			}

			// Temporary names avoid collisions while coordinates are rewritten.
			cell.Name = $"GridCell_tmp_{index}";
			cell.CustomMinimumSize = cellMinSize;
			index += 1;
		}

		index = 0;
		foreach (Node child in InventoryGrid.GetChildren())
		{
			if (child is not Control cell)
			{
				continue;
			}

			int x = index % GridShape.X;
			int y = index / GridShape.X;
			cell.Name = $"GridCell_{x}_{y}";
			index += 1;
		}
	}

	private StyleBox GetGridCellStyle()
	{
		if (InventoryGrid.GetChildCount() > 0 && InventoryGrid.GetChild(0) is Control firstCell)
		{
			return firstCell.GetThemeStylebox("panel");
		}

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

	private static Panel CreateGridCell(int index, Vector2 cellMinSize, StyleBox cellStyle)
	{
		Panel cell = new()
		{
			Name = $"GridCell_{index}",
			CustomMinimumSize = cellMinSize,
		};

		if (cellStyle is not null)
		{
			cell.AddThemeStyleboxOverride("panel", cellStyle);
		}

		return cell;
	}
}
