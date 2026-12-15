using System;
using Godot;
using Godot.Collections;
using Array = Godot.Collections.Array;

/// <summary>
/// Root node for the active Trainwrecked level. Host-authoritative player spawning
/// runs here; clients receive player instances via <see cref="PlayerSpawner"/>.
/// </summary>
/// <remarks>
/// Only one level should be configured at a time. Scene changes are driven by
/// <see cref="LevelLoader"/>. <see cref="_Ready"/> always spawns peer <c>1</c> on the
/// server, including offline singleplayer. When a session is connected, it then
/// spawns each id from <see cref="NetworkManager.GetPeerIds"/>.
/// </remarks>
[GlobalClass]
public partial class TrainwreckedLevel : Node3D
{
	/// <summary>
	/// Packed scene instantiated for each player. Must match a scene listed on
	/// <see cref="PlayerSpawner"/>.
	/// </summary>
	[Export] protected PackedScene PlayerScene { get; set; }
	/// <summary>
	/// Spawner that replicates player nodes added under this level to remote peers.
	/// Must be assigned and configured in the editor.
	/// </summary>
	[Export] protected MultiplayerSpawner PlayerSpawner { get; set; }
	/// <summary>
	/// Four spawn markers. Index <c>0</c> is the host spot; indices <c>1</c>–<c>3</c>
	/// are used for clients in connection order from <see cref="NetworkManager.GetPeerIds"/>.
	/// </summary>
	[Export] protected Array<Node3D> PlayerSpawnPoints { get; set; } = new Array<Node3D>();
	[Export] public SessionChat SessionChat { get; set; }
	[Export] public TerrainGenerator TerrainGenerator { get; set; }
	/// <summary>
	/// Emitted when <see cref="PlayerSpawner"/> spawns a player under this level.
	/// Wraps <see cref="MultiplayerSpawner.Spawned"/> and passes the spawned <see cref="Player"/>.
	/// </summary>
	/// <remarks>
	/// Like <see cref="MultiplayerSpawner.Spawned"/>, this only fires on remote peers that
	/// receive the replicated spawn — not on the multiplayer authority that called
	/// <see cref="SpawnPlayer"/>. Offline singleplayer (authority-only) never emits it.
	/// </remarks>
	/// <param name="player">The player node that was spawned.</param>
	[Signal] public delegate void PlayerSpawnedEventHandler(Player player);
	/// <summary>
	/// Emitted when <see cref="PlayerSpawner"/> despawns a player under this level.
	/// Wraps <see cref="MultiplayerSpawner.Despawned"/> and passes the despawned <see cref="Player"/>.
	/// </summary>
	/// <remarks>
	/// Like <see cref="MultiplayerSpawner.Despawned"/>, this only fires on remote peers that
	/// receive the replicated despawn — not on the multiplayer authority that removed the
	/// player. Offline singleplayer (authority-only) never emits it.
	/// </remarks>
	/// <param name="player">The player node that was despawned.</param>
	[Signal] public delegate void PlayerDespawnedEventHandler(Player player);

	/// <summary>
	/// On the server, spawns the local player (peer <c>1</c>). When a session is
	/// connected, also spawns each currently connected client for
	/// <see cref="PlayerSpawner"/> replication. Offline singleplayer spawns only peer <c>1</c>.
	/// </summary>
	public override void _EnterTree()
	{
		// Assign before children/_Ready so pending custom spawns are not applied without it.
		if (PlayerSpawner is not null)
		{
			PlayerSpawner.SpawnFunction = new Callable(this, MethodName.SpawnPlayerNode);
		}
	}

	public override void _Ready()
	{
		if (PlayerSpawner is not null)
		{
			PlayerSpawner.Spawned += _on_player_spawner_spawned;
			PlayerSpawner.Despawned += _on_player_spawner_despawned;
		}

		NetworkManager.Instance.PeerConnected += _on_peer_connected;
		NetworkManager.Instance.PeerDisconnected += _on_peer_disconnected;
		NetworkManager.Instance.ServerDisconnected += _on_server_disconnected;
		ChildEnteredTree += _on_child_entered_tree;

		if (NetworkManager.IsServer() && PlayerScene is not null && PlayerSpawnPoints.Count == 4)
		{
			SpawnPlayer(1, 1);

			// If actually in a session, spawn however many other players exist.
			if (NetworkManager.IsConnected())
			{
				int index = 2;
				foreach (int id in NetworkManager.GetPeerIds())
				{
					SpawnPlayer(id, index);
					index++;
				}
			}
        }

		// Set the terrain generator observer to the host player camera.
		if (NetworkManager.IsServer() && TerrainGenerator is not null)
		{
			TerrainGenerator.Observer = GetPlayerByPeerId(1).GetPlayerCamera();
		}
	}

    public override void _Process(double delta)
	{
	}

    public override void _ExitTree()
    {
        if (PlayerSpawner is not null)
		{
			PlayerSpawner.Spawned -= _on_player_spawner_spawned;
			PlayerSpawner.Despawned -= _on_player_spawner_despawned;
		}

		NetworkManager.Instance.PeerConnected -= _on_peer_connected;
		NetworkManager.Instance.PeerDisconnected -= _on_peer_disconnected;
		NetworkManager.Instance.ServerDisconnected -= _on_server_disconnected;
		ChildEnteredTree -= _on_child_entered_tree;
    }

	/// <summary>
	/// Instantiates a <see cref="Player"/> for <paramref name="peerId"/>, parents it under
	/// this level, and places it at the matching spawn marker.
	/// </summary>
	/// <remarks>
	/// The node name is set to the peer id string so <see cref="Player"/> can assign
	/// multiplayer authority in <c>_EnterTree</c> (required for
	/// <see cref="MultiplayerSynchronizer"/> with <see cref="MultiplayerSpawner"/>).
	/// Intended to be called on the host only; clients should not spawn players locally.
	/// </remarks>
	/// <param name="peerId">Multiplayer peer id that owns the new player.</param>
	/// <param name="playerIndex">
	/// One-based spawn spot (<c>1</c>–<c>4</c>). Spot <c>1</c> is always the host.
	/// Maps to <see cref="PlayerSpawnPoints"/> at <c>playerIndex - 1</c>.
	/// </param>
	/// <summary>
	/// Returns the player parented under this level whose name matches <paramref name="peerId"/>.
	/// </summary>
	/// <param name="peerId">Multiplayer peer id (matches the player node's name).</param>
	/// <returns>The matching <see cref="Player"/>, or <see langword="null"/> if not found.</returns>
	public Player GetPlayerByPeerId(int peerId)
	{
		return GetNodeOrNull<Player>(peerId.ToString());
	}

	/// Returns the distance from the host player.
	/// Returns 0 if you are the host.
	/// Returns -1 if the host player or your client's player is not in the scene tree.
	public float GetDistanceFromServer()
	{
		if (NetworkManager.IsServer())
		{
			Player hostPlayer = GetPlayerByPeerId(1);
			
			if (hostPlayer is null)
			{
				return -1;
			}
			else
			{
				return 0;
			}
		}
		else if (NetworkManager.IsClient() && NetworkManager.IsConnected())
		{
			Player hostPlayer = GetPlayerByPeerId(1);
			Player you = GetPlayerByPeerId(NetworkManager.GetUniqueId());
			
			if (hostPlayer is null || you is null)
			{
				return -1;
			}

			return you.GlobalPosition.DistanceTo(hostPlayer.GlobalPosition);
		}

		return -1;
	}

	public void SpawnPlayer(int peerId, int playerIndex)
	{
		if (PlayerSpawner is null || PlayerSpawnPoints.Count != 4)
		{
			throw new InvalidOperationException(
				$"Cannot spawn player: PlayerSpawner must be assigned and PlayerSpawnPoints must contain exactly 4 markers (found {PlayerSpawnPoints.Count}).");
		}

		Array spawnData = new Array()
		{
			peerId,
			PlayerSpawnPoints[playerIndex - 1].GlobalPosition,
		};
		PlayerSpawner.Spawn(spawnData);
	}

	/// <summary>
	/// Runs on every peer via <see cref="MultiplayerSpawner.SpawnFunction"/>.
	/// Must return a node that is not yet in the tree; the spawner parents it.
	/// </summary>
	private Node SpawnPlayerNode(Variant data)
	{
		Array spawnData = data.AsGodotArray();
		int peerId = spawnData[0].AsInt32();
		Vector3 position = spawnData[1].AsVector3();

		Player newPlayer = PlayerScene.Instantiate<Player>();
		newPlayer.Name = peerId.ToString();
		newPlayer.Position = position;
		return newPlayer;
	}

	private void _on_peer_connected(long id)
	{
		if (!NetworkManager.IsServer() || !NetworkManager.IsConnected())
		{
			return;
		}

		Debug.Log($"Registered peer {id} connected.");
		
		int firstFreePlayerIndex = NetworkManager.GetTotalConnectedPeerCount();
		SpawnPlayer((int)id, firstFreePlayerIndex);
	}

	private void _on_peer_disconnected(long id)
	{
		if (!NetworkManager.IsServer() || !NetworkManager.IsConnected())
		{
			return;
		}

		Debug.Log($"Registered peer {id} Disconnected");

		Player playerToDespawn = GetPlayerByPeerId((int)id);
		if (playerToDespawn is not null)
		{
			playerToDespawn.QueueFree();
		}
	}

	// Emitted when the spawner spawns any node.
	private void _on_player_spawner_spawned(Node node)
	{
		if (node is Player)
		{
			EmitSignal(SignalName.PlayerSpawned, node as Player);
		}
	}

	// Emitted when the spawner despawns any node.
	private void _on_player_spawner_despawned(Node node)
	{
		if (node is Player)
		{
			EmitSignal(SignalName.PlayerDespawned, node as Player);
		}
	}

	private void _on_server_disconnected()
	{
		Debug.Log("LEVEL: SERVER HAS DISCONNECTED");
		Debug.Log("initial: " + NetworkManager.GetCurrentPeer());
		NetworkManager.Disconnect();
		Debug.Log("after: " + NetworkManager.GetCurrentPeer());
		LevelLoader.LoadMainMenu();
	}

	private void _on_child_entered_tree(Node node)
	{
	}
}
