using Godot;
using Godot.Collections;
using System;

/// <summary>
/// Generates and manages a grid of <see cref="TerrainChunk"/> children.
/// </summary>
/// <remarks>
/// Chunks extend in +X and -Z from their origins. When the <see cref="Observer"/>
/// enters a new chunk cell, all active chunks are cleared and the visible ring
/// around the observer is regenerated from scratch. Chunks are created and freed
/// directly (no pool).
/// </remarks>
[GlobalClass, Tool, Icon("res://assets/TrainwreckedEntities/terrain_generator_icon.svg")]
public partial class TerrainGenerator : Node3D
{
	public enum LOD
	{
		// Represents full vertex resolution.
		Full = 0,
		// Represents half vertex resolution.
		Half = 1,
		// Represents quarter vertex resolution.
		Quarter = 2,
		// Represents eighth vertex resolution.
		Eighth = 3,
		// Represents sixteenth vertex resolution.
		Sixteenth = 4,
		// Represents a no-draw.
		Skipdraw = -1
	}

	private const string IconScenePath = "res://assets/TrainwreckedEntities/terrain_generator_sprite_3d.tscn";

	/// <summary>
	/// The observer that perceives the chunks. Chunk coordinate is derived from the
	/// observer's position.
	/// </summary>
	/// <remarks>
	/// Chunk indices are relative to this node's origin (the corner where four chunks meet).
	/// X uses <c>floor(localX / ChunkSize)</c>; Z uses <c>ceil(localZ / ChunkSize)</c>
	/// because each chunk origin is the max-Z corner of its cell.
	/// </remarks>
	[Export] public Camera3D Observer { get; set; }
	[Export] public int UpdateInterval { get; set; } = 8;
	[Export] public bool GenerateCollision { get; set; } = true;
	/// <summary>
	/// Height provider sampled when building chunk meshes and collision.
	/// </summary>
	[Export] public HeightFunctionSampler HeightFunction { get; set; }
	[Export] public Material TerrainMaterial { get; set; }
	/// <summary>
	/// Vertex resolution (quads per axis) used when building Full-LOD
	/// <see cref="HeightMapShape3D"/> collision. Independent of <see cref="FullLodResolution"/>
	/// so collision can stay cheaper than the visual mesh.
	/// </summary>
	[Export] public int FullLodCollsionResolution { get; set; }
	[Export] int FullLodResolution { get; set; }
	/// <summary>
	/// Length and width of each chunk.
	/// </summary>
	/// <remarks>
	/// Each chunk node's <see cref="Node3D.Position"/> is the corner origin of that chunk
	/// (min X, max Z). The chunk occupies <c>[Position.X, Position.X + ChunkSize]</c> on X and
	/// <c>[Position.Z - ChunkSize, Position.Z]</c> on Z. Local placement for grid
	/// indices <c>(cx, cz)</c> is <c>(cx * ChunkSize, 0, cz * ChunkSize)</c>.
	/// </remarks>
	[Export] public float ChunkSize { get; set; }
	/// <summary>
	/// LOD applied at each ring distance from the observer's chunk.
	/// </summary>
	/// <remarks>
	/// Index <c>i</c> is ring <c>i + 1</c>. <see cref="Array.Count"/> is the max draw
	/// distance in rings. Use <see cref="LOD.Skipdraw"/> to omit a ring.
	/// See <see cref="GetLodForRing"/>.
	/// </remarks>
	[Export] public Array<LOD> RingLods { get; set; } = new Array<LOD>();
	public NonNullableArray<TerrainChunk> ChunkChildren => GetChunkChildren();

	[ExportToolButton("Generate Terrain", Icon = "MeshInstance3D")]
	public Callable GenerateTerrainButton => Callable.From(() => RegenerateTerrain(force: true));

	private Vector2I _observerLastChunkCoordinate = Vector2I.Zero;
	private readonly Dictionary<Vector2I, LOD> _chunksNeeded = new();
	private readonly Dictionary<Vector2I, TerrainChunk> _chunksToRemove = new();

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
		{
			PackedScene iconScene = GD.Load<PackedScene>(IconScenePath);
			if (iconScene is not null)
			{
				AddChild(iconScene.Instantiate());
			}
		}

		_observerLastChunkCoordinate = GetChunkCoordinatesFromWorldCoordinates(GetObserverGlobalPosition());
		RegenerateTerrain(force: true);
	}

	public override void _Process(double delta)
	{
		if (Engine.IsEditorHint())
		{
			return;
		}

		if (Engine.GetProcessFrames() % (ulong)UpdateInterval == 0)
		{
			if (ObserverInNewChunk())
			{
				Debug.Log($"Entered {_observerLastChunkCoordinate}, triggering regen.");
				RegenerateTerrain();
			}
		}
	}

	/// <summary>
	/// Returns the height from <see cref="HeightFunction"/> at <paramref name="uv"/>.
	/// </summary>
	/// <param name="uv">World XZ sample position forwarded to <see cref="HeightFunctionSampler.Sample(Vector2)"/>.</param>
	/// <returns>
	/// Sampled height, or <c>0</c> when <see cref="HeightFunction"/> is unset.
	/// </returns>
	public float SampleHeightFunction(Vector2 uv)
	{
		if (HeightFunction is null)
		{
			return 0f;
		}

		return HeightFunction.Sample(uv);
	}

	/// <summary>
	/// Most important method. Triggers a streaming generation around the observer, removing out of
	/// range chunks and building new ones.
	/// </summary>
	public void RegenerateTerrain(bool force = false)
	{
		if (ChunkSize == 0f || RingLods is null || RingLods.Count == 0)
		{
			return;
		}

		_chunksNeeded.Clear();
		_chunksToRemove.Clear();

		Vector2I observerChunk = GetChunkCoordinatesFromWorldCoordinates(GetObserverGlobalPosition());
		int maxRing = RingLods.Count;

		Dictionary<Vector2I, LOD> desired = new();
		for (int dx = -maxRing; dx <= maxRing; dx++)
		{
			for (int dz = -maxRing; dz <= maxRing; dz++)
			{
				Vector2I coord = observerChunk + new Vector2I(dx, dz);
				LOD lod = GetLodForRing(GetRingFromChunkCoordinate(coord));
				if (lod != LOD.Skipdraw)
				{
					desired[coord] = lod;
				}
			}
		}

		Dictionary<Vector2I, TerrainChunk> existing = new();
		foreach (TerrainChunk chunk in ChunkChildren)
		{
			existing[chunk.ChunkCoordinate] = chunk;
		}

		foreach (var (coord, chunk) in existing)
		{
			if (force || !desired.TryGetValue(coord, out LOD want) || chunk.Lod != want)
			{
				_chunksToRemove[coord] = chunk;
			}
		}

		foreach (var (coord, want) in desired)
		{
			if (force || !existing.TryGetValue(coord, out TerrainChunk chunk) || chunk.Lod != want)
			{
				_chunksNeeded[coord] = want;
			}
		}

		foreach (var (_, chunk) in _chunksToRemove)
		{
			chunk.QueueFree();
		}

		foreach (var (coord, lod) in _chunksNeeded)
		{
			TerrainChunk newChunk = new();
			AddChild(newChunk);
			newChunk.Init(coord, lod, TerrainMaterial);
		}
	}

	private void ClearChunks()
	{
		Array<Node> children = GetChildren();
		foreach (Node child in children)
		{
			if (child is TerrainChunk)
			{
				RemoveChild(child);
				child.QueueFree();
			}
		}
	}

	/// <summary>
	/// Returns the <see cref="LOD"/> configured for the given 1-based ring distance.
	/// </summary>
	/// <param name="ring">Ring distance; <c>1</c> is the observer chunk and its neighbors.</param>
	/// <returns>
	/// The mapped LOD, or <see cref="LOD.Skipdraw"/> if <paramref name="ring"/> is
	/// out of range or missing from <see cref="RingLods"/>.
	/// </returns>
	public LOD GetLodForRing(int ring)
	{
		if (RingLods is null || ring < 1 || ring > RingLods.Count)
		{
			return LOD.Skipdraw;
		}
		return RingLods[ring - 1];
	}

	/// <summary>
	/// Returns the ring index that the chunk in <paramref name="chunkCoord"/> is in.
	/// Rings are around the observer.
	/// </summary>
	/// <param name="chunkCoord"></param>
	/// <returns>
	/// Ring distance from the observer's chunk (Chebyshev). The observer's own chunk and its
	/// neighbors are ring 1; a chunk two steps away is ring 2; and so on. Without an
	/// observer, falls back to rings around the generator origin under the +X/-Z layout.
	/// </returns>
	public int GetRingFromChunkCoordinate(Vector2I chunkCoord)
	{
		Vector2I observerChunk = GetChunkCoordinatesFromWorldCoordinates(GetObserverGlobalPosition());
		int dx = Mathf.Abs(chunkCoord.X - observerChunk.X);
		int dz = Mathf.Abs(chunkCoord.Y - observerChunk.Y);
		int distance = Mathf.Max(dx, dz);
		// Observer chunk (distance 0) shares ring 1 with immediate neighbors.
		return distance == 0 ? 1 : distance;
	}

	public int GetResolutionByLod(TerrainGenerator.LOD lod)
	{
		switch (lod)
		{
			case LOD.Full:
				return FullLodResolution;

			case LOD.Half:
				return FullLodResolution / 2;

			case LOD.Quarter:
				return FullLodResolution / 4;

			case LOD.Eighth:
				return FullLodResolution / 8;

			case LOD.Sixteenth:
				return FullLodResolution / 16;

			case LOD.Skipdraw:
				return 0;

			default:
				return 0;
		}
	}

	/// <summary>
	/// Returns the chunk grid indices for a horizontal world-space position.
	/// </summary>
	/// <param name="pos">
	/// World X in <c>X</c>, world Z in <c>Y</c>. World up is Y and is not part of this vector;
	/// the second component is Z, not vertical.
	/// </param>
	private Vector2I GetChunkCoordinatesFromWorldCoordinates(Vector2 pos)
	{
		return GetChunkCoordinatesFromWorldCoordinates(new Vector3(pos.X, 0f, pos.Y));
	}

	/// <summary>
	/// Returns the chunk grid indices for a world-space position.
	/// </summary>
	/// <remarks>
	/// Converts <paramref name="pos"/> into this node's local space, then uses
	/// <c>floor(localX / ChunkSize)</c> and <c>ceil(localZ / ChunkSize)</c>
	/// (chunk origin is the max-Z corner). Local Y (up) is ignored.
	/// </remarks>
	private Vector2I GetChunkCoordinatesFromWorldCoordinates(Vector3 pos)
	{
		if (ChunkSize == 0f)
		{
			return Vector2I.Zero;
		}

		Vector3 local = ToLocal(pos);
		int cx = Mathf.FloorToInt(local.X / ChunkSize);
		int cz = Mathf.CeilToInt(local.Z / ChunkSize);
		return new Vector2I(cx, cz);
	}

	private Vector3 GetObserverGlobalPosition()
	{
		return Observer == null ? GlobalPosition : Observer.GlobalPosition;
	}

	private NonNullableArray<TerrainChunk> GetChunkChildren()
	{
		Array<TerrainChunk> ret = new();
		foreach (var child in GetChildren())
		{
			if (child is TerrainChunk)
			{
				ret.Add(child as TerrainChunk);
			}
		}

		return new(ret);
	}

	// Returns true if the observer's current chunk does not match the observer
	// chunk from last frame.
	private bool ObserverInNewChunk()
	{
		Vector2I currentObserverChunkCoordinate = GetChunkCoordinatesFromWorldCoordinates(GetObserverGlobalPosition());
		bool isInNewChunk = _observerLastChunkCoordinate != currentObserverChunkCoordinate;
		_observerLastChunkCoordinate = currentObserverChunkCoordinate;
		return isInNewChunk;
	}

}
