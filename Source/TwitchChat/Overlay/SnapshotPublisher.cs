using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using TwitchChat.Chat;
using TwitchChat.Settings;
using UnityEngine;
using Verse;
using ModConfig = TwitchChat.Settings.Settings;

namespace TwitchChat.Overlay;

// Fire-and-forget push of the snapshot to the extension backend. Built on the game thread, POSTed off it.
// Dev-only for now; no production backend exists yet.
internal static class SnapshotPublisher
{
	private const string IngestUrl = "https://overlay.kurainu.de/ingest";
	private const string PurgeUrl = "https://overlay.kurainu.de/purge";
	private const float IntervalSec = 2f;

	private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
	private static float lastSend;

	public static void Tick()
	{
		if (!Prefs.DevMode) return;
		float now = Time.realtimeSinceStartup;
		if (now - lastSend < IntervalSec) return;
		lastSend = now;

		string json = PawnStatsSnapshot.BuildJson();
		string key = LoadedModManager.GetMod<TwitchChatSettingsMod>().GetSettings<ModConfig>().ingestKey ?? "";
		ThreadPool.QueueUserWorkItem(_ => Post(json, key));
	}

	// on a clean shutdown, drop this channel's snapshot so the overlay goes offline at once instead of
	// showing the last state for the stale window. Synchronous with a short timeout: the process is exiting.
	public static void PurgeNow()
	{
		string channelId = TwitchClient.CurrentRoomId;
		if (string.IsNullOrEmpty(channelId)) return;

		string key = LoadedModManager.GetMod<TwitchChatSettingsMod>().GetSettings<ModConfig>().ingestKey ?? "";
		try
		{
			var req = new HttpRequestMessage(HttpMethod.Post, PurgeUrl)
			{
				Content = new StringContent("{\"channelId\":\"" + channelId + "\"}", Encoding.UTF8, "application/json"),
			};
			if (key.Length > 0) req.Headers.Add("X-Ingest-Key", key);
			using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
			{
				http.SendAsync(req, cts.Token).GetAwaiter().GetResult();
			}
		}
		catch { }
	}

	private static void Post(string json, string key)
	{
		// best-effort: a missing backend must not spam the log or take down the pool thread
		try
		{
			var req = new HttpRequestMessage(HttpMethod.Post, IngestUrl)
			{
				Content = new StringContent(json, Encoding.UTF8, "application/json"),
			};
			if (key.Length > 0) req.Headers.Add("X-Ingest-Key", key);
			http.SendAsync(req).GetAwaiter().GetResult();
		}
		catch { }
	}
}
