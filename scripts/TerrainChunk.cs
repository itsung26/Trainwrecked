using Godot;
using System;

/// <summary>
/// Represents a chunk of terrain, containing its displaced mesh and, for Full LOD, its
/// heightmap collision.
/// </summary>
/// <remarks>
/// The parent node must be a <see cref="TerrainGenerator"/>. Ring, resolution, size and
/// height sampling are all delegated to it, so accessing those members without that parent
/// throws. The LOD is fixed at <see cref="Init"/> time and never changes afterward; to change
/// it, replace the chunk.
/// <para>
/// The chunk node's origin is the corner of the chunk. Geometry extends along
/// +X and -Z from that origin (local space occupies <c>[0, size]</c> on X and
/// <c>[-size, 0]</c> on Z).
/// </para>
/// </remarks>
[Tool]
[Icon("res://assets/TrainwreckedEntities/terrain_chunk_icon.svg")]
public partial class TerrainChunk : Node3D
{
	/// <summary>
	/// Path to the editor-only sprite scene used by <see cref="AddEditorIcon"/>.
	/// </summary>
	private const string IconScenePath = "res://assets/TrainwreckedEntities/terrain_chunk_sprite_3d.tscn";
	/// <summary>
	/// The <see cref="TerrainGenerator"/> that owns this chunk (its parent node).
	/// </summary>
	/// <remarks>
	/// Throws <see cref="InvalidCastException"/> if the parent is not a
	/// <see cref="TerrainGenerator"/>, and is <see langword="null"/> when unparented
	/// (callers will then hit a <see cref="NullReferenceException"/>).
	/// </remarks>
	private TerrainGenerator GeneratorParent => (TerrainGenerator)GetParent();
	/// <summary>
	/// The grid coordinate of this chunk. Set via <see cref="Init"/> when spawned.
	/// </summary>
	public Vector2I ChunkCoordinate { get; private set; }
	/// <summary>
	/// The ring the chunk is in relative to the observer.
	/// See <see cref="TerrainGenerator.GetRingFromChunkCoordinate"/>.
	/// </summary>
	/// <remarks>
	/// Computed live from the observer's current position, so it can change after the chunk is
	/// built. To detect an out-of-date chunk, compare <see cref="Lod"/> with
	/// <see cref="TerrainGenerator.GetLodForRing"/> called with this ring.
	/// </remarks>
	public int Ring => GeneratorParent.GetRingFromChunkCoordinate(ChunkCoordinate);
	/// <summary>
	/// The level of detail this chunk's geometry was built with.
	/// </summary>
	/// <remarks>
	/// Assigned once in <see cref="Init"/> and not updated when the observer moves, so it can
	/// differ from the LOD the chunk's current <see cref="Ring"/> maps to. Defaults to
	/// <see cref="TerrainGenerator.LOD.Skipdraw"/> before initialization.
	/// </remarks>
	public TerrainGenerator.LOD Lod { get; private set; } = TerrainGenerator.LOD.Skipdraw;
	/// <summary>
	/// Quads per axis of the visual mesh for the current <see cref="Lod"/>.
	/// </summary>
	private int Resolution => GeneratorParent.GetResolutionByLod(Lod);
	/// <summary>
	/// Edge length of the chunk in world units, taken from <see cref="TerrainGenerator.ChunkSize"/>.
	/// </summary>
	private float Size => GeneratorParent.ChunkSize;
	/// <summary>
	/// Whether <see cref="Init"/> has already run. Guards against reinitialization.
	/// </summary>
	private bool _hasBeenInitialized;

	/// <summary>
	/// Does nothing at runtime. In the editor, guards against logic running when the chunk
	/// scene is opened on its own without a parent.
	/// </summary>
	public override void _Ready()
	{
		// Prevent logic running when it is in tool in its own scene.
		if (Engine.IsEditorHint())
		{
			if (GetParent() is null)
			{
				return;
			}
		}
	}

	/// <summary>
	/// Assigns grid identity and LOD, places this chunk at the corresponding corner origin, and
	/// builds its geometry.
	/// Must be called after the chunk is added to a <see cref="TerrainGenerator"/> in the scene tree.
	/// </summary>
	/// <remarks>
	/// One-time initialization: a chunk cannot be reassigned to a different coordinate or LOD.
	/// Geometry is built by the private <see cref="Generate"/>, which this method calls.
	/// </remarks>
	/// <param name="chunkCoordinate">
	/// Grid coordinate <c>(cx, cz)</c>. The chunk is positioned at
	/// <c>(cx * ChunkSize, 0, cz * ChunkSize)</c>. If
	/// <see cref="TerrainGenerator.ChunkSize"/> is <c>0</c>, the chunk is placed at the origin and
	/// its mesh is empty, because a non-positive size produces no geometry.
	/// </param>
	/// <param name="lod">
	/// Level of detail to build with. <see cref="TerrainGenerator.LOD.Skipdraw"/> produces an
	/// empty chunk.
	/// </param>
	/// <param name="material">
	/// Optional material applied to the chunk mesh as <see cref="GeometryInstance3D.MaterialOverride"/>.
	/// When non-null, must be a <see cref="StandardMaterial3D"/>, <see cref="ShaderMaterial"/>, or
	/// <see cref="OrmMaterial3D"/>.
	/// </param>
	/// <exception cref="InvalidOperationException">
	/// Thrown if this chunk has already been initialized, or is not inside the scene tree.
	/// </exception>
	/// <exception cref="ArgumentException">
	/// Thrown when <paramref name="material"/> is set but is not a mesh-compatible 3D material.
	/// </exception>
	public void Init(Vector2I chunkCoordinate, TerrainGenerator.LOD lod, Material material = null)
	{
		if (_hasBeenInitialized)
		{
			throw new InvalidOperationException(
				$"{nameof(TerrainChunk)} at {ChunkCoordinate} was already initialized; {nameof(Init)} can only be called once.");
		}

		if (!IsInsideTree())
		{
			throw new InvalidOperationException("Must be inside tree to be initialized.");
		}

		if (material is not null && material is not (StandardMaterial3D or ShaderMaterial or OrmMaterial3D))
		{
			throw new ArgumentException("Material must be a type a 3D mesh can accept.", nameof(material));
		}

		_hasBeenInitialized = true;

		ChunkCoordinate = chunkCoordinate;
		Lod = lod;

		Position = new Vector3(
			chunkCoordinate.X * GeneratorParent.ChunkSize,
			0f,
			chunkCoordinate.Y * GeneratorParent.ChunkSize);

		Generate();

		if (material is not null)
		{
			foreach (Node child in GetChildren())
			{
				if (child is MeshInstance3D meshInstance)
				{
					meshInstance.MaterialOverride = material;
					break;
				}
			}
		}
	}

	/// <summary>
	/// Builds this chunk's contents: queues all existing children for freeing, then creates a
	/// displaced <see cref="MeshInstance3D"/> and, when enabled, a <see cref="StaticBody3D"/> with
	/// heightmap collision.
	/// </summary>
	/// <remarks>
	/// Called by <see cref="Init"/>. Children are freed with <c>QueueFree</c>, so they remain in the
	/// tree until the end of the frame.
	/// Produces nothing when the chunk's <see cref="Lod"/> is
	/// <see cref="TerrainGenerator.LOD.Skipdraw"/> or <see cref="Resolution"/> is not positive.
	/// Collision is only built when <see cref="TerrainGenerator.GenerateCollision"/> is set and
	/// the LOD is <see cref="TerrainGenerator.LOD.Full"/>. In the editor, an icon marking the
	/// chunk center is also added.
	/// </remarks>
	private void Generate()
	{
		// Wipe away children first.
		Godot.Collections.Array<Node> children = GetChildren();
		foreach (Node child in children)
		{
			child?.QueueFree();
		}

		if (Lod == TerrainGenerator.LOD.Skipdraw || Resolution <= 0)
		{
			return;
		}

		// Add an icon in the editor to show chunk centers.
		if (Engine.IsEditorHint())
		{
			AddEditorIcon();
		}

		MeshInstance3D meshInstance = new MeshInstance3D();
		AddChild(meshInstance);
		// Displaced mesh is already corner-origin in [0, Size] on X and [-Size, 0] on Z.
		meshInstance.Mesh = BuildDisplacedMesh();
		meshInstance.Position = Vector3.Zero;

		HeightMapShape3D heightMapShape = null;
		if (GeneratorParent.GenerateCollision)
		{
			heightMapShape = BuildDisplacedMeshCollisionShape();
		}

		// heightMapShape is null if collisions are disabled or skipdraw LOD is in effect.
		if (heightMapShape is not null)
		{
			StaticBody3D staticBody = new StaticBody3D();
			AddChild(staticBody);

			CollisionShape3D collisionShape = new CollisionShape3D();
			staticBody.AddChild(collisionShape);
			collisionShape.Shape = heightMapShape;
			// HeightMapShape3D is centered with 1-unit spacing; align to chunk +X/-Z extent.
			int collisionResolution = GeneratorParent.FullLodCollsionResolution;
			collisionShape.Position = new Vector3(Size / 2f, 0f, -Size / 2f);
			float cellSize = Size / collisionResolution;
			collisionShape.Scale = new Vector3(cellSize, 1f, cellSize);
		}

	}

	/// <summary>
	/// Builds a displaced plane by sampling the parent's height function on a grid of
	/// <see cref="Resolution"/> quads per axis (determined by <see cref="Lod"/>) across
	/// <see cref="Size"/> world units.
	/// </summary>
	/// <returns>
	/// The mesh, or an empty <see cref="ArrayMesh"/> if the resolution or size is not positive.
	/// </returns>
	/// <remarks>
	/// Vertices occupy local <c>[0, Size]</c> on X and <c>[-Size, 0]</c> on Z (corner origin).
	/// Normals are derived from the finished height grid via central differences.
	/// </remarks>
	private ArrayMesh BuildDisplacedMesh()
	{
		int resolution = Resolution;
		float size = Size;

		if (resolution <= 0 || size <= 0f)
		{
			return new ArrayMesh();
		}

		int vertsPerSide = resolution + 1;
		int vertCount = vertsPerSide * vertsPerSide;
		Vector3[] vertices = new Vector3[vertCount];
		Vector3[] normals = new Vector3[vertCount];
		Vector2[] uvs = new Vector2[vertCount];

		float invRes = 1f / resolution;

		for (int zi = 0; zi < vertsPerSide; zi++)
		{
			for (int xi = 0; xi < vertsPerSide; xi++)
			{
				float u = xi * invRes;
				float v = zi * invRes;
				float x = u * size;
				float z = -v * size;

				Vector3 world = ToGlobal(new Vector3(x, 0f, z));
				float height = GeneratorParent.SampleHeightFunction(new Vector2(world.X, world.Z));

				int i = zi * vertsPerSide + xi;
				vertices[i] = new Vector3(x, height, z);
				uvs[i] = new Vector2(u, v);
			}
		}

		ComputeGridNormals(vertices, normals, vertsPerSide);

		int[] indices = new int[resolution * resolution * 6];
		int idx = 0;
		for (int zi = 0; zi < resolution; zi++)
		{
			for (int xi = 0; xi < resolution; xi++)
			{
				int i0 = zi * vertsPerSide + xi;
				int i1 = i0 + 1;
				int i2 = i0 + vertsPerSide;
				int i3 = i2 + 1;

				indices[idx++] = i0;
				indices[idx++] = i2;
				indices[idx++] = i1;
				indices[idx++] = i1;
				indices[idx++] = i2;
				indices[idx++] = i3;
			}
		}

		Godot.Collections.Array arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices;
		arrays[(int)Mesh.ArrayType.Normal] = normals;
		arrays[(int)Mesh.ArrayType.TexUV] = uvs;
		arrays[(int)Mesh.ArrayType.Index] = indices;

		ArrayMesh mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		return mesh;
	}

	/// <summary>
	/// Fills <paramref name="normals"/> from the regular height grid in <paramref name="vertices"/>.
	/// Uses central differences where possible and one-sided differences on borders.
	/// </summary>
	/// <param name="vertices">
	/// Row-major height-grid positions, length <c>vertsPerSide * vertsPerSide</c>. Grid +zi
	/// advances toward world -Z.
	/// </param>
	/// <param name="normals">
	/// Output buffer of the same length; each entry is a unit normal, or <see cref="Vector3.Up"/>
	/// when the cross product is degenerate.
	/// </param>
	/// <param name="vertsPerSide">Number of vertices along each grid axis.</param>
	private static void ComputeGridNormals(Vector3[] vertices, Vector3[] normals, int vertsPerSide)
	{
		for (int zi = 0; zi < vertsPerSide; zi++)
		{
			for (int xi = 0; xi < vertsPerSide; xi++)
			{
				int row = zi * vertsPerSide;
				Vector3 left = vertices[row + Math.Max(xi - 1, 0)];
				Vector3 right = vertices[row + Math.Min(xi + 1, vertsPerSide - 1)];
				// Grid +zi goes toward world -Z; world +Z neighbor is smaller zi.
				Vector3 towardNegZ = vertices[Math.Min(zi + 1, vertsPerSide - 1) * vertsPerSide + xi];
				Vector3 towardPosZ = vertices[Math.Max(zi - 1, 0) * vertsPerSide + xi];

				Vector3 tangentX = right - left;
				Vector3 tangentZ = towardPosZ - towardNegZ;
				Vector3 normal = tangentZ.Cross(tangentX);
				normals[row + xi] = normal.LengthSquared() > 1e-12f ? normal.Normalized() : Vector3.Up;
			}
		}
	}

	/// <summary>
	/// Generates a <see cref="HeightMapShape3D"/> for collision using the parent's height function.
	/// Only generates for the <see cref="TerrainGenerator.LOD.Full"/> LOD; lower LODs return
	/// <see langword="null"/>.
	/// </summary>
	/// <remarks>
	/// Uses <see cref="TerrainGenerator.FullLodCollsionResolution"/> (not visual mesh resolution).
	/// The shape is centered with 1-unit vertex spacing; place the <see cref="CollisionShape3D"/> at
	/// <c>(Size / 2, 0, -Size / 2)</c> and scale XZ by
	/// <c>Size / FullLodCollsionResolution</c>.
	/// </remarks>
	/// <returns>
	/// The height map shape, or <see langword="null"/> if the LOD is not Full or the
	/// collision resolution or <see cref="Size"/> is not positive.
	/// </returns>
	private HeightMapShape3D BuildDisplacedMeshCollisionShape()
	{
		if (Lod != TerrainGenerator.LOD.Full)
		{
			return null;
		}

		int resolution = GeneratorParent.FullLodCollsionResolution;
		float size = Size;
		if (resolution <= 0 || size <= 0f)
		{
			return null;
		}

		int vertsPerSide = resolution + 1;
		float invRes = 1f / resolution;
		float[] heights = new float[vertsPerSide * vertsPerSide];

		// HeightMapShape3D depth increases in +Z. With a CollisionShape centered at
		// (size/2, 0, -size/2), zi=0 maps to world z=-size and zi=max to z=0.
		for (int zi = 0; zi < vertsPerSide; zi++)
		{
			for (int xi = 0; xi < vertsPerSide; xi++)
			{
				float u = xi * invRes;
				float v = zi * invRes;
				float x = u * size;
				float z = -size + v * size;

				Vector3 world = ToGlobal(new Vector3(x, 0f, z));
				float height = GeneratorParent.SampleHeightFunction(new Vector2(world.X, world.Z));

				heights[zi * vertsPerSide + xi] = height;
			}
		}

		HeightMapShape3D shape = new HeightMapShape3D();
		shape.MapWidth = vertsPerSide;
		shape.MapDepth = vertsPerSide;
		shape.MapData = heights;
		return shape;
	}

	/// <summary>
	/// Adds the editor-only sprite marking this chunk's center, placed at the XZ position from
	/// <see cref="GetCenter"/> and world height <c>0</c>. Does nothing if the icon scene fails
	/// to load.
	/// </summary>
	private void AddEditorIcon()
	{
		PackedScene iconScene = GD.Load<PackedScene>(IconScenePath);
		if (iconScene is not null)
		{
			Node icon = iconScene.Instantiate();
			AddChild(icon);
			if (icon is Node3D icon3D)
			{
				Vector2 center = GetCenter();
				icon3D.GlobalPosition = new Vector3(center.X, 0.0f, center.Y);
			}
		}
	}

	/// <summary>
	/// Returns the world-space XZ center of the chunk.
	/// </summary>
	/// <returns>
	/// The chunk's center as a <see cref="Vector2"/> of world X and Z, accounting for the
	/// corner origin extending along +X and -Z.
	/// </returns>
	private Vector2 GetCenter()
	{
		Vector3 world = ToGlobal(new Vector3(Size / 2f, 0f, -Size / 2f));
		return new Vector2(world.X, world.Z);
	}

	/// <summary>
	/// Returns a debug label for this instance via <see cref="Debug.GenerateInstanceToString"/>.
	/// </summary>
	public override string ToString()
	{
		return Debug.GenerateInstanceToString(this);
	}

}
