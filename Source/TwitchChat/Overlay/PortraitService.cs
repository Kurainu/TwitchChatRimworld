using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TwitchChat.Overlay;

// Names carry an image hash, so browsers can cache each URL forever.
// A changed portrait gets a new name instead of replacing the file.
internal static class PortraitService
{
	private static readonly Vector2 Size = new Vector2(128f, 128f);
	private static readonly Dictionary<int, string> lastQueued = new Dictionary<int, string>();
	private static readonly HashSet<int> dirty = new HashSet<int>();
	private static readonly List<PendingPortrait> pending = new List<PendingPortrait>();	private static readonly Dictionary<(Texture, Color), byte[]> bodyPngs = new Dictionary<(Texture, Color), byte[]>();


	public static string Capture(Pawn pawn)
	{
		bool changed = dirty.Remove(pawn.thingIDNumber);
		if (!changed && pawn.RaceProps.Humanlike && lastQueued.TryGetValue(pawn.thingIDNumber, out string known)) return known;

		byte[] png;
		try
		{
			png = Render(pawn);
		}
		catch (Exception ex)
		{
			Log.WarningOnce($"[Twitch Chat] portrait render failed for {pawn.LabelShortCap}: {ex}",
				("TwitchChat.portrait" + pawn.thingIDNumber).GetHashCode());
			return null;
		}
		if (png == null) return null;

		string name = pawn.thingIDNumber + "-" + Fnv1a(png) + ".png";
		if (!lastQueued.TryGetValue(pawn.thingIDNumber, out string prev) || prev != name)
		{
			lastQueued[pawn.thingIDNumber] = name;
			pending.Add(new PendingPortrait { Name = name, Png = png });
		}
		return name;
	}

	public static List<PendingPortrait> TakePending()
	{
		if (pending.Count == 0) return null;
		var batch = new List<PendingPortrait>(pending);
		pending.Clear();
		return batch;
	}

	public static void Forget(string name)
	{
		int dash = name.IndexOf('-');
		if (dash < 1 || !int.TryParse(name.Substring(0, dash), out int id)) return;
		if (lastQueued.TryGetValue(id, out string queued) && queued == name) lastQueued.Remove(id);
	}

	// SetDirty fires for every pawn; uncaptured ones render fresh anyway.
	public static void MarkDirty(Pawn pawn)
	{
		if (lastQueued.ContainsKey(pawn.thingIDNumber)) dirty.Add(pawn.thingIDNumber);
	}

	// thingIDNumber is only unique within one game, so a load starts fresh.
	public static void Reset()
	{
		lastQueued.Clear();
		dirty.Clear();
		pending.Clear();
	}

	private static byte[] Render(Pawn pawn)
	{
		if (!pawn.RaceProps.Humanlike) return RenderBody(pawn);

		RenderTexture rt = PortraitsCache.Get(pawn, Size, Rot4.South, Vector3.zero,
			ColonistBarColonistDrawer.PawnTextureCameraZoom);
		if (rt == null) return null;
		return ReadBack(rt, Color.white);
	}


	private static byte[] RenderBody(Pawn pawn)
	{
		PawnRenderer renderer = pawn.Drawer.renderer;
		renderer.EnsureGraphicsInitialized();
		Material mat = renderer.BodyGraphic?.MatAt(Rot4.East);
		if (mat == null || mat.mainTexture == null) return null;

		var key = (mat.mainTexture, mat.color);
		if (bodyPngs.TryGetValue(key, out byte[] cached)) return cached;

		RenderTexture rt = RenderTexture.GetTemporary((int)Size.x, (int)Size.y, 0, RenderTextureFormat.ARGB32);
		try
		{
			Graphics.Blit(mat.mainTexture, rt);
			byte[] png = ReadBack(rt, mat.color);
			bodyPngs[key] = png;
			return png;
		}
		finally
		{
			RenderTexture.ReleaseTemporary(rt);
		}
	}

	private static byte[] ReadBack(RenderTexture rt, Color tint)
	{
		var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
		RenderTexture prev = RenderTexture.active;
		try
		{
			RenderTexture.active = rt;
			tex.ReadPixels(new Rect(0f, 0f, rt.width, rt.height), 0, 0);
			if (tint != Color.white)
			{
				Color32[] px = tex.GetPixels32();
				for (int i = 0; i < px.Length; i++) px[i] = (Color)px[i] * tint;
				tex.SetPixels32(px);
			}
			tex.Apply();
			return tex.EncodeToPNG();
		}
		finally
		{
			RenderTexture.active = prev;
			UnityEngine.Object.Destroy(tex);
		}
	}

	private static string Fnv1a(byte[] data)
	{
		uint hash = 2166136261u;
		foreach (byte b in data)
		{
			hash ^= b;
			hash *= 16777619u;
		}
		return hash.ToString("x8");
	}
}

internal struct PendingPortrait
{
	public string Name;
	public byte[] Png;
}
