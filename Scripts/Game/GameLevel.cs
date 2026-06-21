using Godot;

namespace FPSGame.Game;

public partial class GameLevel : Node3D
{
	private static readonly Vector3[] SpawnPoints =
	[
		new(-4.0f, 1.0f, 0.0f),
		new(4.0f, 1.0f, 0.0f),
		new(0.0f, 1.0f, -4.0f),
		new(0.0f, 1.0f, 4.0f),
	];

	[Export]
	public PackedScene PlayerScene { get; set; } = null!;

	private Node3D _playersRoot = null!;
	private bool _mouseFree;
	private bool _mouseLockedByEsc;

	public override void _Ready()
	{
		_playersRoot = GetNode<Node3D>("Players");

		if (PlayerScene is null)
		{
			PlayerScene = GD.Load<PackedScene>("res://scenes/player.tscn");
		}

		GetNode<Network.NetworkManager>("/root/NetworkManager").OnGameLevelReady(this);
	}

	public override void _Process(double delta)
	{
		if (Network.NetworkManager.IsDedicatedServer)
		{
			return;
		}

		if (_mouseLockedByEsc)
		{
			return;
		}

		var altPressed = Input.IsPhysicalKeyPressed(Key.Alt);

		if (altPressed != _mouseFree)
		{
			SetMouseFree(altPressed);
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (Network.NetworkManager.IsDedicatedServer)
		{
			return;
		}

		if (@event is InputEventKey { Pressed: true, Echo: false } keyEvent
			&& keyEvent.Keycode is Key.Escape)
		{
			_mouseLockedByEsc = true;
			SetMouseFree(true);
			GetViewport().SetInputAsHandled();
			return;
		}

		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
			&& _mouseFree)
		{
			_mouseLockedByEsc = false;
			SetMouseFree(false);
			GetViewport().SetInputAsHandled();
		}
	}

	public static bool IsMouseFree => Instance != null && Instance._mouseFree;

	private static GameLevel Instance { get; set; } = null!;

	public override void _EnterTree()
	{
		Instance = this;
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null!;
		}
	}

	private void SetMouseFree(bool free)
	{
		_mouseFree = free;
		Input.MouseMode = free ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;

		if (free)
		{
			var center = GetViewport().GetVisibleRect().Size / 2.0f;
			Input.WarpMouse(center);
		}
	}

	public void StartServerSpawning()
	{
		if (!Multiplayer.IsServer())
		{
			return;
		}

		Multiplayer.PeerConnected += OnPeerConnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;

		// 专用服务器没有本地玩家，只为 Listen Server 生成 peer 1
		if (!Network.NetworkManager.IsDedicatedServer)
		{
			SpawnPlayer(1, GetSpawnPoint(1));
		}
	}

	public void SpawnPlayersForPeer(long peerId)
	{
		if (!Multiplayer.IsServer())
		{
			return;
		}

		foreach (var child in _playersRoot.GetChildren())
		{
			if (long.TryParse(child.Name, out var existingId))
			{
				SendSpawnToPeer(existingId, ((Node3D)child).GlobalPosition, peerId);
			}
		}

		if (!_playersRoot.HasNode(peerId.ToString()))
		{
			SpawnPlayer(peerId, GetSpawnPoint(peerId));
		}
	}

	private void OnPeerConnected(long id)
	{
		GD.Print($"Peer {id} connected, waiting for game scene ready.");
	}

	private void OnPeerDisconnected(long id)
	{
		var player = _playersRoot.GetNodeOrNull<Node>(id.ToString());
		player?.QueueFree();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	public void SpawnPlayerRpc(long id, Vector3 position)
	{
		SpawnPlayerLocal(id, position);
	}

	private void SpawnPlayer(long id, Vector3 position)
	{
		if (!Multiplayer.IsServer())
		{
			return;
		}

		SpawnPlayerLocal(id, position);
		Rpc(nameof(SpawnPlayerRpc), id, position);
	}

	private void SendSpawnToPeer(long id, Vector3 position, long peerId)
	{
		if (!Multiplayer.IsServer())
		{
			return;
		}

		RpcId(peerId, nameof(SpawnPlayerRpc), id, position);
	}

	private void SpawnPlayerLocal(long id, Vector3 position)
	{
		if (_playersRoot.HasNode(id.ToString()))
		{
			return;
		}

		var player = PlayerScene.Instantiate<Node3D>();
		player.Name = id.ToString();
		player.SetMultiplayerAuthority((int)id);
		_playersRoot.AddChild(player, forceReadableName: true);
		player.GlobalPosition = position;

		GD.Print($"Spawned player for peer {id} on peer {Multiplayer.GetUniqueId()}");
	}

	private static Vector3 GetSpawnPoint(long id)
	{
		return SpawnPoints[(int)(id - 1) % SpawnPoints.Length];
	}
}
