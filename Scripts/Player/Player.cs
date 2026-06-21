using Godot;

namespace FPSGame.Player;

public partial class Player : CharacterBody3D
{
	private const float MoveSpeed = 5.0f;
	private const float JumpVelocity = 4.5f;
	private const float MouseSensitivity = 0.002f;

	private Node3D _head = null!;
	private Camera3D _camera = null!;
	private MeshInstance3D _bodyMesh = null!;
	private float _pitch;

	public override void _Ready()
	{
		_head = GetNode<Node3D>("Head");
		_camera = GetNode<Camera3D>("Head/Camera3D");
		_bodyMesh = GetNode<MeshInstance3D>("BodyMesh");

		var isLocalPlayer = IsMultiplayerAuthority() && !Network.NetworkManager.IsDedicatedServer;
		_camera.Current = isLocalPlayer;
		_bodyMesh.Visible = !isLocalPlayer;

		if (Network.NetworkManager.IsDedicatedServer)
		{
			_camera.Visible = false;
			return;
		}

		if (isLocalPlayer)
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		if (Input.MouseMode != Input.MouseModeEnum.Captured
			|| Game.GameLevel.IsMouseFree)
		{
			return;
		}

		if (@event is InputEventMouseMotion mouseMotion)
		{
			RotateY(-mouseMotion.Relative.X * MouseSensitivity);
			_pitch = Mathf.Clamp(
				_pitch - mouseMotion.Relative.Y * MouseSensitivity,
				Mathf.DegToRad(-89.0f),
				Mathf.DegToRad(89.0f));
			_head.Rotation = new Vector3(_pitch, 0.0f, 0.0f);
			BroadcastState();
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsMultiplayerAuthority())
		{
			return;
		}

		var gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

		if (!IsOnFloor())
		{
			Velocity = new Vector3(Velocity.X, Velocity.Y - gravity * (float)delta, Velocity.Z);
		}
		else if (Input.IsActionJustPressed("jump"))
		{
			Velocity = new Vector3(Velocity.X, JumpVelocity, Velocity.Z);
		}

		var inputDir = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
		var direction = (Transform.Basis * new Vector3(inputDir.X, 0.0f, inputDir.Y)).Normalized();

		if (direction != Vector3.Zero)
		{
			Velocity = new Vector3(direction.X * MoveSpeed, Velocity.Y, direction.Z * MoveSpeed);
		}
		else
		{
			Velocity = new Vector3(
				Mathf.MoveToward(Velocity.X, 0.0f, MoveSpeed),
				Velocity.Y,
				Mathf.MoveToward(Velocity.Z, 0.0f, MoveSpeed));
		}

		MoveAndSlide();
		BroadcastState();
	}

	private void BroadcastState()
	{
		if (Multiplayer.MultiplayerPeer is null)
		{
			return;
		}

		// C# 必须显式调用 Rpc()，直接调用 SyncStateRpc() 不会发到网络
		Rpc(nameof(SyncStateRpc), GlobalPosition, Rotation, _pitch);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	public void SyncStateRpc(Vector3 position, Vector3 bodyRotation, float pitch)
	{
		GlobalPosition = position;
		Rotation = bodyRotation;
		_pitch = pitch;
		_head.Rotation = new Vector3(_pitch, 0.0f, 0.0f);
	}
}
