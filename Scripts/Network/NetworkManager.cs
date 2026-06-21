using System.Collections.Generic;
using FPSGame.Game;
using Godot;

namespace FPSGame.Network;

public partial class NetworkManager : Node
{
	public const int DefaultPort = 7777;
	public const string GameScenePath = "res://scenes/game.tscn";

	public int Port { get; set; } = DefaultPort;

	public static bool IsDedicatedServer => ServerLaunchConfig.IsDedicatedServer;

	private Node3D _gameRoot = null!;
	private Control _mainMenu = null!;
	private GameLevel _gameLevel = null!;
	private bool _gameLoaded;
	private readonly HashSet<long> _readyPeers = [];

	public void Setup(Node3D gameRoot, Control mainMenu)
	{
		_gameRoot = gameRoot;
		_mainMenu = mainMenu;
	}

	public bool HostGame()
	{
		return TryStartServer(listenServer: true);
	}

	public bool StartDedicatedServer()
	{
		if (!IsDedicatedServer)
		{
			GD.PrintErr("StartDedicatedServer called without --server / headless mode.");
			return false;
		}

		return TryStartServer(listenServer: false);
	}

	public bool JoinGame(string address)
	{
		if (IsDedicatedServer)
		{
			GD.PrintErr("Dedicated server cannot join another server.");
			return false;
		}

		LeaveGame();

		if (string.IsNullOrWhiteSpace(address))
		{
			address = "127.0.0.1";
		}

		var peer = new ENetMultiplayerPeer();
		var error = peer.CreateClient(address, Port);

		if (error != Error.Ok)
		{
			GD.PrintErr($"Failed to connect to {address}:{Port}: {error}");
			return false;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print($"Connecting to {address}:{Port}...");
		return true;
	}

	public void LeaveGame()
	{
		if (Multiplayer.MultiplayerPeer is null)
		{
			return;
		}

		Multiplayer.MultiplayerPeer.Close();
		Multiplayer.MultiplayerPeer = null;
	}

	public void OnGameLevelReady(GameLevel gameLevel)
	{
		_gameLevel = gameLevel;
		_readyPeers.Add(Multiplayer.GetUniqueId());

		if (Multiplayer.IsServer())
		{
			_gameLevel.StartServerSpawning();
			return;
		}

		RpcId(1, nameof(NotifyGameReadyRpc));
	}

	public override void _Ready()
	{
		ServerLaunchConfig.Parse();

		if (ServerLaunchConfig.PortOverride is int port)
		{
			Port = port;
		}

		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;
		Multiplayer.ServerDisconnected += OnServerDisconnected;
		Multiplayer.PeerConnected += OnPeerConnected;
	}

	private void OnConnectedToServer()
	{
		GD.Print("Connected to server.");
		LoadGameScene();
	}

	private void OnConnectionFailed()
	{
		GD.PrintErr("Connection failed.");
		LeaveGame();
	}

	private void OnServerDisconnected()
	{
		GD.Print("Server disconnected.");
		LeaveGame();
		UnloadGameScene();
	}

	private void OnPeerConnected(long id)
	{
		if (!Multiplayer.IsServer())
		{
			return;
		}

		_readyPeers.Remove(id);
		GD.Print($"Peer {id} connected.");
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	public void NotifyGameReadyRpc()
	{
		if (!Multiplayer.IsServer() || _gameLevel is null)
		{
			return;
		}

		var peerId = Multiplayer.GetRemoteSenderId();
		_readyPeers.Add(peerId);
		_gameLevel.SpawnPlayersForPeer(peerId);
		GD.Print($"Peer {peerId} game scene ready.");
	}

	private bool TryStartServer(bool listenServer)
	{
		LeaveGame();

		for (var port = Port; port < Port + 10; port++)
		{
			var peer = new ENetMultiplayerPeer();
			var error = peer.CreateServer(port);

			if (error != Error.Ok)
			{
				peer.Close();
				continue;
			}

			Port = port;
			Multiplayer.MultiplayerPeer = peer;

			if (listenServer)
			{
				GD.Print($"Listen server started on port {Port}");
			}
			else
			{
				GD.Print($"Dedicated server started on port {Port} (headless, no local player)");
			}

			LoadGameScene();
			return true;
		}

		GD.PrintErr($"Failed to create server on ports {Port}-{Port + 9}: CantCreate (port may be in use)");
		return false;
	}

	private void LoadGameScene()
	{
		if (_gameLoaded || _gameRoot is null)
		{
			return;
		}

		var gameScene = GD.Load<PackedScene>(GameScenePath);
		var gameInstance = gameScene.Instantiate();
		_gameRoot.AddChild(gameInstance);
		_gameLoaded = true;

		if (_mainMenu is not null)
		{
			_mainMenu.Visible = false;
		}
	}

	private void UnloadGameScene()
	{
		if (!_gameLoaded || _gameRoot is null)
		{
			return;
		}

		foreach (var child in _gameRoot.GetChildren())
		{
			child.QueueFree();
		}

		_gameLevel = null!;
		_readyPeers.Clear();
		_gameLoaded = false;

		if (_mainMenu is not null && !IsDedicatedServer)
		{
			_mainMenu.Visible = true;
		}
	}
}
