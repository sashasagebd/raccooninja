#!/usr/bin/env python3
"""Export a FloorConfig's V3 rooms for the harness (ROOMS= / RUNS= modes).

Usage (from the repo root): python3 Tools/Tests/LayoutV3/export_rooms.py [Floor_1] > rooms_canopy.txt
Reads the floor asset's v2Templates (in order), each prefab's RoomTemplate2 (size, weight, allowed types, doors),
and writes `T name W H weight mask idea` + `E side A len reachable` lines (see Tools/README.md).
A room whose tiles + doors are left/right symmetric (mock-ups: from Tools/Rooms/rooms*.json) gets an `M 0` line:
the game doesn't mirror it. Hand rooms are assumed asymmetric (the game checks their tiles itself).
"""
import glob, json, os, re, sys

ROOT = os.path.join(os.path.dirname(__file__), '..', '..', '..')
floor = sys.argv[1] if len(sys.argv) > 1 else 'Floor_1'
asset = open(os.path.join(ROOT, f'Assets/_Project/Data/Floors/{floor}.asset')).read()
block = asset.split('v2Templates:')[1].split('v2OutsideTemplates:')[0]
guids = re.findall(r'guid: (\w+)', block)

by_guid = {}
for meta in glob.glob(os.path.join(ROOT, 'Assets/_Project/Prefabs/**/*.prefab.meta'), recursive=True):
    g = re.search(r'guid: (\w+)', open(meta).read()).group(1)
    by_guid[g] = meta[:-5]

layouts = {r['name']: r for f in ('rooms.json', 'rooms2.json') for r in json.load(open(os.path.join(ROOT, 'Tools/Rooms', f)))}

def symmetric(r):
    # tiles only, like the game's check: spawn (P), reward (R) and enemy markers (lowercase) don't count
    rows = [re.sub(r'[PRa-z]', ' ', row) for row in r['rows']]
    if any(row != row[::-1].translate(str.maketrans('<>', '><')) for row in rows): return False
    w = r['cells'][0]
    doors = {(d[0], d[1], d[2], d[3]) for d in r['doors']}
    flip = lambda d: ({'Left': 'Right', 'Right': 'Left'}.get(d[0], d[0]), w - 1 - d[1], d[2],
                      d[3] if d[0] in ('Left', 'Right') else 2 - d[3])
    return {flip(d) for d in doors} == doors

SIDE = {1: 'Up', 2: 'Down', 4: 'Left', 8: 'Right'}

# enemies unlocked on this floor (FloorConfig.enemyPrefabs + outsideEnemyPrefabs), for the fixed path's "can it fight here"
def guid_list(key):
    m = re.search(rf'\n  {key}:\n((?:  - [^\n]*\n)*)', asset)
    return set(re.findall(r'guid: (\w+)', m.group(1))) if m else set()
unlocked = guid_list('enemyPrefabs') | guid_list('outsideEnemyPrefabs')

def fights_here(y):
    # like FloorGenerator.MarkFixedPathRooms: no markers, or some set whose enemies are all unlocked (empty marker = ok)
    sets = {}
    for m in re.finditer(r'EnemySpawnMarker\n  enemy: \{fileID: \d+(?:, guid: (\w+))?[^\n]*\n(?:  [^\n]*\n)*?  set: ([^\n]*)', y):
        g, name = m.group(1), (m.group(2).strip() or 'A')
        sets.setdefault(name, []).append(g is None or not unlocked or g in unlocked)
    return not sets or any(all(v) for v in sets.values())
for g in guids:
    if g not in by_guid: print(f"skipping missing room {g}", file=sys.stderr); continue
    path = by_guid[g]; name = os.path.basename(path)[:-7]; y = open(path).read()
    tpl = y[y.index('allowedTypes:'):]
    num = lambda k: re.search(rf'\b{k}: (-?[\d.]+)', tpl).group(1)
    cells = tuple(int(v) for v in re.search(r'sizeInCells: \{x: (\d+), y: (\d+)\}', tpl).groups())
    cs = re.search(r'customSize: \{x: (\d+), y: (\d+)\}', tpl)
    W, H = (int(cs.group(1)), int(cs.group(2))) if cs and cs.group(1) != '0' else (cells[0] * 24, cells[1] * 16)
    mask = int(num('allowedTypes')); mask = 4095 if mask == -1 else mask
    print(f'T {name} {W} {H} {num("weight")} {mask} {name}')
    if name in layouts and symmetric(layouts[name]): print('M 0')
    if re.search(r'\n  finished: 1', tpl): print('F 1')
    if not fights_here(y): print('X 0')
    doors_txt = tpl[tpl.index('doors:'):tpl.index('enemyTypes:') if 'enemyTypes:' in tpl else None]
    for m in re.finditer(r'- cell: \{x: (\d+), y: (\d+)\}\s+side: (\d+)\s+slot: (\d+)\s+reachable: (\d)\s+blocker: [^\n]+\s+'
                         r'free: (\d)\s+opening:\s+serializedVersion: 2\s+x: ([-\d.]+)\s+y: ([-\d.]+)\s+width: ([-\d.]+)\s+height: ([-\d.]+)(?:\s+needs: (\d+))?(?:\s+role: (\d+))?', doors_txt):
        cx, cy, side, slot, reach, free = (int(v) for v in m.groups()[:6])
        ox, oy, ow, oh = (float(v) for v in m.groups()[6:10])
        needs = 0 if reach else int(m.group(11) or 0)
        if not free:  # DoorGeometry.Opening (room-local, y up; cell y counts from the top)
            bottom = (cells[1] - 1 - cy) * 16; left = cx * 24
            if side in (4, 8): ox, oy, ow, oh = (0 if side == 4 else W - 1), bottom + 1 + slot * 5, 1, 3.5
            else: ox, oy, ow, oh = left + 3 + slot * 7, (0 if side == 2 else H - 1), 4, 1
        a, ln = (round(oy), int(oh)) if side in (4, 8) else (round(ox), round(ow))
        print(f'E {side} {a} {ln} {reach} {needs} {m.group(12) or 0}')
