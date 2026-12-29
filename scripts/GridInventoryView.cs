using Godot;

/// <summary>
/// Reusable pocket grid that builds and sizes cells for a <see cref="GridInventoryComponent"/>.
/// </summary>
/// <remarks>
/// <para>
/// Player and container screens can instance this view and bind <see cref="Inventory"/>.
/// Cell layout follows <see cref="GridInventoryComponent.GridSize"/> while an inventory is bound.
/// <see cref="GridShape"/> is the unbound editor preview size.
/// </para>
/// <para>
/// <see cref="CellSize"/> is visual only. Inventory rules stay on <see cref="GridInventoryComponent"/>.
/// </para>
/// </remarks>
[GlobalClass, Tool, Icon("res://addons/at-icons/node/grid_coarse.svg")]
public partial class GridInventoryView : GridContainer
{
	private float _cellSize = 64.0f;
	private Vector2I _gridShape = new(8, 6);
	private GridInventoryComponent _inventory;
	private bool _inventoryBound;

	/// <summary>
	/// Pixel width and height of each cell. Clamped to at least <c>0.1</c>.
	/// </summary>
	[Export]
	public float CellSize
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

	/// <summary>
	/// Preview grid size used while <see cref="Inventory"/> is unbound.
	/// Each axis is clamped to at least <c>1</c>.
	/// </summary>
	[Export]
	public Vector2I GridShape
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

	/// <summary>
	/// Backing inventory whose <see cref="GridInventoryComponent.GridSize"/> drives the cell layout.
	/// </summary>
	[Export]
	public GridInventoryComponent Inventory
	{
		get => _inventory;
		set
		{
			if (_inventory == value)
			{
				return;
			}

			UnbindInventory();
			_inventory = value;
			if (IsNodeReady())
			{
				BindInventory();
				UpdateGrid();
			}
		}
	}

	private Vector2I ResolvedGridShape => Inventory is not null ? Inventory.GridSize : GridShape;

	public override void _Ready()
	{
		BindInventory();
		UpdateGrid();
	}

	public override void _ExitTree()
	{
		UnbindInventory();
	}

	private void BindInventory()
	{
		if (_inventoryBound || Inventory is null)
		{
			return;
		}

		Inventory.SizeChanged += OnInventorySizeChanged;
		_inventoryBound = true;
	}

	private void UnbindInventory()
	{
		if (!_inventoryBound || Inventory is null)
		{
			_inventoryBound = false;
			return;
		}

		if (GodotObject.IsInstanceValid(Inventory))
		{
			Inventory.SizeChanged -= OnInventorySizeChanged;
		}

		_inventoryBound = false;
	}

	private void OnInventorySizeChanged()
	{
		UpdateGrid();
	}

	private void UpdateGrid()
	{
		Vector2I gridShape = ResolvedGridShape;
		Columns = gridShape.X;

		int targetCount = gridShape.X * gridShape.Y;
		Vector2 cellMinSize = new(CellSize, CellSize);
		StyleBox cellStyle = GetGridCellStyle();

		while (GetChildCount() < targetCount)
		{
			AddChild(CreateGridCell(GetChildCount(), cellMinSize, cellStyle));
		}

		while (GetChildCount() > targetCount)
		{
			Node extra = GetChild(GetChildCount() - 1);
			RemoveChild(extra);
			extra.QueueFree();
		}

		int index = 0;
		foreach (Node child in GetChildren())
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
		foreach (Node child in GetChildren())
		{
			if (child is not Control cell)
			{
				continue;
			}

			int x = index % gridShape.X;
			int y = index / gridShape.X;
			cell.Name = $"GridCell_{x}_{y}";
			index += 1;
		}
	}

	private StyleBox GetGridCellStyle()
	{
		if (GetChildCount() > 0 && GetChild(0) is Control firstCell)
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
