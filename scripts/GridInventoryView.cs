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
	private StyleBoxFlat _cellNormalStyle;
	private ItemWidget _draggedWidget;
	private Vector2I _draggedWidgetItemSize;
	private Vector2 _draggedWidgetGrabOffset;
    private StyleBoxFlat _cellHoverStyle;

    private Vector2I ResolvedGridShape => Inventory is not null ? Inventory.GridSize : GridShape;

	public bool DraggingWidget => _draggedWidget is not null;

	/// <summary>
	/// Preview grid size used while <see cref="Inventory"/> is unbound.
	/// Each axis is clamped to at least <c>1</c>.
	/// </summary>
	[Export] public Vector2I GridShape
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
	[Export] public GridInventoryComponent Inventory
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

    [ExportCategory("Cell Properties")]
	[Export] public float DefaultCellSize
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

	[Export] public StyleBoxFlat CellNormalStyle
	{
		get => _cellNormalStyle;
		set
		{
			if (_cellNormalStyle == value)
			{
				return;
			}

			_cellNormalStyle = value;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

	[Export] public StyleBoxFlat CellHoverStyle
	{
		get => _cellHoverStyle;
		set
		{
			if (_cellHoverStyle == value)
			{
				return;
			}

			_cellHoverStyle = value;
			if (IsNodeReady())
			{
				UpdateGrid();
			}
		}
	}

	// New widgets are initialized with these.
	[ExportCategory("Widget Properties")]
	[Export] public StyleBoxFlat WidgetNormalStyle { get; private set; }
	[Export] public StyleBoxFlat WidgetHoverStyle { get; private set; }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb)
		{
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
		
		// Update cell styles based on widget footprint.
		if (_draggedWidget is not null)
		{
			Vector2 localMousePos = GetLocalMousePosition();
			_draggedWidget.Position = localMousePos - _draggedWidgetGrabOffset;
			Rect2I footprint = GetClosestFootprintRect(_draggedWidget);
			Vector2I gridShape = ResolvedGridShape;

			// Wipe all cells to normal style.
			for (int y = 0; y < gridShape.Y; y++)
			{
				for (int x = 0; x < gridShape.X; x++)
				{
					Vector2I cell = new(x, y);
					if (IsCellUnderOtherWidget(cell))
					{
						continue;
					}

					PaintCell(cell, CellNormalStyle);
				}
			}

			// Paint all cells that are in the footprint.
			int xStart = Mathf.Max(footprint.Position.X, 0);
			int yStart = Mathf.Max(footprint.Position.Y, 0);
			int xEnd = Mathf.Min(footprint.End.X, gridShape.X);
			int yEnd = Mathf.Min(footprint.End.Y, gridShape.Y);
			for (int y = yStart; y < yEnd; y++)
			{
				for (int x = xStart; x < xEnd; x++)
				{
					Vector2I cell = new(x, y);
					if (IsCellUnderOtherWidget(cell))
					{
						continue;
					}

					PaintCell(cell, CellHoverStyle);
				}
			}
		}
    }

	public override void _ExitTree()
	{
		DisconnectInventorySignals();
	}

	// Aborts the current drag without moving the item.
	// Snaps widgets back to their inventory positions.
	public void CancelDrag()
	{
		if (_draggedWidget is null)
		{
			return;
		}

		if (GodotObject.IsInstanceValid(_draggedWidget))
		{
			_draggedWidget.ZIndex = 0;
		}

		_draggedWidget = null;
		_draggedWidgetGrabOffset = default;
		_draggedWidgetItemSize = default;
		UpdateGrid();
	}

	// TODO: Change ItemWidget mouse input to enable
	// toggle dragging from calling this and CancelDrag().
	private void StartDrag(ItemWidget widget)
	{
		ArgumentNullException.ThrowIfNull(widget);
		if (_draggedWidget != null)
		{
			return;
		}

		_draggedWidget = widget;
		_draggedWidgetGrabOffset = GetMouseOffsetFromWidgetOrigin(widget);
		_draggedWidgetItemSize = widget.BoundItem.Definition.Size;

		// Bring dragged widget to front.
		_draggedWidget.ZIndex = 1;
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

		while (_cellGrid.GetChildCount() < targetCount)
		{
			_cellGrid.AddChild(CreateGridCell(_cellGrid.GetChildCount(), cellMinSize, CellNormalStyle));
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
			if (CellNormalStyle is null)
			{
				cell.RemoveThemeStyleboxOverride("panel");
			}
			else
			{
				cell.AddThemeStyleboxOverride("panel", CellNormalStyle);
			}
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
				newWidget.Initialize(
                    inventorySnapshot[i],
                    inventoryPositionsSnapshot[i],
                    inventoryRotationsSnapshot[i],
                    WidgetNormalStyle,
                    WidgetHoverStyle);
				newWidget.DragStarted += _on_widget_drag_started;
				newWidget.DragStopped += _on_widget_drag_stopped;
			}
		}
	}

	// Returns the cell coordinate closest to {localPos}.
	// (0, 0) is the top left corner.
	// {localPos} is a point in this node's local space.
	// Returns (-1, -1) if {localPos} is outside the grid.
	private Vector2I GetCell(Vector2 localPos)
	{
		EnsureCellGrid();

		Vector2I gridShape = ResolvedGridShape;
		float hSeparation = _cellGrid.GetThemeConstant("h_separation");
		float vSeparation = _cellGrid.GetThemeConstant("v_separation");
		float pitchX = DefaultCellSize + hSeparation;
		float pitchY = DefaultCellSize + vSeparation;
		Vector2 gridLocalPos = localPos - _cellGrid.Position;
		float gridWidth = gridShape.X * DefaultCellSize + (gridShape.X - 1) * hSeparation;
		float gridHeight = gridShape.Y * DefaultCellSize + (gridShape.Y - 1) * vSeparation;

		if (gridLocalPos.X < 0.0f || gridLocalPos.Y < 0.0f || gridLocalPos.X >= gridWidth || gridLocalPos.Y >= gridHeight)
		{
			return new Vector2I(-1, -1);
		}

		int x = Mathf.RoundToInt((gridLocalPos.X - DefaultCellSize * 0.5f) / pitchX);
		int y = Mathf.RoundToInt((gridLocalPos.Y - DefaultCellSize * 0.5f) / pitchY);
		return new Vector2I(
			Mathf.Clamp(x, 0, gridShape.X - 1),
			Mathf.Clamp(y, 0, gridShape.Y - 1));
	}

	// Returns the Rect2I of the same size as {widget} that most
	// closely aligns with the non-discrete rect of the widget panel
	// itself. When the widget is out of bounds, the returned Rect2I
	// will also be out of bounds, but snapped to the same inventory
	// view grid. 
	private Rect2I GetClosestFootprintRect(ItemWidget widget)
	{
		ArgumentNullException.ThrowIfNull(widget);
		EnsureCellGrid();

		float hSeparation = _cellGrid.GetThemeConstant("h_separation");
		float vSeparation = _cellGrid.GetThemeConstant("v_separation");
		float pitchX = DefaultCellSize + hSeparation;
		float pitchY = DefaultCellSize + vSeparation;
		Vector2 gridLocalPos = widget.Position - _cellGrid.Position;

		int x = Mathf.RoundToInt(gridLocalPos.X / pitchX);
		int y = Mathf.RoundToInt(gridLocalPos.Y / pitchY);
		int width = Mathf.Max(1, Mathf.RoundToInt((widget.Size.X + hSeparation) / pitchX));
		int height = Mathf.Max(1, Mathf.RoundToInt((widget.Size.Y + vSeparation) / pitchY));
		return new Rect2I(new Vector2I(x, y), new Vector2I(width, height));
	}

	// Returns all Panels enclosed by {rect}. For a rect that goes
	// out of bounds, returns only the panels that are in bounds in the rect.
	private Array<Panel> GetCellPanelsInRect(Rect2I rect)
	{
		EnsureCellGrid();

		Array<Panel> panels = new();
		Vector2I gridShape = ResolvedGridShape;
		int xStart = Mathf.Max(rect.Position.X, 0);
		int yStart = Mathf.Max(rect.Position.Y, 0);
		int xEnd = Mathf.Min(rect.End.X, gridShape.X);
		int yEnd = Mathf.Min(rect.End.Y, gridShape.Y);

		for (int y = yStart; y < yEnd; y++)
		{
			for (int x = xStart; x < xEnd; x++)
			{
				Panel cell = _cellGrid.GetNodeOrNull<Panel>($"GridCell_{x}_{y}");
				if (cell is null)
				{
					throw new InvalidOperationException();
				}

				panels.Add(cell);
			}
		}

		return panels;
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

	private static Panel CreateGridCell(int index, Vector2 cellMinSize, StyleBox cellNormalStyle)
	{
		Panel cell = new()
		{
			Name = $"GridCell_{index}",
			CustomMinimumSize = cellMinSize,
		};

		if (cellNormalStyle is not null)
		{
			cell.AddThemeStyleboxOverride("panel", cellNormalStyle);
		}

		return cell;
	}

	// Returns the mouse's offset from {widget}'s origin as a Vector2.
	// The result is in {widget}'s local space: (0, 0) is the widget's top-left.
	private static Vector2 GetMouseOffsetFromWidgetOrigin(ItemWidget widget)
	{
		ArgumentNullException.ThrowIfNull(widget);
		return widget.GetLocalMousePosition();
	}

	// Sets the style on each cell panel enclosed by {enclosingRect}
	// to {style}.
	private void PaintCells(Rect2I enclosingRect, StyleBoxFlat style)
	{
		if (style is null)
		{
			foreach (Panel cell in GetCellPanelsInRect(enclosingRect))
			{
				cell.RemoveThemeStyleboxOverride("panel");
			}
			return;
		}

		foreach (Panel cell in GetCellPanelsInRect(enclosingRect))
		{
			cell.AddThemeStyleboxOverride("panel", style);
		}
	}

	// Returns true if {cell} is occupied by a widget other than the one being dragged.
	private bool IsCellUnderOtherWidget(Vector2I cell)
	{
		if (Inventory is null)
		{
			return false;
		}

		InventoryItem occupant = Inventory.ItemAt(cell);
		return occupant is not null && occupant != _draggedWidget.BoundItem;
	}

	private void PaintCell(Vector2I cell, StyleBoxFlat style)
	{
		EnsureCellGrid();

		Vector2I gridShape = ResolvedGridShape;
		if (cell.X < 0 || cell.Y < 0 || cell.X >= gridShape.X || cell.Y >= gridShape.Y)
		{
			throw new ArgumentOutOfRangeException(nameof(cell));
		}

		Panel panel = _cellGrid.GetNodeOrNull<Panel>($"GridCell_{cell.X}_{cell.Y}");
		if (panel is null)
		{
			throw new InvalidOperationException();
		}

		if (style is null)
		{
			panel.RemoveThemeStyleboxOverride("panel");
			return;
		}

		panel.AddThemeStyleboxOverride("panel", style);
	}

	private void _on_inventory_size_changed()
	{
		UpdateGrid();
	}

	private void _on_inventory_contents_changed()
	{
		UpdateGrid();
	}

	private void _on_widget_drag_started(ItemWidget widget)
	{
		Debug.Log("drag started: " + widget);
		StartDrag(widget);
	}

	private void _on_widget_drag_stopped(ItemWidget widget)
	{
		Debug.Log("drag stopped: " + widget);
		if (_draggedWidget == widget)
		{
			Inventory.TryMove(
                widget.BoundItem,
                GetClosestFootprintRect(widget).Position,
                false);

			CancelDrag();
		}
	}
}
