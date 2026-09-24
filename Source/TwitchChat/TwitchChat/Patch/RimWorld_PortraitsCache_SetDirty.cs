using HarmonyLib;
using RimWorld;
using TwitchChat.Overlay;
using Verse;

namespace TwitchChat.Patch;

// Vanilla calls this when a pawn's look changes
[HarmonyPatch(typeof(PortraitsCache), nameof(PortraitsCache.SetDirty))]
internal static class RimWorld_PortraitsCache_SetDirty
{
	private static void Postfix(Pawn pawn)
	{
		PortraitService.MarkDirty(pawn);
	}
}
