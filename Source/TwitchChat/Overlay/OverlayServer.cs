using System;
using System.Net;
using System.Text;
using System.Threading;
using UnityEngine;
using Verse;

namespace TwitchChat.Overlay;

// Minimal local HTTP server for the OBS browser source. Serves "/" (the page) and "/stats" (the cached
// JSON) on a fixed localhost port. Started and published from the game thread; the request loop runs on
// its own background thread and only reads the volatile latestJson, never a live pawn.
internal static class OverlayServer
{
	private const int Port = 27633;
	private const float PublishIntervalSec = 1f;

	private static HttpListener listener;
	private static bool started;
	private static volatile string latestJson = "{\"channel\":\"\",\"pawns\":[]}";
	private static float lastPublish;

	public static void Tick()
	{
		if (!started) Start();
		if (listener == null) return;

		float now = Time.realtimeSinceStartup;
		if (now - lastPublish < PublishIntervalSec) return;
		lastPublish = now;
		latestJson = PawnStatsSnapshot.BuildJson();
	}

	private static void Start()
	{
		started = true; // one attempt per session; don't retry a busy port every frame
		try
		{
			var l = new HttpListener();
			l.Prefixes.Add($"http://localhost:{Port}/");
			l.Start();
			listener = l;
			new Thread(Serve) { IsBackground = true, Name = "TwitchChatOverlay" }.Start(l);
			Log.Message($"[Twitch Chat] overlay on http://localhost:{Port}/");
		}
		catch (Exception ex)
		{
			Log.Warning($"[Twitch Chat] overlay failed on port {Port}: {ex.Message}");
		}
	}

	public static void Stop()
	{
		HttpListener l = listener;
		if (l == null) return;
		listener = null;
		// Close unblocks GetContext so the Serve thread exits; a double close can throw and is fine to ignore.
		try { l.Close(); }
		catch { }
	}

	private static void Serve(object state)
	{
		var l = (HttpListener)state;
		while (l.IsListening)
		{
			HttpListenerContext ctx;
			try { ctx = l.GetContext(); }
			catch { break; } // listener stopped or disposed: leave the loop
			try { Respond(ctx); }
			catch (Exception ex) { Log.Warning("[Twitch Chat] overlay request error: " + ex.Message); }
		}
	}

	private static void Respond(HttpListenerContext ctx)
	{
		string body = OverlayPage.Html;
		string contentType = "text/html; charset=utf-8";
		if (ctx.Request.Url.AbsolutePath == "/stats")
		{
			body = latestJson;
			contentType = "application/json; charset=utf-8";
		}

		byte[] bytes = Encoding.UTF8.GetBytes(body);
		ctx.Response.ContentType = contentType;
		ctx.Response.AddHeader("Access-Control-Allow-Origin", "*");
		ctx.Response.ContentLength64 = bytes.Length;
		ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
		ctx.Response.OutputStream.Close();
	}
}
