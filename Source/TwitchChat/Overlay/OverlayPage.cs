namespace TwitchChat.Overlay;

// The proof-of-concept overlay page served at "/". Polls /stats and draws a card per linked pawn.
// Kept as one self-contained string so the server has no files to ship or find.
internal static class OverlayPage
{
	public const string Html = @"<!doctype html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<title>Twitch Chat overlay</title>
<style>
  body { margin: 0; font-family: 'Segoe UI', system-ui, sans-serif; color: #eee;
         background: rgba(15,15,20,0.0); }
  #cards { display: flex; flex-wrap: wrap; gap: 10px; padding: 10px; }
  .card { width: 240px; background: rgba(20,22,30,0.88); border: 1px solid #3a3f52;
          border-radius: 8px; padding: 10px 12px; box-shadow: 0 2px 8px rgba(0,0,0,0.4); }
  .who { font-weight: 600; font-size: 15px; }
  .sub { color: #9aa0b4; font-size: 12px; margin-bottom: 6px; }
  .badge { display: inline-block; font-size: 10px; text-transform: uppercase;
           background: #3a3f52; border-radius: 4px; padding: 1px 6px; margin-left: 6px; }
  .dead { color: #d98; }
  .bar { height: 7px; background: #2a2e3c; border-radius: 4px; overflow: hidden; margin: 3px 0 8px; }
  .bar > span { display: block; height: 100%; }
  .row { font-size: 12px; color: #c7ccdb; }
  .label { color: #9aa0b4; }
  .empty { padding: 16px; color: #9aa0b4; }
</style>
</head>
<body>
<div id=""cards""><div class=""empty"">waiting for data...</div></div>
<script>
function bar(frac, color) {
  var pct = Math.round(Math.max(0, Math.min(1, frac)) * 100);
  return '<div class=""bar""><span style=""width:' + pct + '%;background:' + color + '""></span></div>';
}
function need(pawn, name) {
  if (!pawn.needs) return null;
  for (var i = 0; i < pawn.needs.length; i++) {
    if (pawn.needs[i].name.toLowerCase() === name) return pawn.needs[i].level;
  }
  return null;
}
function topSkills(pawn) {
  if (!pawn.skills) return '';
  var s = pawn.skills.filter(function (x) { return x.level >= 0; });
  s.sort(function (a, b) { return b.level - a.level; });
  return s.slice(0, 3).map(function (x) { return x.name + ' ' + x.level; }).join(', ');
}
function card(pawn) {
  var who = pawn.display || pawn.name;
  var deadTag = '';
  if (pawn.dead) deadTag = '<span class=""badge dead"">dead</span>';
  else if (pawn.downed) deadTag = '<span class=""badge dead"">down</span>';
  var mood = need(pawn, 'mood');
  var health = 1;
  if (pawn.health) health = pawn.health.summary;
  var html = '<div class=""card"">'
    + '<div class=""who"">' + who + '<span class=""badge"">' + pawn.kind + '</span>' + deadTag + '</div>'
    + '<div class=""sub"">' + pawn.name + ' &middot; ' + pawn.species + '</div>'
    + '<div class=""row""><span class=""label"">Health</span></div>' + bar(health, '#6fbf73');
  if (mood !== null) {
    html += '<div class=""row""><span class=""label"">Mood</span></div>' + bar(mood, '#6f9bdf');
  }
  if (pawn.job) html += '<div class=""row"">' + pawn.job + '</div>';
  var skills = topSkills(pawn);
  if (skills) html += '<div class=""row""><span class=""label"">Skills</span> ' + skills + '</div>';
  html += '</div>';
  return html;
}
function render(snap) {
  var el = document.getElementById('cards');
  if (!snap.pawns || snap.pawns.length === 0) {
    el.innerHTML = '<div class=""empty"">no linked pawns yet</div>';
    return;
  }
  el.innerHTML = snap.pawns.map(card).join('');
}
function poll() {
  fetch('/stats', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(render)
    .catch(function () {});
}
poll();
setInterval(poll, 1500);
</script>
</body>
</html>";
}
