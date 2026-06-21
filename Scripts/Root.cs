using Godot;

namespace FPSGame;

public partial class Root : Node
{
	public override void _Ready()
	{
		var networkManager = GetNode<Network.NetworkManager>("/root/NetworkManager");
		networkManager.Setup(GetNode<Node3D>("GameRoot"), GetNode<Control>("MainMenu"));

		if (Network.NetworkManager.IsDedicatedServer)
		{
			GetNode<Control>("MainMenu").Visible = false;

			if (!networkManager.StartDedicatedServer())
			{
				GetTree().Quit(1);
			}
		}
	}
}
