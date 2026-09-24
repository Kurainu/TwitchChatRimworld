using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using TwitchChat.Chat;
using TwitchChat.Settings;
using UnityEngine;
using Verse;
using ModConfig = TwitchChat.Settings.Settings;

namespace TwitchChat.Overlay;


internal static class SnapshotPublisher
{
	private const string IngestUrl = "https://overlay.kurainu.de/ingest";
	private const string PurgeUrl = "https://overlay.kurainu.de/purge";
	private const string PortraitBase = "https://overlay.kurainu.de/portrait/";
	private const float IntervalSec = 2f;

	private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
	private static readonly ConcurrentQueue<string> missingPortraits = new ConcurrentQueue<string>();
	private static float lastSend;

	public static void Tick()
	{
		if (string.IsNullOrEmpty(TwitchClient.CurrentRoomId)) return;
		float now = Time.realtimeSinceStartup;
		if (now - lastSend < IntervalSec) return;
		lastSend = now;

		string key = LoadedModManager.GetMod<TwitchChatSettingsMod>().GetSettings<ModConfig>().ingestKey ?? "";
		if (key.Length == 0) return;

		while (missingPortraits.TryDequeue(out string name)) PortraitService.Forget(name);

		string json = PawnStatsSnapshot.BuildJson();
		var portraits = PortraitService.TakePending();
		ThreadPool.QueueUserWorkItem(_ =>
		{
			if (portraits != null) PostPortraits(portraits, key);
			Post(json, key);
		});
	}

	public static void PurgeNow()
	{
		string key = LoadedModManager.GetMod<TwitchChatSettingsMod>().GetSettings<ModConfig>().ingestKey ?? "";
		if (key.Length == 0) return;

		try
		{
			var req = new HttpRequestMessage(HttpMethod.Post, PurgeUrl);
			req.Headers.Add("X-Ingest-Key", key);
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
			req.Headers.Add("X-Ingest-Key", key);
			using (HttpResponseMessage resp = http.SendAsync(req).GetAwaiter().GetResult())
			{
				if (resp.StatusCode != HttpStatusCode.OK) return;
				string body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
				foreach (JToken name in JObject.Parse(body)["missing"]) missingPortraits.Enqueue((string)name);
			}
		}
		catch { }
	}

	private static void PostPortraits(List<PendingPortrait> items, string key)
	{
		foreach (PendingPortrait item in items)
		{
			try
			{
				var req = new HttpRequestMessage(HttpMethod.Post, PortraitBase + item.Name)
				{
					Content = new ByteArrayContent(item.Png),
				};
				req.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
				req.Headers.Add("X-Ingest-Key", key);
				http.SendAsync(req).GetAwaiter().GetResult();
			}
			catch { }
		}
	}
}
