# The first 5 mock-up rooms as grids (x right, y up). Run rooms2.py to check all 20; gen_cs.py writes them into
# Assets/_Project/Scripts/Editor/RoomMockups.cs. See Tools/README.md (Rooms).
import json, sys
import os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Art', 'Enemies'))
from enemies import png

class Room:
    def __init__(s, name, cells, biome, idea, enemy_types, doors):
        s.name, s.cells, s.biome, s.idea, s.types, s.doors = name, cells, biome, idea, enemy_types, doors
        s.W, s.H = cells[0] * 24, cells[1] * 16
        s.g = [[' '] * s.W for _ in range(s.H)]
        s.spawns = []  # (letter, x, y, chance)
        for x in range(s.W): s.g[0][x] = '='; s.g[s.H - 1][x] = '^'
        for y in range(1, s.H - 1): s.g[y][0] = '#'; s.g[y][s.W - 1] = '#'
    def fill(s, x0, x1, y0, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.g[y][x] = c
    def put(s, x, y, c): s.g[y][x] = c
    def rope(s, x, y0, y1):
        for y in range(y0, y1 + 1): s.g[y][x] = '+' if s.g[y][x] == '_' else '|'
    def spawn(s, letter, x, y, chance=1.0):
        s.spawns.append((letter, x, y, chance)); s.g[y][x] = letter
    def rows(s): return [''.join(s.g[y]) for y in range(s.H - 1, -1, -1)]

R = []

# 1. Stampede Lane — 2x1 hall, Quill Brute
r = Room('Mock_StampedeLane', (2, 1), 'Canopy',
         'stampede lane: bait the Quill Brute into the center stump, ropes up to perches to dodge',
         ['QuillBrute', 'CrowBomber', 'CaterpillarCrawler'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1)])
r.fill(23, 24, 1, 3, 'B')                 # stump: the brute rams it (wall stun); you hop it
r.fill(6, 12, 4, 4, '_'); r.rope(9, 1, 4)  # left perch + rope
r.fill(35, 41, 4, 4, '_'); r.rope(38, 1, 4)
r.fill(18, 29, 8, 8, '-')                 # high center platform (crawler patrol, crow space)
r.put(2, 1, 'P'); r.put(23, 4, 'R')
r.spawn('q', 32, 1); r.spawn('k', 12, 11, 0.5); r.spawn('c', 24, 9, 0.5)
R.append(r)

# 2. Web Shaft — 1x2, Weaver Spiders
r = Room('Mock_WebShaft', (1, 2), 'Canopy',
         'spider shaft: plank shelves strung on one rope, an updraft to the first shelf',
         ['WeaverSpider', 'CaterpillarCrawler'],
         [('Up', 0, 0, 2), ('Left', 0, 1, 0), ('Right', 0, 1, 0), ('Left', 0, 0, 0), ('Right', 0, 0, 1)])
r.fill(1, 11, 6, 6, '_'); r.fill(11, 22, 11, 11, '_'); r.fill(1, 11, 16, 16, '_'); r.fill(11, 22, 21, 21, '_')
r.rope(11, 1, 21)
r.fill(21, 22, 1, 9, 'A')                 # updraft lifts you through the first right shelf
r.put(2, 1, 'P'); r.put(17, 12, 'R')
r.spawn('w', 5, 17); r.spawn('w', 17, 12, 0.6); r.spawn('c', 4, 7, 0.5)
R.append(r)

# 3. Rat Dojo — 1x1, Ronin Rats
r = Room('Mock_RatDojo', (1, 1), 'Canopy',
         'ronin dojo: drop into a sunken ring with a spike-trap center, rats leap between ledges',
         ['RoninRat'],
         [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Up', 0, 0, 1)])
r.fill(1, 6, 1, 2, 'W'); r.fill(17, 22, 1, 2, 'W')   # raised side ledges (top 3)
r.fill(1, 2, 3, 4, 'W'); r.fill(21, 22, 3, 4, 'W')   # door steps (top 5) under the high side doors
r.fill(10, 13, 0, 0, 'T')                            # spike traps in the ring's center
r.fill(9, 14, 5, 5, '-')                             # center perch (top 6)
r.put(3, 3, 'P'); r.put(11, 6, 'R')
r.spawn('r', 19, 3); r.spawn('r', 4, 3, 0.5)
R.append(r)

# 4. Thorn Garden — 2x2, Crawlers + Crows (pogo room)
r = Room('Mock_ThornGarden', (2, 2), 'Canopy',
         'thorn garden: hop crawler platforms over a thorn floor, ropes to the upper ledges, pogo orbs as a shortcut',
         ['CaterpillarCrawler', 'CrowBomber'],
         [('Left', 0, 1, 0), ('Right', 1, 1, 0), ('Left', 0, 0, 1), ('Right', 1, 0, 1), ('Up', 0, 0, 0), ('Up', 1, 0, 2)])
r.fill(10, 37, 1, 1, 'X')                            # thorn floor
r.fill(12, 16, 4, 4, '-'); r.fill(21, 26, 6, 6, '-'); r.fill(31, 35, 4, 4, '-')   # low crossing
r.fill(1, 10, 21, 21, '_'); r.rope(5, 1, 21)         # left upper ledge + rope
r.fill(37, 46, 21, 21, '_'); r.rope(42, 1, 21)       # right upper ledge + rope
r.fill(19, 28, 16, 16, '_'); r.rope(23, 7, 16)       # center plank, rope up from the middle platform
r.put(15, 20, 'O'); r.put(32, 20, 'O')               # pogo orbs: center plank → upper ledges (skill route)
r.put(3, 1, 'P'); r.put(24, 7, 'R')
r.spawn('c', 14, 5); r.spawn('c', 33, 5, 0.7); r.spawn('c', 26, 17, 0.5); r.spawn('k', 24, 12)
R.append(r)

# 5. Termite Descent — 1x3, Trunk inside
r = Room('Mock_TermiteDescent', (1, 3), 'TrunkInside',
         'termite descent: zig-zag landings with bark cover; termites follow you down, ropes lead back up',
         ['TermiteSoldier', 'SporePuff', 'BarkBeetle'],
         [('Up', 0, 0, 1), ('Right', 0, 0, 0), ('Left', 0, 1, 1), ('Left', 0, 2, 0), ('Right', 0, 2, 0), ('Down', 0, 2, 2)])
r.fill(8, 22, 32, 32, '_'); r.fill(15, 16, 33, 34, 'B')            # L1 (right) + cover
r.fill(1, 14, 21, 21, '_'); r.fill(8, 8, 22, 23, 'B')              # L2 (left) + cover
r.fill(9, 22, 11, 11, 'W'); r.fill(13, 14, 12, 13, 'B'); r.fill(9, 10, 11, 11, 'T')   # L3 (right), cover, trap at the drop edge
r.rope(4, 1, 21)                                     # floor → L2
r.rope(10, 22, 32)                                   # L2 → L1
r.put(12, 33, 'P'); r.put(8, 1, 'R')
r.spawn('e', 20, 33); r.spawn('e', 3, 22, 0.7); r.spawn('p', 20, 12, 0.5); r.spawn('b', 12, 1, 0.6)
R.append(r)

# ---------------------------------------------------------------- door openings (for the preview)
def opening(room, side, cx, cy, slot):
    cb = (room.cells[1] - 1 - cy) * 16
    if side == 'Left': return [(0, cb + 1 + 5 * slot + i) for i in range(3)]
    if side == 'Right': return [(room.W - 1, cb + 1 + 5 * slot + i) for i in range(3)]
    x0 = cx * 24 + 3 + 7 * slot
    return [(x0 + i, 0 if side == 'Down' else room.H - 1) for i in range(4)]

COL = {'#': (70, 100, 60), '=': (120, 85, 50), '^': (60, 110, 55), 'B': (95, 70, 50), 'W': (140, 100, 60), 'L': (150, 110, 70),
       '-': (90, 160, 70), '_': (180, 140, 90), '+': (200, 170, 110), '|': (210, 190, 140), 'M': (220, 90, 160), 'X': (200, 50, 60),
       '~': (230, 170, 40), '!': (255, 60, 60), 'O': (120, 200, 255), 'T': (170, 170, 190), 'A': (170, 230, 255),
       'P': (80, 220, 80), 'R': (255, 210, 60), 'door': (30, 30, 30)}
ENEMY = {'q': (150, 100, 70), 'k': (40, 40, 60), 'c': (120, 200, 80), 'w': (120, 90, 160), 'r': (150, 140, 130),
         'e': (230, 150, 60), 'p': (180, 110, 200), 'b': (110, 70, 40)}
if __name__ == '__main__':
    S = 10
    for room in R:
        for d in room.doors:
            for (x, y) in opening(room, *d):
                if room.g[y][x] not in '#=^': print('door over content!', room.name, d, (x, y), room.g[y][x])
        img = [[(18, 22, 30, 255)] * (room.W * S) for _ in range(room.H * S)]
        doorcells = {c for d in room.doors for c in opening(room, *d)}
        for y in range(room.H):
            for x in range(room.W):
                c = room.g[y][x]
                col = COL['door'] if (x, y) in doorcells else COL.get(c) or ENEMY.get(c)
                if col is None: continue
                for a in range(S):
                    for b in range(S):
                        small = c in ENEMY or c in 'PR'
                        if small and ((a - S // 2) ** 2 + (b - S // 2) ** 2) > (S // 2) ** 2: continue
                        if c in '|+' and not (S // 3 <= b < 2 * S // 3) and c == '|': continue
                        img[(room.H - 1 - y) * S + a][x * S + b] = col + (255,)
        png(f'{room.name}.png', img, room.W * S, room.H * S)
        print(room.name, room.W, 'x', room.H)
        print('\n'.join(room.rows()))
    json.dump([dict(name=r.name, cells=r.cells, biome=r.biome, idea=r.idea, types=r.types, doors=r.doors,
                    rows=r.rows(), spawns=r.spawns) for r in R], open('rooms.json', 'w'), indent=1)
