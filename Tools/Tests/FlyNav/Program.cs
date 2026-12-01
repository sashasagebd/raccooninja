// Flyer pathing check (Nov 30): builds the FlyGrid of every mock-up room (Tools/Rooms/rooms*.json) the way the game does
// (solid tiles; leaf platforms as their top half; planks and ramps are open air for flyers) and checks, for a crow-sized
// body: open air is mostly one connected space, A* agrees with the cost field, and every path is collision-free.
// Run: cd Tools/Tests/FlyNav && DOTNET_ROLL_FORWARD=Major dotnet run -c Release
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using Raccooninja;
class P {
  static void Main() {
    string dir = Path.Combine(AppContext.BaseDirectory, "../../../../../Rooms");
    var rooms = new List<JsonElement>();
    foreach (var f in new[]{"rooms.json","rooms2.json"}) rooms.AddRange(JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, f))).RootElement.EnumerateArray());
    const string solid = "#=^BWLTM"; // '-' leaf platforms handled below; '_', '/', '\\' planks/ramps: flyers pass through
    int bad = 0, pathsTried = 0; var rng = new Random(1);
    foreach (var r in rooms) {
      string name = r.GetProperty("name").GetString();
      var rows = r.GetProperty("rows").EnumerateArray().Select(e => e.GetString()).ToArray();
      int H = rows.Length, W = rows[0].Length;
      var boxes = new List<(float,float,float,float)>();
      for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
        char c = rows[H - 1 - y][x];
        if (solid.IndexOf(c) >= 0) boxes.Add((x, y, x + 1, y + 1));
        else if (c == '-') boxes.Add((x, y + 0.5f, x + 1, y + 1));
      }
      foreach (float radius in new[]{0.55f}) {
        var g = FlyGrid.Build(0, 0, W, H, boxes, radius);
        // largest connected open space
        int free = 0; for (int cy = 0; cy < g.H; cy++) for (int cx = 0; cx < g.W; cx++) if (g.Free(cx, cy)) free++;
        float sx = 0, sy = 0; bool any = false;
        for (int cy = g.H / 2; cy < g.H && !any; cy++) for (int cx = 0; cx < g.W && !any; cx++) if (g.Free(cx, cy)) { g.CenterOf(cx, cy, out sx, out sy); any = true; }
        if (!any) { Console.WriteLine($"FIX {name}: no open air"); bad++; continue; }
        var field = g.CostField(sx, sy);
        int reach = field.Count(d => d >= 0);
        var issues = new List<string>();
        if (reach < free * 0.97) issues.Add($"open air split: {free - reach} of {free} cells cut off from the rest");
        // random paths: A* agrees with the field, and every leg is a clear line
        var path = new List<(float x, float y)>();
        for (int k = 0; k < 40; k++) {
          int a = rng.Next(g.W * g.H), b = rng.Next(g.W * g.H);
          if (!g.Free(a % g.W, a / g.W) || !g.Free(b % g.W, b / g.W)) continue;
          g.CenterOf(a % g.W, a / g.W, out float ax, out float ay); g.CenterOf(b % g.W, b / g.W, out float bx, out float by);
          pathsTried++;
          bool ok = g.FindPath(ax, ay, bx, by, path);
          var fa = g.CostField(ax, ay); bool reachable = g.CostAt(fa, bx, by) >= 0;
          if (ok != reachable) { issues.Add($"A* says {(ok ? "reachable" : "unreachable")} but the field disagrees ({ax},{ay})->({bx},{by})"); break; }
          if (!ok) continue;
          float px = ax, py = ay;
          foreach (var w in path) { if (!g.ClearLine(px, py, w.x, w.y)) { issues.Add($"path leg through a wall ({px},{py})->({w.x},{w.y})"); break; } px = w.x; py = w.y; }
          if (Math.Abs(px - bx) > 0.01f || Math.Abs(py - by) > 0.01f) issues.Add("path doesn't end at the goal");
          if (issues.Count > 0) break;
        }
        Console.WriteLine((issues.Count == 0 ? "OK  " : "FIX ") + $"{name} ({W}x{H}, {free} open cells)" + string.Concat(issues.Select(i => "\n     - " + i)));
        bad += issues.Count;
      }
    }
    Console.WriteLine($"{rooms.Count} rooms, {pathsTried} paths checked, {bad} issue(s)");
  }
}
