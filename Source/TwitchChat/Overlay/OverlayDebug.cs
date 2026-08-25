using LudeonTK;
using Verse;

namespace TwitchChat.Overlay;

internal static class OverlayDebug
{
	[DebugAction("Twitch Chat", "Dump linked pawn stats", allowedGameStates = AllowedGameStates.PlayingOnMap)]
	private static void DumpLinkedStats()
	{
		Log.Message("[Twitch Chat] snapshot:\n" + PawnStatsSnapshot.BuildJson());
	}
}
