"""Reachability check for the hand-painted rooms (Prefabs/Rooms/<area>/Finished/**, Unused last), read straight from the prefab YAML.
Run from Tools/Rooms:  python3 hand_rooms.py [--map] [prefab ...]
Tilemaps (Solid, Hazards, Ropes; Decor and LockSpikes ignored) become the same letter grid the mock-up checker uses,
then reach.check runs from the player spawn and reports surfaces you can't reach (an enemy spawned there would
lock the fight). --map prints the grid with unreachable standing spots marked '?'.
"""
import glob, os, re, sys
from reach import check
from rooms import opening

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
TILES = os.path.join(ROOT, 'Assets/_Project/Art/Canopy/RoomTiles')
LETTER = {'Wall': '#', 'Floor': '=', 'Ceiling': '^', 'Bark': 'B', 'Wood': 'W', 'LogEnd': 'L', 'SpikeTrap': 'T',
          'Platform': '-', 'Mushroom': 'M', 'Plank': '_', 'Rope': '|', 'PogoOrb': 'O', 'Thorns': 'X', 'Sap': '~',
          'WindUp': 'A', 'StairUp': '/', 'StairDown': '\\',
          # solid ramps (Dec 2026): a wedge you walk up; the checker treats each ramp cell as a one-tile step
          'LeafRampUp': '#', 'LeafRampDown': '#', 'BarkRampUp': '#', 'BarkRampDown': '#',
          # live blocks (Dec 2026): crumble = solid (it grows back), flip-leaf = platform, conveyors = floor,
          # thorn bud = a pogo target (like an orb, but down-slash only)
          'CrumbleBark': '#', 'FlipLeaf': '-', 'ConveyorLeft': '=', 'ConveyorRight': '=', 'ThornBud': 'O'}
LAYERS = ('Solid', 'Hazards', 'Ropes')


def tile_guids():
    out = {}
    for meta in glob.glob(os.path.join(TILES, 'Tile_*.asset.meta')):
        guid = re.search(r'guid: (\w+)', open(meta).read()).group(1)
        out[guid] = os.path.basename(meta)[5:-11]
    return out


def docs(text):
    """{fileID: (type, body)} for every YAML document in the prefab."""
    out = {}
    for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- |\Z)', text, re.S | re.M):
        out[m.group(2)] = (m.group(1), m.group(3))
    return out


class HandRoom:
    def __init__(s, path):
        text = open(path).read()
        d = docs(text)
        guids = tile_guids()
        s.name = os.path.basename(path)[:-7]
        size = re.search(r'sizeInCells: \{x: (\d+), y: (\d+)\}', text)
        s.cells = (int(size.group(1)), int(size.group(2)))
        custom = re.search(r'customSize: \{x: (\d+), y: (\d+)\}', text)
        s.W, s.H = (s.cells[0] * 24, s.cells[1] * 16)
        if custom and int(custom.group(1)) > 0: s.W, s.H = int(custom.group(1)), int(custom.group(2))
        s.g = [[' '] * s.W for _ in range(s.H)]
        names = {fid: re.search(r'm_Name: (.*)', body).group(1) for fid, (t, body) in d.items() if t == '1'}
        for fid, (t, body) in d.items():
            if t != '1839735485': continue                      # Tilemap
            go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body).group(1)
            if names.get(go) not in LAYERS: continue
            assets = re.findall(r'm_RefCount: \d+\n\s+m_Data: \{fileID: \d+, guid: (\w+)', body)
            for x, y, idx in re.findall(r'- first: \{x: (-?\d+), y: (-?\d+), z: 0\}\n\s+second:\n\s+serializedVersion: 2\n'
                                        r'\s+m_TileIndex: (\d+)', body):
                x, y, idx = int(x), int(y), int(idx)
                kind = guids.get(assets[idx]) if idx < len(assets) else None
                c = LETTER.get(kind)
                if c and 0 <= x < s.W and 0 <= y < s.H:
                    if c == '|' and s.g[y][x] == '_': c = '+'
                    if c in '|+' or s.g[y][x] == ' ': s.g[y][x] = c
        s.spawn_at = None
        # objects by name: player spawn, doors (open slots), enemy markers
        s.doors, s.spawns = [], []
        for fid, (t, body) in d.items():
            if t != '4': continue                               # Transform
            go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body).group(1)
            n = names.get(go, '')
            pos = re.search(r'm_LocalPosition: \{x: (-?[\d.e-]+), y: (-?[\d.e-]+)', body)
            px, py = int(float(pos.group(1))), int(float(pos.group(2)))
            if n == 'PlayerSpawn': s.spawn_at = (px, py)
            if n.startswith('FreePogoOrb') and 0 <= px < s.W and 0 <= py < s.H and s.g[py][px] == ' ':
                s.g[py][px] = 'O'                               # a free-placed orb counts as the orb tile it's over
            m = re.match(r'Door_(Left|Right|Up|Down)_(\d+)_(\d+)_s(\d+)$', n)
            if m: s.doors.append((m.group(1), int(m.group(2)), int(m.group(3)), int(m.group(4))))
            if re.match(r'Enemy_\d+$|EnemySpawn_', n) and 0 <= px < s.W and 0 <= py < s.H:
                s.spawns.append(('?', px, py, 1.0))

        if s.spawn_at:                                          # the spawn point floats a little: drop to the floor
            x, y = s.spawn_at
            while y > 1 and s.g[y - 1][x] in ' |': y -= 1
            s.g[y][x] = 'P'

    def rows(s): return [''.join(r) for r in reversed(s.g)]


def overlapping_doors(path):
    """Baked doors on one side whose openings overlap (a closed one's blocker would cover the open one: Nov 29)."""
    y = open(path).read()
    tpl = y[y.index('allowedTypes:'):]
    cells = tuple(int(v) for v in re.search(r'sizeInCells: \{x: (\d+), y: (\d+)\}', tpl).groups())
    cs = re.search(r'customSize: \{x: (\d+), y: (\d+)\}', tpl)
    W, H = (int(cs.group(1)), int(cs.group(2))) if cs and cs.group(1) != '0' else (cells[0] * 24, cells[1] * 16)
    doors_txt = tpl[tpl.index('doors:'):tpl.index('enemyTypes:') if 'enemyTypes:' in tpl else None]
    spans = []
    for m in re.finditer(r'- cell: \{x: (\d+), y: (\d+)\}\s+side: (\d+)\s+slot: (\d+)\s+reachable: (\d)\s+blocker: [^\n]+\s+'
                         r'free: (\d)\s+opening:\s+serializedVersion: 2\s+x: ([-\d.]+)\s+y: ([-\d.]+)\s+width: ([-\d.]+)\s+height: ([-\d.]+)', doors_txt):
        cx, cy, side, slot, _, free = (int(v) for v in m.groups()[:6])
        ox, oy, ow, oh = (float(v) for v in m.groups()[6:])
        if not free:
            bottom = (cells[1] - 1 - cy) * 16; left = cx * 24
            if side in (4, 8): oy, oh = bottom + 1 + slot * 5, 3.5
            else: ox, ow = left + 3 + slot * 7, 4
        lo, hi = (oy, oy + oh) if side in (4, 8) else (ox, ox + ow)
        spans.append((side, lo, hi))
    names = {1: 'top', 2: 'bottom', 4: 'left', 8: 'right'}
    out = []
    for i in range(len(spans)):
        for j in range(i + 1, len(spans)):
            a, b = spans[i], spans[j]
            if a[0] == b[0] and a[1] < b[2] - 0.01 and b[1] < a[2] - 0.01:
                out.append(f'two {names[a[0]]} doors overlap ({a[1]:g}-{a[2]:g} and {b[1]:g}-{b[2]:g}): turn one off and bake')
    return out


def gated_doors(path):
    """Baked gated side doors (reachable off, needs set) as (side, cells, needs) for reach.check."""
    y = open(path).read()
    tpl = y[y.index('allowedTypes:'):]
    cells = tuple(int(v) for v in re.search(r'sizeInCells: \{x: (\d+), y: (\d+)\}', tpl).groups())
    cs = re.search(r'customSize: \{x: (\d+), y: (\d+)\}', tpl)
    W = int(cs.group(1)) if cs and cs.group(1) != '0' else cells[0] * 24
    doors_txt = tpl[tpl.index('doors:'):tpl.index('enemyTypes:') if 'enemyTypes:' in tpl else None]
    out = []
    for m in re.finditer(r'- cell: \{x: (\d+), y: (\d+)\}\s+side: (\d+)\s+slot: (\d+)\s+reachable: (\d)\s+blocker: [^\n]+\s+'
                         r'free: (\d)\s+opening:\s+serializedVersion: 2\s+x: ([-\d.]+)\s+y: ([-\d.]+)\s+width: ([-\d.]+)\s+'
                         r'height: ([-\d.]+)\s+needs: (\d+)', doors_txt):
        cx, cy, side, slot, reach_, free = (int(v) for v in m.groups()[:6])
        needs = int(m.group(11))
        if reach_ or not needs or side not in (4, 8): continue
        oy, oh = float(m.group(8)), float(m.group(10))
        if not free: oy, oh = (cells[1] - 1 - cy) * 16 + 1 + slot * 5, 3.5
        x = 0 if side == 4 else W - 1
        out.append(('Left' if side == 4 else 'Right', [(x, yy) for yy in range(int(oy), int(oy + oh))],
                    'items'))
    return out


if __name__ == '__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    # Finished and its subfolders (Dec 2026: Finished/Side, Finished/Unused); Unused rooms are checked too, listed last
    paths = args or sorted(glob.glob(os.path.join(ROOT, 'Assets/_Project/Prefabs/Rooms/*/Finished/**/*.prefab'), recursive=True) +
                           glob.glob(os.path.join(ROOT, 'Assets/_Project/Prefabs/RoomsV2/Hand/*.prefab')),  # (before the Nov 30 move)
                           key=lambda q: ('/Finished/Unused/' in q, q))
    shown_unused = False
    for p in paths:
        if '/Finished/Unused/' in p and not shown_unused:
            shown_unused = True; print('--- Unused (off the floors):')
        r = HandRoom(p)
        r.spawns = []  # markers can sit at flyer heights; the unreachable-surface check covers walkers
        r.doors = []   # hand rooms hold every door slot (the unused ones get blockers), so only check surfaces
        iss = check(r, opening, gated_doors(p)) + overlapping_doors(p)
        print(('OK  ' if not iss else 'FIX ') + r.name, f'{r.W}x{r.H}', *(['\n     - ' + i for i in iss] if iss else []))
        if '--map' in sys.argv:
            import reach
            for y in range(r.H - 1, -1, -1):
                print(f'{y:2d} ' + ''.join(r.g[y]))
