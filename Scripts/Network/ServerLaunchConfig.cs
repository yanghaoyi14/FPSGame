using Godot;

namespace FPSGame.Network;

public static class ServerLaunchConfig
{
	public const string ServerArg = "--server";
	public const string PortArgPrefix = "--port=";

	public static bool IsDedicatedServer { get; private set; }
	public static int? PortOverride { get; private set; }

	public static void Parse()
	{
		if (DisplayServer.GetName() == "headless")
		{
			IsDedicatedServer = true;
		}

		if (OS.HasFeature("dedicated_server"))
		{
			IsDedicatedServer = true;
		}

		foreach (var arg in OS.GetCmdlineArgs())
		{
			if (arg == "--headless")
			{
				IsDedicatedServer = true;
			}
		}

		foreach (var arg in OS.GetCmdlineUserArgs())
		{
			if (arg is ServerArg or "-server")
			{
				IsDedicatedServer = true;
			}

			if (arg.StartsWith(PortArgPrefix)
				&& int.TryParse(arg[PortArgPrefix.Length..], out var port))
			{
				PortOverride = port;
			}
		}
	}
}
