using HarmonyLib;
using TwitchChat.Overlay;
using UnityEngine;
using Verse;

namespace TwitchChat;

// Applies the Harmony patches once when the game finishes loading.
[StaticConstructorOnStartup]
internal static class Mod
{
	public const string Id = "TwitchChat";

	static Mod()
	{
		Harmony harmony = new Harmony(Id);
		harmony.PatchAll();

		// Alt+F4 or closing the window doesn't run Root.Shutdown, so drop the overlay snapshot on Unity's own
		// quit event as well. This won't fire on a crash or a task-manager kill; the stale window covers those.
		Application.quitting += SnapshotPublisher.PurgeNow;

		var v = typeof(Mod).Assembly.GetName().Version;
		Log.Message($"[Twitch Chat] v{v.Major}.{v.Minor}.{v.Build} initialized");
	}
}
