using FPSGame.Network;
using Godot;

namespace FPSGame.UI;

public partial class MainMenu : Control
{
	private LineEdit _addressInput = null!;
	private LineEdit _portInput = null!;
	private Label _statusLabel = null!;

	public override void _Ready()
	{
		_addressInput = GetNode<LineEdit>("%AddressInput");
		_portInput = GetNode<LineEdit>("%PortInput");
		_statusLabel = GetNode<Label>("%StatusLabel");

		GetNode<Button>("%HostButton").Pressed += OnHostPressed;
		GetNode<Button>("%JoinButton").Pressed += OnJoinPressed;

		_addressInput.Text = "127.0.0.1";
		_portInput.Text = NetworkManager.DefaultPort.ToString();
		_statusLabel.Text = "Host 或 Join 开始联机";
	}

	private void OnHostPressed()
	{
		if (!TryGetPort(out var port))
		{
			return;
		}

		NetworkManagerSingleton.Port = port;
		SetStatus("正在启动主机...");
		SetStatus(NetworkManagerSingleton.HostGame()
			? $"主机已启动，端口 {NetworkManagerSingleton.Port}"
			: $"端口 {port} 被占用，请关闭旧实例或换端口");
	}

	private void OnJoinPressed()
	{
		if (!TryGetPort(out var port))
		{
			return;
		}

		NetworkManagerSingleton.Port = port;
		SetStatus("正在连接...");
		if (!NetworkManagerSingleton.JoinGame(_addressInput.Text))
		{
			SetStatus("连接失败，请检查地址和端口");
		}
	}

	private bool TryGetPort(out int port)
	{
		if (!int.TryParse(_portInput.Text, out port) || port is < 1 or > 65535)
		{
			SetStatus("请输入有效端口 (1-65535)");
			return false;
		}

		return true;
	}

	private void SetStatus(string message)
	{
		_statusLabel.Text = message;
	}

	private NetworkManager NetworkManagerSingleton =>
		GetNode<NetworkManager>("/root/NetworkManager");
}
