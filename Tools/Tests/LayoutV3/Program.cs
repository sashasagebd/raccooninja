using System; using System.Collections.Generic; using System.Linq; using Raccooninja;
class P {
  static List<TemplateV3> Templates(int seed) {
    var rng = new Random(seed); var list = new List<TemplateV3>();
    var sizes = new (int cw,int ch)[]{(1,1),(2,1),(1,2),(2,2),(1,3)};
    foreach (var (cw,ch) in sizes) for (int v=0; v<3; v++) {
      var t = new TemplateV3{ W=cw*24, H=ch*16 }; int door=0;
      IEnumerable<int> Two() => new[]{0,1,2}.OrderBy(_=>rng.Next()).Take(2).ToList();
      for (int cy=0; cy<ch; cy++) foreach (int s in Two()) { int yb=(ch-1-cy)*16+1+5*s; t.Exits.Add(new ExitV3{Side=Side.Left,A=yb,Len=3,Door=door++}); }
      for (int cy=0; cy<ch; cy++) foreach (int s in Two()) { int yb=(ch-1-cy)*16+1+5*s; t.Exits.Add(new ExitV3{Side=Side.Right,A=yb,Len=3,Door=door++}); }
      for (int cx=0; cx<cw; cx++) { t.Exits.Add(new ExitV3{Side=Side.Up,A=cx*24+10,Len=4,Reachable=false,Door=door++});
        foreach (int s in Two()) t.Exits.Add(new ExitV3{Side=Side.Down,A=cx*24+3+7*s,Len=4,Door=door++}); }
      // some high side doors are gated (need an ability): only a secret room may be led through them
      foreach (var e in t.Exits) if ((e.Side==Side.Left||e.Side==Side.Right) && (e.A-1)%16==10 && rng.Next(3)==0) { e.Reachable=false; e.Needs=MoveNeed.DoubleJump; }
      list.Add(t);
    }
    // the dedicated 1x1 secret nook (floor-level doors on both sides)
    { var t = new TemplateV3{W=24,H=16,Allowed=RoomTypeMask.Secret}; t.Exits.Add(new ExitV3{Side=Side.Left,A=1,Len=3,Door=0}); t.Exits.Add(new ExitV3{Side=Side.Right,A=1,Len=3,Door=1}); list.Add(t); }
    // tall hand-made-style rooms: 16x24 and 16x48
    foreach (int h in new[]{24,48}) { var t = new TemplateV3{W=16,H=h}; int d=0;
      for (int yb=1; yb+3<=h-1; yb+=5) { t.Exits.Add(new ExitV3{Side=Side.Left,A=yb,Len=3,Door=d++}); t.Exits.Add(new ExitV3{Side=Side.Right,A=yb,Len=3,Door=d++}); }
      t.Exits.Add(new ExitV3{Side=Side.Up,A=6,Len=4,Reachable=false,Door=d++}); t.Exits.Add(new ExitV3{Side=Side.Down,A=6,Len=4,Door=d++}); list.Add(t); }
    return list;
  }
  /// <summary>Real rooms exported from the project ("T name W H" then "E side A len reachable" lines; side 1 up 2 down 4 left 8 right).</summary>
  static readonly Dictionary<TemplateV3,string> Names = new();
  static List<TemplateV3> FromFile(string path) {
    var list = new List<TemplateV3>(); TemplateV3 t = null; int d = 0;
    foreach (var line in System.IO.File.ReadAllLines(path)) {
      var p = line.Split(' ');
      if (p[0]=="T") {
        t = new TemplateV3{ W=int.Parse(p[2]), H=int.Parse(p[3]), Idea=p[1], Weight=3f, CanMirror=true };
        // optional: weight, allowed mask, idea text (exact in-game picks need the real values)
        if (p.Length > 4) t.Weight = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture);
        if (p.Length > 5) t.Allowed = (RoomTypeMask)int.Parse(p[5]);
        if (p.Length > 6) t.Idea = string.Join(" ", p.Skip(6));
        Names[t] = p[1]; list.Add(t); d=0; }
      else if (p[0]=="M") t.CanMirror = p[1]=="1"; // "M 0": symmetric, the game doesn't mirror it
      else if (p[0]=="F") t.Finished = true;        // one of the user's finished rooms
      else if (p[0]=="X") t.FightsHere = false;     // no encounter set can spawn on this floor
      else if (p[0]=="E") t.Exits.Add(new ExitV3{ Side=(Side)int.Parse(p[1]), A=int.Parse(p[2]), Len=int.Parse(p[3]), Reachable=p[4]=="1", Needs=p.Length>5?(MoveNeed)int.Parse(p[5]):MoveNeed.None, Role=p.Length>6?(DoorRole)int.Parse(p[6]):DoorRole.Any, Door=d++ });
    }
    // the game also uses asymmetric rooms flipped (MIRROR=0 to turn off, like FloorConfig.mirrorRooms)
    if (Environment.GetEnvironmentVariable("MIRROR") != "0") {
      int n0 = list.Count; FloorLayoutGeneratorV3.AddMirrors(list);
      for (int i = n0; i < list.Count; i++) Names[list[i]] = Names[list[i].Original] + "(m)";
    }
    return list;
  }
  /// <summary>One Canopy run's floor settings, as RunManager + the FloorConfigs build them (room counts from ROOMCOUNTS).</summary>
  static int[] RoomCounts() => (Environment.GetEnvironmentVariable("ROOMCOUNTS") ?? "6,8,10").Split(',').Select(int.Parse).ToArray();
  static LayoutSettingsV3 FloorSettings(int[] counts, int floorIndex, int bathFloor, HashSet<object> seen) {
    var s = LayoutSettingsV3.Default(counts[floorIndex]);
    s.IncludeShop = floorIndex > 0; s.UseZones = false; s.OutsideChance = 0.5f; s.ShinyChance = 0.3f; s.EnemyChance = 0.2f;
    s.IncludeBath = bathFloor == floorIndex;
    s.SeenThisRun = Environment.GetEnvironmentVariable("HISTORY") == "0" ? null : seen;
    return s;
  }
  static void Dump(LayoutV3 L, string path) {
    var sb=new System.Text.StringBuilder();
    foreach (var r in L.Rooms) sb.AppendLine($"R {r.X} {r.Y} {r.T.W} {r.T.H} {r.Type} {(r.OnPath?1:0)}");
    foreach (var c in L.Corridors) { foreach (var i in c.Interior) sb.AppendLine($"I {i.x} {i.y} {i.w} {i.h} {c.Kind}");
      foreach (var i in c.Solids) sb.AppendLine($"S {i.x} {i.y} {i.w} {i.h}"); foreach (var i in c.Ropes) sb.AppendLine($"P {i.x} {i.y} {i.w} {i.h}");
      foreach (var i in c.Thorns) sb.AppendLine($"T {i.x} {i.y} {i.w} {i.h}"); }
    foreach (var r in L.Rooms) foreach (var e in r.T.Exits) if (r.Used.Contains(e)) {
      int x=r.X,y=r.Y; if(e.Side==Side.Left){y+=e.A;} else if(e.Side==Side.Right){x+=r.T.W-1;y+=e.A;} else if(e.Side==Side.Down){x+=e.A;} else {x+=e.A;y+=r.T.H-1;}
      sb.AppendLine($"E {x} {y} {(e.Side==Side.Left||e.Side==Side.Right?1:e.Len)} {(e.Side==Side.Left||e.Side==Side.Right?e.Len:1)} {(r==L.Exit&&e==r.FloorExit?"hole":"door")}"); }
    System.IO.File.WriteAllText(path, sb.ToString());
  }
  static void Main() {
    for (int k=0;k<3;k++){ var s0=LayoutSettingsV3.Default(10); s0.IncludeShop=true; s0.IncludeBath=k==1; var L0=FloorLayoutGeneratorV3.Generate(s0, Templates(k), Templates(k), new Random(100+k)); Dump(L0, $"map{k}.txt"); }
    if (Environment.GetEnvironmentVariable("DUMP_ONLY")=="1") return;
    string repro = Environment.GetEnvironmentVariable("REPRO");
    if (repro != null) {
      // Rebuild one in-game floor: REPRO=<run seed>,<floor index>,<rooms file> (rooms in the FloorConfig's order).
      var a = repro.Split(','); int runSeed=int.Parse(a[0]), floorIndex=int.Parse(a[1]);
      var real = FromFile(a[2]);
      var bathRng = new Random(unchecked(runSeed * 31 + 7)); int bathFloor = bathRng.Next(1, 3); // one level of 3 floors
      // floors avoid rooms used earlier in the run, so the earlier floors are rebuilt first
      var counts = RoomCounts(); var seen = new HashSet<object>(); LayoutV3 L = null;
      for (int f = 0; f <= floorIndex; f++) {
        L = FloorLayoutGeneratorV3.Generate(FloorSettings(counts, f, bathFloor, seen), real, real, new Random(unchecked(runSeed + f * 7919)));
        foreach (var r in L.Rooms) seen.Add(r.T.Key);
      }
      Dump(L, "repro.txt");
      foreach (var r in L.Rooms) Console.WriteLine($"room {r.Id} {(Names.TryGetValue(r.T, out var nm) ? nm : r.T.Idea)} {r.Type} at {r.X},{r.Y} size {r.T.W}x{r.T.H}");
      foreach (var c in L.Corridors) Console.WriteLine($"corridor {c.Kind} {c.A.Id}->{c.B.Id} bounds {c.Bounds.x},{c.Bounds.y} {c.Bounds.w}x{c.Bounds.h} twoWay {c.TwoWay} ropes {c.Ropes.Count}");
      return;
    }
    string pathRuns = Environment.GetEnvironmentVariable("PATHRUNS");
    if (pathRuns != null) {
      // Fixed-path runs (Dec 2026): PATHRUNS=<floor 1 file>,<floor 2 file>,... (one export per FloorConfig, so finished
      // rooms, per-floor encounter sets and In/Out doors match). Fights per floor 3,4,5… (PATHFIGHTS=), shop from floor 2,
      // the bath on one floor after the first, run-wide repeat avoidance. Reports how often each room is used, by role.
      var files = pathRuns.Split(','); var floors = files.Select(FromFile).ToList();
      var fightsPer = (Environment.GetEnvironmentVariable("PATHFIGHTS") ?? "3,4,5").Split(',').Select(int.Parse).ToArray();
      int N=3000, nulls=0, ignored=0; var use = new Dictionary<string, Dictionary<RoomType,int>>(); var perFloor = new Dictionary<string,int[]>();
      for (int run=0; run<N; run++) {
        var rng0 = new Random(run * 31 + 7); int bathFloor = floors.Count > 1 ? rng0.Next(1, floors.Count) : -1;
        var seen = new HashSet<object>();
        for (int f=0; f<floors.Count; f++) {
          var s = LayoutSettingsV3.Default(6 + 2 * f); s.PathFights = fightsPer[Math.Min(f, fightsPer.Length - 1)];
          s.IncludeShop = f > 0; s.IncludeBath = f == bathFloor; s.SeenThisRun = seen;
          var L = FloorLayoutGeneratorV3.Generate(s, floors[f], floors[f], new Random(unchecked(run * 7 + f * 7919)));
          if (L==null) { nulls++; continue; } if (L.DoorRolesIgnored) ignored++;
          foreach (var r in L.Rooms) {
            seen.Add(r.T.Key); string nm = Names[r.T.Original ?? r.T];
            if (!use.TryGetValue(nm, out var byRole)) use[nm] = byRole = new Dictionary<RoomType,int>();
            byRole.TryGetValue(r.Type, out int k); byRole[r.Type] = k + 1;
            if (!perFloor.TryGetValue(nm, out var pf)) perFloor[nm] = pf = new int[floors.Count]; pf[f]++;
          }
        }
      }
      Console.WriteLine($"Fixed-path runs ({N}, {floors.Count} floors, fights {string.Join("/", fightsPer.Take(floors.Count))}): unsolvable floors {nulls}, floors ignoring In/Out {ignored}");
      Console.WriteLine($"  {"room",-24} {"per run",7}  {string.Join(" ", Enumerable.Range(1, floors.Count).Select(i => $"F{i}".PadLeft(5)))}   roles");
      var allNames = floors.SelectMany(fl => fl.Where(t => !t.Mirrored).Select(t => Names[t])).Distinct();
      foreach (var nm in allNames.OrderByDescending(n => use.TryGetValue(n, out var b) ? b.Values.Sum() : 0)) {
        use.TryGetValue(nm, out var b); perFloor.TryGetValue(nm, out var pf); int tot = b?.Values.Sum() ?? 0;
        string fin = floors.Any(fl => fl.Any(t => Names[t] == nm && t.Finished)) ? "*" : " ";
        Console.WriteLine($"  {fin}{nm,-23} {tot/(double)N,7:F2}  {string.Join(" ", Enumerable.Range(0, floors.Count).Select(i => ((pf?[i] ?? 0)/(double)N).ToString("F2").PadLeft(5)))}   " +
                          (b == null ? "never" : string.Join(", ", b.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value/(double)N:F2}"))));
      }
      return;
    }
    string runsFile = Environment.GetEnvironmentVariable("RUNS");
    if (runsFile != null) {
      // Whole runs (floors 6/8/10 by default): how often a room shows up twice in one run, and how much is mirrored.
      var real = FromFile(runsFile); var counts = RoomCounts(); int N=3000, nulls=0, cleanRuns=0, mirrored=0, rooms=0;
      double repeats=0, distinct=0; var perRoom = new Dictionary<string,int>();
      for (int run=0; run<N; run++) {
        int bathFloor = new Random(run * 31 + 7).Next(1, 3); var seen = new HashSet<object>(); var count = new Dictionary<object,int>();
        for (int f=0; f<counts.Length; f++) {
          var L = FloorLayoutGeneratorV3.Generate(FloorSettings(counts, f, bathFloor, seen), real, real, new Random(unchecked(run * 7 + f * 7919)));
          if (L==null) { nulls++; continue; }
          foreach (var r in L.Rooms) {
            seen.Add(r.T.Key); count.TryGetValue(r.T.Key, out int c); count[r.T.Key]=c+1; rooms++; if (r.T.Mirrored) mirrored++;
            string nm = Names[r.T.Original ?? r.T]; perRoom.TryGetValue(nm, out int k); perRoom[nm]=k+1; }
        }
        int rep = count.Values.Sum(v => v - 1); repeats += rep; distinct += count.Count; if (rep == 0) cleanRuns++;
      }
      Console.WriteLine($"Runs ({N}, floors {string.Join("/", counts)}, {real.Count(t=>!t.Mirrored)} rooms, history {(Environment.GetEnvironmentVariable("HISTORY")=="0"?"off":"on")}): " +
                        $"unsolvable floors {nulls}, distinct rooms/run {distinct/N:F1}, repeats/run {repeats/N:F2}, runs with no repeat {100.0*cleanRuns/N:F0}%, mirrored {100.0*mirrored/rooms:F0}%");
      Console.WriteLine("  rooms per run: "+string.Join(", ", perRoom.OrderByDescending(k=>k.Value).Select(k=>$"{k.Key.Replace("Mock_","").Replace("Canopy_","")} {k.Value/(double)N:F2}")));
      return;
    }
    string roomsFile = Environment.GetEnvironmentVariable("ROOMS");
    if (roomsFile != null) {
      // Real-room mode: 10,000 Canopy floors from the project's own rooms (see the README for exporting them).
      var real = FromFile(roomsFile); int N=10000, nulls=0, bad=0; var use=new Dictionary<string,int>(); var exitUse=new Dictionary<string,int>(); var corKinds=new Dictionary<CorridorKind,int>();
      var sw=System.Diagnostics.Stopwatch.StartNew();
      for (int seed=0; seed<N; seed++) {
        var s = LayoutSettingsV3.Default(9); s.IncludeShop=true; s.IncludeBath=seed%3==0;
        var L = FloorLayoutGeneratorV3.Generate(s, real, real, new Random(seed));
        if (L==null) { nulls++; continue; }
        if (L.Exit.FloorExit==null || !L.Rooms.Any(r=>r.Type==RoomType.Treasure) || !L.Rooms.Any(r=>r.Type==RoomType.Shop)) bad++;
        foreach (var r in L.Rooms) { use.TryGetValue(r.T.Idea, out int n); use[r.T.Idea]=n+1; }
        exitUse.TryGetValue(L.Exit.T.Idea, out int e); exitUse[L.Exit.T.Idea]=e+1;
        foreach (var c in L.Corridors) { corKinds.TryGetValue(c.Kind, out int k); corKinds[c.Kind]=k+1; }
      }
      Console.WriteLine($"Real rooms ({real.Count}): unsolvable {nulls}/{N}, missing exit/treasure/shop {bad}, {sw.ElapsedMilliseconds/(double)N:F2} ms/floor");
      Console.WriteLine("  room use per floor: "+string.Join(", ", use.OrderByDescending(k=>k.Value).Select(k=>$"{k.Key} {k.Value/(double)(N-nulls):F2}")));
      int corTotal=corKinds.Values.Sum(); int ok=N-nulls;
      Console.WriteLine("  corridors per floor: "+string.Join(", ", corKinds.OrderBy(k=>k.Key).Select(k=>$"{k.Key} {k.Value/(double)ok:F2} ({100.0*k.Value/corTotal:F0}%)")));
      Console.WriteLine("  exit room: "+string.Join(", ", exitUse.OrderByDescending(k=>k.Value).Select(k=>$"{k.Key} {100.0*k.Value/(N-nulls):F0}%")));
      return;
    }
    foreach (var (name, rooms, zones, fights) in new[]{("Canopy",9,false,0),("Trunk",11,true,0),("Canopy fixed",0,false,-1)}) {
      int N=10000, fails=0, nulls=0; double totalRooms=0, area=0; var kinds=new Dictionary<CorridorKind,int>(); int shinies=0, enemies=0, ropes=0, gatedSecrets=0;
      var roleCount=new Dictionary<RoomType,int>(); var sw=System.Diagnostics.Stopwatch.StartNew();
      int fallbacks=0, finishedUsed=0, slotRooms=0, roled=0, roledPlaced=0, mirroredPlaced=0, rolesIgnored=0;
      for (int seed=0; seed<N; seed++) {
        var temps = Templates(seed % 50);
        var s = LayoutSettingsV3.Default(rooms); s.IncludeShop=true; s.IncludeBath=true; s.UseZones=zones;
        // fixed path (Dec 2026): 3/4/5 fights; some rooms finished, some with no set usable on this floor
        if (fights < 0) {
          s.PathFights = 3 + seed % 3; s.IncludeShop = seed % 3 != 0; s.IncludeBath = seed % 3 == 1;
          var trng = new Random(seed); foreach (var t in temps) { t.Finished = trng.Next(3) == 0; t.FightsHere = trng.Next(5) != 0; }
          // door roles: half the rooms get an In door (a reachable side door) and an Out door (side or bottom); flips allowed
          foreach (var t in temps.ToList()) {
            if (t.Allowed == RoomTypeMask.Secret || trng.Next(2) == 0) continue;
            var sides = t.Exits.Where(e => (e.Side==Side.Left||e.Side==Side.Right) && e.Reachable).ToList();
            var outs = t.Exits.Where(e => e.Side!=Side.Up && e.Reachable).ToList();
            if (sides.Count == 0) continue;
            var inn = sides[trng.Next(sides.Count)]; inn.Role = DoorRole.In;
            outs.Remove(inn); if (outs.Count > 0) outs[trng.Next(outs.Count)].Role = DoorRole.Out;
            t.CanMirror = true; roled++;
          }
          FloorLayoutGeneratorV3.AddMirrors(temps);
        }
        var L = FloorLayoutGeneratorV3.Generate(s, temps, temps, new Random(seed));
        if (L==null) { nulls++; continue; }
        string err=null;
        totalRooms += L.Rooms.Count; area += (double)L.Bounds.w*L.Bounds.h;
        foreach (var r in L.Rooms) { roleCount.TryGetValue(r.Type, out int n); roleCount[r.Type]=n+1; }
        // rooms don't overlap
        for (int i=0;i<L.Rooms.Count;i++) for (int j=i+1;j<L.Rooms.Count;j++) if (L.Rooms[i].Rect.Grow(1).Overlaps(L.Rooms[j].Rect)) err="rooms touch/overlap";
        if (L.Entry != null) {
          // the entry chute (Dec 2026): straight up from the start room's ceiling door, clear of every room and corridor
          var e = L.Entry;
          if (e.A != L.Start || e.ExitA.Side != Side.Up || !L.Start.Used.Contains(e.ExitA)) err = "entry chute not on the start's ceiling door";
          foreach (var r in L.Rooms) if (e.Bounds.Overlaps(r.Rect) && r != L.Start) err = "entry chute inside a room";
          foreach (var o in L.Corridors) if (o != e) foreach (var it in o.Interior) if (e.Bounds.Overlaps(it)) err = "entry chute overlaps a corridor";
        }
        foreach (var c in L.Corridors) {
          if (c == L.Entry) continue;
          // gated doors only ever lead to a secret room (never the path, never a required room)
          if (c.Gated) { gatedSecrets++; if (!c.ExitA.Gated || c.B.Type!=RoomType.Secret || c.B.OnPath) err="gated link not into a secret room"; }
          else if (c.ExitA.Gated) err="gated door used for a non-secret link";
          if (!(c.A.OnPath && c.B.OnPath) && c.ExitB.Gated) err="branch entered through a gated door";
          kinds.TryGetValue(c.Kind, out int k); kinds[c.Kind]=k+1; if (c.HasShinies) shinies++; if (c.HasEnemy) enemies++; ropes += c.Ropes.Count;
          foreach (var r in L.Rooms) foreach (var it in c.Interior) if (it.Overlaps(r.Rect)) err=$"corridor interior inside room {r.Id}";
          foreach (var r in L.Rooms) if (r!=c.A && r!=c.B && c.Bounds.Overlaps(r.Rect)) err="corridor walls inside another room";
          foreach (var o in L.Corridors) if (o!=c) foreach (var it in o.Interior) if (c.Bounds.Overlaps(it)) err="corridors overlap";
          // ends meet the exits
          bool Meets(RoomV3 room, ExitV3 e) {
            int x0,y0; if (e.Side==Side.Left){x0=room.X-1;y0=room.Y+e.A;} else if (e.Side==Side.Right){x0=room.X+room.T.W;y0=room.Y+e.A;}
            else if (e.Side==Side.Down){x0=room.X+e.A;y0=room.Y-1;} else {x0=room.X+e.A;y0=room.Y+room.T.H;}
            return c.Interior.Any(it=>it.Contains(x0,y0));
          }
          if (!Meets(c.A,c.ExitA) || !Meets(c.B,c.ExitB)) err="corridor doesn't meet its exits";
          // every side-to-side corridor must work both ways (Nov 28): shafts have a rope from the low floor up to a plank
          // at the high floor; stepped tunnels step at most 3 (a jump + mantle); hazard tunnels are flat
          if (c.Kind!=CorridorKind.Drop) {
            int fa=c.A.Y+c.ExitA.A, fb=c.B.Y+c.ExitB.A, lo=Math.Min(fa,fb), hi=Math.Max(fa,fb);
            if (!c.TwoWay) err="side corridor one-way";
            if (c.Kind==CorridorKind.Shaft) {
              if (c.Ropes.Count==0) err="shaft without rope";
              foreach (var rp in c.Ropes) {
                if (rp.y!=lo) err="shaft rope doesn't start at the low floor";
                if (!c.Planks.Any(pk => pk.y + 1 == rp.yMax && pk.y + 1 == hi && rp.x >= pk.x && rp.x < pk.xMax)) err="shaft rope doesn't reach a plank at the high floor";
              }
            }
            if (c.Kind==CorridorKind.Tunnel && hi-lo>3) err=$"tunnel step {hi-lo} too tall to climb back";
          }
          if (c.B.OnPath && c.A.OnPath) {
            if (c.Kind!=CorridorKind.Drop) { int fa=c.A.Y+c.ExitA.A, fb=c.B.Y+c.ExitB.A; if (fb>fa) err="main path goes up"; }
          } else {
            if (!c.TwoWay) err="branch corridor one-way";
            if (!c.ExitB.Reachable || (!c.ExitA.Reachable && !c.Gated)) err="branch exit unreachable";
            if (c.Kind==CorridorKind.Shaft && c.Ropes.Count==0) err="branch shaft without rope";
            // a rope must end at a plank you can climb onto (a rope ending in open air left players stuck, Nov 28)
            foreach (var rp in c.Ropes) if (!c.Planks.Any(pk => pk.y + 1 == rp.yMax && rp.x >= pk.x && rp.x < pk.xMax)) err="rope doesn't end at a plank";
          }
        }
        if (L.Exit.FloorExit==null || L.Exit.FloorExit.Side!=Side.Down) err="no floor exit";
        if (!L.Rooms.Any(r=>r.Type==RoomType.Treasure)) err="no treasure";
        if (s.IncludeShop && !L.Rooms.Any(r=>r.Type==RoomType.Shop && r.T.IsSmall)) err="no small shop";
        if (s.IncludeBath && !L.Rooms.Any(r=>r.Type==RoomType.Bath)) err="no bath";
        if (s.PathFights > 0) {
          var path = L.Path.Select(r=>r.Type).ToList();
          if (path.Count != s.PathFights + 2 || path[0]!=RoomType.Start || path[^1]!=RoomType.Exit || path.Skip(1).Take(s.PathFights).Any(t=>t!=RoomType.Combat))
            err = "fixed path isn't start, " + s.PathFights + " fights, exit: " + string.Join(",", path);
          if (L.Rooms.Any(r=>r.Type==RoomType.Traversal)) err="traversal room on a fixed path";
          if (L.Rooms.Any(r=>r.Type==RoomType.Combat && !r.OnPath)) err="branch fight on a fixed path";
          if (!L.Rooms.Any(r=>r.Type==RoomType.Challenge)) err="no challenge room";
          if (L.Rooms.Any(r=>(r.Type==RoomType.Combat||r.Type==RoomType.Challenge) && !r.T.FightsHere)) err="fight in a room with no usable set";
          // finished first: a mock-up only when every finished room allowed for that role was already on the floor or didn't fit
          foreach (var r in L.Rooms) { slotRooms++; if (r.Fallback) fallbacks++; else finishedUsed++;
            if (r.T.HasIn || r.T.HasOut) { roledPlaced++; if (r.T.Mirrored) mirroredPlaced++; } }
          // door roles: the path leaves through Out and enters through In; branches never use an Out door
          if (L.DoorRolesIgnored) rolesIgnored++;
          else foreach (var c in L.Corridors) {
            if (c == L.Entry) continue;
            bool pathLink = c.A.OnPath && c.B.OnPath;
            if (pathLink && c.A.T.HasOut && c.ExitA.Role != DoorRole.Out) err = "path left a room through a non-Out door";
            if (!pathLink && c.ExitA.Role == DoorRole.Out) err = "branch took an Out door";
            if (c.B.T.HasIn && c.ExitB.Role != DoorRole.In) err = "room entered through a non-In door";
          }
          if (!L.DoorRolesIgnored && L.Exit.T.HasOut && L.Exit.FloorExit.Role != DoorRole.Out) err = "floor hole isn't the exit room's Out door";
        }
        if (err!=null && fails++<6) Console.WriteLine($"{name} seed {seed}: {err}");
      }
      int ok=N-nulls; int totalCor = kinds.Values.Sum();
      Console.WriteLine($"{name}: failures {fails}, unsolvable {nulls}/{N}, rooms avg {totalRooms/ok:F1}, map area avg {area/ok:F0} tiles, {sw.ElapsedMilliseconds/(double)N:F2} ms/floor");
      Console.WriteLine("  corridors: "+string.Join(", ", kinds.Select(k=>$"{k.Key} {100.0*k.Value/totalCor:F0}%"))+$", shinies {shinies}, enemies {enemies}, ropes {ropes}, gated secrets {gatedSecrets/(double)ok:F2}/floor");
      Console.WriteLine("  roles/floor: "+string.Join(", ", roleCount.OrderBy(k=>k.Key).Select(k=>$"{k.Key} {k.Value/(double)ok:F2}")));
      if (slotRooms > 0) Console.WriteLine($"  fixed path: finished rooms in {100.0*finishedUsed/slotRooms:F0}% of slots (a third of the rooms are finished), mock-up fallbacks {fallbacks/(double)ok:F2}/floor");
      if (roledPlaced > 0) Console.WriteLine($"  door roles: {roledPlaced/(double)ok:F2} rooms with In/Out per floor, {100.0*mirroredPlaced/roledPlaced:F0}% of them flipped, floors that had to ignore roles {rolesIgnored}/{N}");
    }
  }
}
