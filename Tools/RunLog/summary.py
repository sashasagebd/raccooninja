#!/usr/bin/env python3
"""Summarise run logs written by Dev/RunLog.cs (RunLogs/*.jsonl).

Usage:
  python3 Tools/RunLog/summary.py                 # the newest log in RunLogs/
  python3 Tools/RunLog/summary.py a.jsonl b.jsonl # several runs: totals across them (stranger playtests)
  python3 Tools/RunLog/summary.py RunLogs/        # every log in a folder
  python3 Tools/RunLog/summary.py --last 5        # the 5 newest logs

Prints, per floor and per room: time spent, damage taken and who dealt it, deaths, fights (encounter set, fight
time, hits taken), then healing (heals vs time spent hurt with enough Ki to Focus), parries, kills and items
(offered / picked / skipped). Times are run seconds (they stop while a card pick or the pause menu is open).
"""
import json
import os
import sys
from collections import Counter, defaultdict

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def load(path):
    events = []
    with open(path, encoding="utf-8") as f:
        for n, line in enumerate(f, 1):
            line = line.strip()
            if not line:
                continue
            try:
                events.append(json.loads(line))
            except json.JSONDecodeError:
                print(f"  ({os.path.basename(path)} line {n}: not JSON, skipped; the game may have stopped mid-write)")
    return events


def room_key(name):
    """'Combat #4 (Canopy_Ledges, mirrored)' -> 'Canopy_Ledges'; keeps the type for rooms without a prefab name."""
    if "(" in name and name.endswith(")"):
        inner = name[name.index("(") + 1:-1]
        return inner.split(",")[0].strip()
    return name


def enemy_of(src):
    """'Enemy_Crow/shot' -> 'Enemy_Crow'."""
    return src.split("/")[0]


class Stats:
    def __init__(self):
        self.time = 0.0
        self.visits = 0
        self.dmg = 0
        self.hits = 0
        self.by_src = Counter()
        self.by_enemy = Counter()
        self.deaths = Counter()
        self.parries = 0
        self.kills = Counter()
        self.heals = 0
        self.fights = []          # (set, fight time, hits taken, " died" or "")
        self.hurt_time = 0.0      # seconds below max masks (samples)
        self.ki_ready_hurt = 0.0  # ... with Ki >= one Focus
        self.ki_full_hurt = 0.0   # ... with a full Ki bar


class Run:
    def __init__(self, path, events):
        self.path = path
        self.events = events
        start = next((e for e in events if e["ev"] == "run_start"), {})
        end = next((e for e in reversed(events) if e["ev"] == "run_end"), None)
        self.seed = start.get("seed", "?")
        self.date = start.get("date", "?")
        self.ki_max = start.get("ki_max", 99)
        # old logs (Focus heal) had a focus_cost; since the Dec 2026 auto-heal a full bar is the heal
        self.focus_cost = start.get("focus_cost", self.ki_max)
        self.result = end["result"] if end else "unfinished (no run_end: crashed or still open)"
        self.time = end["time"] if end else (events[-1]["t"] if events else 0)
        self.revives = end.get("revives", 0) if end else sum(1 for e in events if e["ev"] == "revive")
        self.kills = end.get("kills") if end else None


def analyse(runs):
    floors = defaultdict(Stats)
    rooms = defaultdict(Stats)
    room_type = {}
    room_floor = {}
    focus = Counter()
    other_heals = 0
    items = Counter()
    offers = Counter()          # source -> times opened
    offered = Counter()         # item -> times offered
    picked = Counter()
    skipped_offers = Counter()  # source -> skips
    rerolls = 0
    shinies = Counter()

    for run in runs:
        floor = 0
        room = None
        entered = None          # run time we entered the current room (None while dead)
        fight = None            # [set, start t, hits, enemies]
        last_offer_src = None
        prev_sample = None

        def leave(t):
            nonlocal entered
            if room is not None and entered is not None:
                d = max(0.0, t - entered)
                rooms[room].time += d
                floors[floor].time += d
            entered = None

        for e in run.events:
            ev, t = e["ev"], e["t"]
            if ev == "floor":
                leave(t)
                floor = e["index"]
                room = None
            elif ev == "room":
                leave(t)
                room = f"F{floor + 1} {room_key(e['room'])}"
                room_type[room] = e.get("type", "")
                room_floor[room] = floor
                rooms[room].visits += 1
                entered = t
            elif ev == "fight":
                fight = [e.get("set") or "-", t, 0, e.get("enemies", 0)]
            elif ev == "clear":
                if fight and room is not None:
                    rooms[room].fights.append((fight[0], t - fight[1] if fight[1] is not None else e.get("fight_time", 0), fight[2], ""))
                fight = None
            elif ev == "hurt":
                n = e.get("n", 1)
                src = e.get("src", "?")
                for s in (floors[floor], rooms[room] if room else None):
                    if s is None:
                        continue
                    s.dmg += n
                    s.hits += 1
                    s.by_src[src] += n
                    s.by_enemy[enemy_of(src)] += n
                if fight:
                    fight[2] += 1
            elif ev == "death":
                src = e.get("src", "?")
                floors[floor].deaths[src] += 1
                if room:
                    rooms[room].deaths[src] += 1
                    if fight:
                        rooms[room].fights.append((fight[0], t - fight[1], fight[2], " died"))
                        fight[1], fight[2] = None, 0  # a dev revive carries on with the same fight
                leave(t)
            elif ev == "revive":
                entered = t
                if fight and fight[1] is None:
                    fight[1] = t
            elif ev == "parry":
                floors[floor].parries += 1
                if room:
                    rooms[room].parries += 1
            elif ev == "kill":
                name = e.get("enemy", "?") + (" (elite)" if e.get("elite") else "")
                floors[floor].kills[name] += 1
                if room:
                    rooms[room].kills[name] += 1
            elif ev == "heal":
                floors[floor].heals += e.get("n", 1)
                if room:
                    rooms[room].heals += e.get("n", 1)
                if not e.get("focus"):
                    other_heals += e.get("n", 1)
            elif ev in ("focus", "ki_heal"):
                focus["done"] += 1
                if ev == "ki_heal":
                    other_heals -= 1  # its "heal" line counted it as other
            elif ev == "focus_cancel":
                focus["cancelled"] += 1
            elif ev == "sample":
                dt = 1.0 if prev_sample is None else min(2.0, max(0.0, t - prev_sample))
                prev_sample = t
                if e["masks"] < e["max"]:
                    for s in (floors[floor], rooms[room] if room else None):
                        if s is None:
                            continue
                        s.hurt_time += dt
                        if e["ki"] >= run.focus_cost:
                            s.ki_ready_hurt += dt
                        if e["ki"] >= run.ki_max - 0.5:
                            s.ki_full_hurt += dt
            elif ev == "offer":
                last_offer_src = e.get("source", "?")
                offers[last_offer_src] += 1
                for i in e.get("items", []):
                    offered[i] += 1
            elif ev == "reroll":
                rerolls += 1
                for i in e.get("items", []):
                    offered[i] += 1
            elif ev == "pick":
                picked[e.get("item", "?")] += 1
            elif ev == "skip":
                skipped_offers[last_offer_src or "?"] += 1
            elif ev == "item":
                items[e.get("item", "?")] += 1
            elif ev == "shiny":
                shinies["earned"] += e.get("n", 0)
            elif ev == "spend":
                shinies["spent"] += e.get("n", 0)
            elif ev == "run_end":
                leave(t)
        if run.events:
            leave(run.events[-1]["t"])

    return dict(floors=floors, rooms=rooms, room_type=room_type, room_floor=room_floor, focus=focus,
                other_heals=other_heals, items=items, offers=offers, offered=offered, picked=picked,
                skipped=skipped_offers, rerolls=rerolls, shinies=shinies)


def fmt_t(s):
    s = int(round(s))
    return f"{s // 60}:{s % 60:02d}"


def top(counter, n=3):
    return ", ".join(f"{k} {v}" for k, v in counter.most_common(n)) or "-"


def report(runs):
    a = analyse(runs)
    k = len(runs)
    per = f" (total over {k} runs)" if k > 1 else ""

    print(f"=== {k} run{'s' if k > 1 else ''}")
    for r in runs:
        print(f"  {os.path.basename(r.path)}: seed {r.seed}, {r.result}, {fmt_t(r.time)}, revives {r.revives}"
              + (f", kills {r.kills}" if r.kills is not None else ""))

    print(f"\n=== Floors{per}")
    print(f"  {'floor':<6}{'time':>7}{'dmg':>5}{'hits':>5}{'death':>6}{'heal':>5}{'parry':>6}  top damage (by enemy)")
    for f in sorted(a["floors"]):
        s = a["floors"][f]
        print(f"  F{f + 1:<5}{fmt_t(s.time):>7}{s.dmg:>5}{s.hits:>5}{sum(s.deaths.values()):>6}{s.heals:>5}"
              f"{s.parries:>6}  {top(s.by_enemy)}")
        if s.deaths:
            print(f"        deaths: {top(s.deaths, 5)}")

    print(f"\n=== Rooms{per} (in visit order per floor; corridors folded into one line per floor)")
    print(f"  {'room':<34}{'type':<10}{'time':>7}{'dmg':>5}{'death':>6}  fights (set: time, hits)  top damage")
    rooms = a["rooms"]
    order = sorted(rooms, key=lambda r: a["room_floor"][r])
    corridors = defaultdict(Stats)
    for r in order:
        s = rooms[r]
        if a["room_type"].get(r) == "Corridor":
            c = corridors[a["room_floor"][r]]
            c.time += s.time
            c.dmg += s.dmg
            c.by_src.update(s.by_src)
            c.deaths.update(s.deaths)
            continue
        fights = "; ".join(f"{st}: {ft:.0f}s, {h}{end}" for st, ft, h, end in s.fights) or "-"
        print(f"  {r[:33]:<34}{a['room_type'].get(r, '')[:9]:<10}{fmt_t(s.time):>7}{s.dmg:>5}"
              f"{sum(s.deaths.values()):>6}  {fights}  {top(s.by_src, 2) if s.dmg else ''}")
    for f, c in sorted(corridors.items()):
        print(f"  {'F' + str(f + 1) + ' corridors':<34}{'Corridor':<10}{fmt_t(c.time):>7}{c.dmg:>5}"
              f"{sum(c.deaths.values()):>6}  -  {top(c.by_src, 2) if c.dmg else ''}")

    print(f"\n=== Damage sources{per} (masks lost; 'Enemy/part' = that attack)")
    total = Counter()
    for s in a["floors"].values():
        total.update(s.by_src)
    for src, n in total.most_common(12):
        print(f"  {n:>4}  {src}")

    print(f"\n=== Healing{per}")
    hurt = sum(s.hurt_time for s in a["floors"].values())
    ready = sum(s.ki_ready_hurt for s in a["floors"].values())
    full = sum(s.ki_full_hurt for s in a["floors"].values())
    heals = sum(s.heals for s in a["floors"].values())
    print(f"  masks healed {heals} (Ki heals {a['focus']['done']}, other {a['other_heals']}), "
          f"Focus cancelled {a['focus']['cancelled']}")
    print(f"  time below max masks {fmt_t(hurt)}; of that with Ki for a heal {fmt_t(ready)}"
          f" ({100 * ready / hurt:.0f}%), with Ki full {fmt_t(full)}" if hurt else "  never below max masks")
    for f in sorted(a["floors"]):
        s = a["floors"][f]
        if s.hurt_time:
            print(f"    F{f + 1}: hurt {fmt_t(s.hurt_time)}, Ki ready {fmt_t(s.ki_ready_hurt)}, "
                  f"Ki full {fmt_t(s.ki_full_hurt)}, healed {s.heals}")

    print(f"\n=== Kills{per}")
    kills = Counter()
    for s in a["floors"].values():
        kills.update(s.kills)
    print("  " + (top(kills, 20) if kills else "-"))

    print(f"\n=== Items{per}")
    for src, n in a["offers"].most_common():
        print(f"  offers from '{src}': {n}, skipped {a['skipped'][src]}")
    if a["rerolls"]:
        print(f"  rerolls: {a['rerolls']}")
    print(f"  picked: {top(a['picked'], 30)}")
    never = [i for i, _ in a["offered"].most_common() if a["picked"][i] == 0]
    if never:
        listed = ", ".join(f"{i} ({a['offered'][i]}x)" for i in never[:15])
        print(f"  offered, never picked: {listed}")
    other = a["items"] - a["picked"]
    if other:
        print(f"  gained another way (shop pickups, smithed, ...): {top(other, 20)}")
    print(f"  shinies earned {a['shinies']['earned']}, spent {a['shinies']['spent']}")


def main(argv):
    paths = []
    last = None
    args = list(argv)
    if "--last" in args:
        i = args.index("--last")
        last = int(args[i + 1])
        del args[i:i + 2]
    folder = os.path.join(ROOT, "RunLogs")
    for a in args:
        if os.path.isdir(a):
            paths += [os.path.join(a, f) for f in os.listdir(a) if f.endswith(".jsonl")]
        else:
            paths.append(a)
    if not args:
        if not os.path.isdir(folder):
            sys.exit(f"No logs: {folder} doesn't exist yet (play a run in the editor first).")
        paths = [os.path.join(folder, f) for f in os.listdir(folder) if f.endswith(".jsonl")]
        paths.sort()
        paths = paths[-(last or 1):]
    elif last:
        paths = sorted(paths)[-last:]
    if not paths:
        sys.exit("No .jsonl run logs found.")
    runs = [Run(p, load(p)) for p in sorted(paths)]
    report(runs)


if __name__ == "__main__":
    main(sys.argv[1:])
