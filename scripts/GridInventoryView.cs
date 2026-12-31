using System;
using Godot;
using Godot.Collections;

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
/// Slot panels are children of an inner <see cref="GridContainer"/>. Other children of this
/// <see cref="Control"/>, such as item widgets, are not part of that cell layout.
/// </para>
/// <para>
/// <see cref="DefaultCellSize"/> is visual only. Inventory rules stay on <see cref="GridInventoryComponent"/>.
/// </para>
/// </remarks>
[GlobalClass, Tool]
public partial class GridInventoryView : Control
{
	private float _defaultCellSize = 64.0f;
	private Vector2I _gridShape = new(8, 6);
	private GridInventoryComponent _inventory;
	private GridContainer _cellGrid;
    private static readonly StyleBoxFlat _cellDefaultStyle = new()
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
    private Color _cellNormalColor = new (0.16f, 0.17f, 0.18f, 1);
    private Color _cellHoverColor = new(0.333f, 0.349f, 0.369f, 1);
    private Color _cellPlaceAllowedColor = new(0.0f, 0.349f, 0.0f);
    private Color _cellPlaceDisallowedColor = new(0.333f, 0.0f, 0.0f);
    private Vector2I ResolvedGridShape => Inventory is not null ? Inventory.GridSize : GridShape;

	/// <summary>
	/// Pixel width and height of each cell. Clamped to at least <c>0.1</c>.
	/// </summary>
	[Export]
	public float DefaultCellSize
	{
		get => _defaultCellSize;
		set
		{
			float clamped = Mathf.Max(0.1f, value);
			if (_defaultCellSize == clamped)
			{
				return;
			}

			_defaultCellSize = clamped;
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

			if (IsNodeReady())
			{
				DisconnectInventorySignals();
			}

			_inventory = value;
			if (IsNodeReady())
			{
				ConnectInventorySignals();
				UpdateGrid();
			}
		}
	}

	[Export]
	public Color CellNormalColor
	{
		get => _cellNormalColor;
		set
		{
			if (_cellNormalColor == value)
			{
				return;
			}

			_cellNormalColor = value;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

	[Export]
	public Color CellHoverColor
	{
		get => _cellHoverColor;
		set
		{
			if (_cellHoverColor == value)
			{
				return;
			}

			_cellHoverColor = value;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

	[Export]
	public Color CellPlaceAllowedColor
	{
		get => _cellPlaceAllowedColor;
		set
		{
			if (_cellPlaceAllowedColor == value)
			{
				return;
			}

			_cellPlaceAllowedColor = value;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

	[Export]
	public Color CellPlaceDisallowedColor
	{
		get => _cellPlaceDisallowedColor;
		set
		{
			if (_cellPlaceDisallowedColor == value)
			{
				return;
			}

			_cellPlaceDisallowedColor = value;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb)
		{
			Debug.Log("Foo");
		}
    }


	public override void _Ready()
	{
		EnsureCellGrid();
		ConnectInventorySignals();
		UpdateGrid();
	}

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
		{
			return;
		}
		
    }

	public override void _ExitTree()
	{
		DisconnectInventorySignals();
	}

	private void ConnectInventorySignals()
	{
		if (Inventory is null || !GodotObject.IsInstanceValid(Inventory))
		{
			return;
		}

		Inventory.SizeChanged += _on_inventory_size_changed;
		Inventory.PropertyChanged += _on_inventory_contents_changed;
	}

	private void DisconnectInventorySignals()
	{
		if (Inventory is null || !GodotObject.IsInstanceValid(Inventory))
		{
			return;
		}

		Inventory.SizeChanged -= _on_inventory_size_changed;
		Inventory.PropertyChanged -= _on_inventory_contents_changed;
	}

	/// <summary>
	/// Ensures <see cref="_cellGrid"/> is a live <see cref="GridContainer"/> named <c>CellGrid</c>.
	/// </summary>
	/// <remarks>
	/// Reuses the cached node when it is still valid. Otherwise looks up an existing
	/// <c>CellGrid</c> child, or creates one and adds it. Slot panels are children of
	/// this grid; item widgets are siblings of it on this view.
	/// </remarks>
	private void EnsureCellGrid()
	{
		if (_cellGrid is not null && GodotObject.IsInstanceValid(_cellGrid))
		{
			return;
		}

		_cellGrid = GetNodeOrNull<GridContainer>("CellGrid");
		if (_cellGrid is not null)
		{
			return;
		}

		_cellGrid = new GridContainer
		{
			Name = "CellGrid",
		};
		AddChild(_cellGrid);
	}

	private void UpdateGrid()
	{
		EnsureCellGrid();

		Vector2I gridShape = ResolvedGridShape;
		_cellGrid.Columns = gridShape.X;

		int targetCount = gridShape.X * gridShape.Y;
		Vector2 cellMinSize = new(DefaultCellSize, DefaultCellSize);
		StyleBox cellStyle = _cellDefaultStyle;

		while (_cellGrid.GetChildCount() < targetCount)
		{
			_cellGrid.AddChild(CreateGridCell(_cellGrid.GetChildCount(), cellMinSize, cellStyle));
		}

		while (_cellGrid.GetChildCount() > targetCount)
		{
			Node extra = _cellGrid.GetChild(_cellGrid.GetChildCount() - 1);
			_cellGrid.RemoveChild(extra);
			extra.QueueFree();
		}

		int index = 0;
		foreach (Node child in _cellGrid.GetChildren())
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
		foreach (Node child in _cellGrid.GetChildren())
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

		CustomMinimumSize = _cellGrid.GetCombinedMinimumSize();

		if (Inventory is not null)
		{
			// Clear exisiting widgets first.
			Array<ItemWidget> widgetChildren = GetChildrenOfType<ItemWidget>();
			foreach (var item in widgetChildren)
			{
				RemoveChild(item);
				item.QueueFree();
			}

			NonNullableArray<InventoryItem> inventorySnapshot = Inventory.GetItemsSnapshot();
			Array<Vector2I> inventoryPositionsSnapshot = Inventory.GetItemPositionsSnapshot();
			Array<bool> inventoryRotationsSnapshot = Inventory.GetItemRotationsSnapshot();
			for (int i = 0; i < inventorySnapshot.Count; i++)
			{
				ItemWidget newWidget = new();
				AddChild(newWidget);
				newWidget.Initialize(inventorySnapshot[i], inventoryPositionsSnapshot[i], inventoryRotationsSnapshot[i]);
			}
		}
	}

	// Returns the cell coordinate closest to {localPos}.
	// (0, 0) is the top left corner.
	// {localPos} is a point in this node's local space.
	private Vector2I GetClosestCell(Vector2 localPos)
	{
		EnsureCellGrid();

		Vector2I gridShape = ResolvedGridShape;
		float hSeparation = _cellGrid.GetThemeConstant("h_separation");
		float vSeparation = _cellGrid.GetThemeConstant("v_separation");
		float pitchX = DefaultCellSize + hSeparation;
		float pitchY = DefaultCellSize + vSeparation;
		Vector2 gridLocalPos = localPos - _cellGrid.Position;

		int x = Mathf.RoundToInt((gridLocalPos.X - DefaultCellSize * 0.5f) / pitchX);
		int y = Mathf.RoundToInt((gridLocalPos.Y - DefaultCellSize * 0.5f) / pitchY);
		return new Vector2I(
			Mathf.Clamp(x, 0, gridShape.X - 1),
			Mathf.Clamp(y, 0, gridShape.Y - 1));
	}

	// Returns the cell with the coordinate {cellPos}.
	private Panel GetCell(Vector2I cellPos)
	{
		EnsureCellGrid();

		Vector2I gridShape = ResolvedGridShape;
		if (cellPos.X < 0 || cellPos.Y < 0 || cellPos.X >= gridShape.X || cellPos.Y >= gridShape.Y)
		{
			throw new ArgumentOutOfRangeException(nameof(cellPos));
		}

		Panel cell = _cellGrid.GetNodeOrNull<Panel>($"GridCell_{cellPos.X}_{cellPos.Y}");
		if (cell is null)
		{
			throw new InvalidOperationException();
		}

		return cell;
	}

	// Returns all direct children matching type T.
	private Array<T> GetChildrenOfType<[MustBeVariant] T>() where T : Node
	{
		Array<T> matches = new();
		foreach (Node child in GetChildren())
		{
			if (child is T match)
			{
				matches.Add(match);
			}
		}

		return matches;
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
			cell.AddThemeStyleboxOverride("panel", (StyleBox)cellStyle.Duplicate());
		}

		return cell;
	}

	private void _on_inventory_size_changed()
	{
		UpdateGrid();
	}

	private void _on_inventory_contents_changed()
	{
		UpdateGrid();
	}
}
