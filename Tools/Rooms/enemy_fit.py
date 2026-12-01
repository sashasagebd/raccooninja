"""Do a room's enemies fit it? For each mock-up room (rooms.py + rooms2.py) lists its surfaces and checks every enemy
type it can spawn against what that enemy needs (Assets/_Project/Scripts/Enemies + the AI profiles in GreyboxSetup):
  surface width (MinSpawnWidth), headroom for tall bodies, a long lane for chargers, walls of reeds/stumps a walker
  can't cross, and whether a Wasp Nest marker hangs where you can slash it.
Run from Tools/Rooms:  python3 enemy_fit.py [room name ...] [--map]
"""
import sys
from rooms import R as OLD, opening
from rooms2 import N
from reach import SOLID, PLANK

# name: (letter, prefers, min surface width, body height in tiles, jump up (0 = can't), flies)
ENEMIES = {
    'QuillBrute':         ('q', 'Floor', 7, 2.6, 2.0, False),
    'WeaverSpider':       ('w', 'Any', 3.5, 1.5, 5, False),
    'RoninRat':           ('r', 'Any', 2.5, 1.5, 4.0, False),
    'CaterpillarCrawler': ('c', 'Platform', 3, 1.0, 0, False),
    'CrowBomber':         ('k', 'Air', 0, 1.0, 0, True),
    'TermiteSoldier':     ('e', 'Any', 2.5, 1.5, 3.2, False),
    'SporePuff':          ('p', 'Platform', 2, 1.0, 0, False),
    'BarkBeetle':         ('b', 'Floor', 8, 1.0, 2.5, False),
    'LeafMantis':         ('m', 'Any', 2.5, 1.5, 4.5, False),
    'PillbugRoller':      ('u', 'Any', 4, 1.0, 0, False),
    'WaspNest':           ('n', 'Air', 0, 1.5, 0, True),
    'SniperCrow':         ('x', 'Air', 0, 1.0, 0, True),    # perches on surfaces that see you (Nov 29)
    'BatRoost':           ('v', 'Air', 0, 1.0, 0, True),    # hangs under a ceiling, bursts into bats
    'TongueFrog':         ('f', 'Any', 2.5, 1.0, 3.0, False),  # hops; tongue reaches ~6.5 sideways
    'FlyingSquirrel':     ('y', 'Floor', 2, 1.0, 6.0, False),  # climbs walls, so it gets anywhere
    'HeartwoodBorer':     ('h', 'Any', 3, 1.0, 0, False),   # tunnels to you (Dec 2), so any surface works
    'AmberSlug':          ('g', 'Floor', 4, 1.0, 0, False), # slow crawler, spits sap
    'ShellbackSnail':     ('s', 'Any', 4, 1.0, 0, False),   # patrols its own ledge
    'RatKing':            ('j', 'Floor', 4, 1.5, 2.5, False), # big slow brute; splits into 3 fast rats (Roots, Nov 30)
    'CaveCricket':        ('i', 'Any', 3, 1.0, 6.0, False),   # leaps across the room at you
    'Earthworm':          ('z', 'Floor', 6, 1.0, 0, False),   # under the floor; needs a long floor strip
    'Harvestman':         ('t', 'Air', 0, 0.5, 0, True),      # crawls through solids on the back wall
    'BurrHedgehog':       ('o', 'Any', 3, 1.0, 2.5, False),   # anti-pogo walker, small hops (Canopy, Dec 2026)
    'DustwingMoth':       ('d', 'Air', 0, 1.0, 0, True),      # must pogo: hovers over your head (Canopy, Dec 2026)
    'VineViper':          ('l', 'Air', 0, 1.0, 0, True),      # hangs under a ceiling, strikes ~3.5 (Canopy, Dec 2026)
    'CicadaShrieker':     ('a', 'Platform', 2, 1.0, 0, False), # rooted; shriek ring 4.5 (Canopy, Dec 2026)
    # digits (Dec 2026): the letters ran out
    'ShrikeDuelist':      ('1', 'Any', 3, 1.0, 4.5, False),
    'WoodpeckerSentinel': ('2', 'Air', 0, 1.0, 0, True),      # clings to walls between moves
    'AssassinBug':        ('3', 'Any', 3, 1.0, 4.0, False),
    'StagGladiator':      ('4', 'Floor', 5, 1.4, 2.0, False),
    'MoleCricket':        ('5', 'Floor', 8, 1.0, 0, False),   # burrows; its ground wave runs along the floor
    'ToadShaman':         ('6', 'Any', 3, 1.0, 3.0, False),
    'AcornWeevil':        ('7', 'Platform', 2, 1.0, 0, False),
}
BY_LETTER = {v[0]: k for k, v in ENEMIES.items()}
TRUNK_ONLY = {'PillbugRoller', 'HeartwoodBorer', 'AmberSlug'}
# Canopy floor unlocks (FloorConfig enemy lists): a set only appears on floors that have unlocked all of its enemies
CANOPY_UNLOCK = {'RoninRat': 1, 'CaterpillarCrawler': 1, 'CrowBomber': 1, 'TermiteSoldier': 1, 'SporePuff': 1,
                 'LeafMantis': 2, 'BarkBeetle': 2, 'SniperCrow': 2, 'BatRoost': 2, 'TongueFrog': 2,
                 'Harvestman': 2, 'ShellbackSnail': 2,
                 'WeaverSpider': 3, 'QuillBrute': 3, 'WaspNest': 3, 'FlyingSquirrel': 3, 'BurrHedgehog': 3,
                 'VineViper': 1, 'DustwingMoth': 2, 'CicadaShrieker': 3,
                 'AcornWeevil': 2, 'ToadShaman': 2, 'WoodpeckerSentinel': 2, 'ShrikeDuelist': 3, 'AssassinBug': 3}


# Roots floor unlocks (Nov 30; GreyboxSetup.AssignEnemyPools): Floor_7 = Roots 1 … Floor_9 = Roots 3
ROOTS_UNLOCK = {'CaveCricket': 1, 'Earthworm': 1, 'RoninRat': 1, 'CaterpillarCrawler': 1, 'BatRoost': 1, 'Harvestman': 1,
                'RatKing': 2, 'WeaverSpider': 2, 'TermiteSoldier': 2, 'PillbugRoller': 2,
                'QuillBrute': 3, 'ShellbackSnail': 3, 'TongueFrog': 3, 'MoleCricket': 2}
ROOTS_ONLY = {'RatKing', 'CaveCricket', 'Earthworm', 'MoleCricket'}

# Trunk floor unlocks (Dec 2; GreyboxSetup.AssignEnemyPools): the outcrop regulars count from Trunk 1 (a floor's
# unlocked list is its inside + outside pools)
TRUNK_UNLOCK = {'TermiteSoldier': 1, 'BarkBeetle': 1, 'SporePuff': 1, 'RoninRat': 1, 'AmberSlug': 1, 'HeartwoodBorer': 1,
                'CrowBomber': 1, 'CaterpillarCrawler': 1, 'WeaverSpider': 1, 'LeafMantis': 1, 'SniperCrow': 1,
                'FlyingSquirrel': 1, 'PillbugRoller': 2, 'ShellbackSnail': 2, 'QuillBrute': 3, 'WaspNest': 3,
                'StagGladiator': 2, 'AssassinBug': 2}


def sets_of(room):
    """{set: [(letter, x, y, chance, wave)]} (old 4-field markers count as set A, wave 1)."""
    out = {}
    for sp in room.spawns:
        letter, x, y, ch = sp[:4]
        st, wave = (sp[4], sp[5]) if len(sp) >= 6 else ('A', 1)
        out.setdefault(st, []).append((letter, x, y, ch, wave))
    return dict(sorted(out.items()))


def set_floor(markers, unlock=CANOPY_UNLOCK):
    """First floor of the level a set can appear on (None: uses an enemy that level doesn't have)."""
    floors = [unlock.get(BY_LETTER.get(l), None) for l, *_ in markers]
    return None if None in floors else max(floors, default=1)


def surfaces(room):
    """Runs of standing cells: (y, x0, x1, headroom) with y = the row you stand in."""
    g, W, H = room.g, room.W, room.H
    doorcells = {c for d in room.doors for c in opening(room, *d)}
    def cell(x, y): return ' ' if (x, y) in doorcells else (g[y][x] if 0 <= x < W and 0 <= y < H else '#')
    def free(x, y): return cell(x, y) not in SOLID
    def stand(x, y): return free(x, y) and free(x, y + 1) and (cell(x, y - 1) in SOLID or cell(x, y - 1) in PLANK) \
        and cell(x, y - 1) not in 'XMT' and cell(x, y) != 'X'
    out = []
    for y in range(1, H - 1):
        x = 1
        while x < W - 1:
            if not stand(x, y): x += 1; continue
            x0 = x
            while x < W - 1 and stand(x, y): x += 1
            def head(c):
                k = next((k for k in range(1, H) if not free(c, y + k)), H)
                return k + (0.5 if cell(c, y + k) == '-' else 0)   # leaf platforms are solid in their top half only
            out.append((y, x0, x - 1, min(head(c) for c in range(x0, x))))
    return out


def nest_reachable(room, S, x, y):
    """The nest snaps up to the first ceiling above (≤12). Can you slash it from a surface, a mushroom bounce or a rope?"""
    top = next((k for k in range(y + 1, min(room.H, y + 13)) if room.g[k][x] in SOLID or room.g[k][x] in PLANK), None)
    if top is None: return None, 'no ceiling within 12 above'
    bottom = top + (0.5 if room.g[top][x] == '-' else 0) - 1.5
    froms = [(sy, a, b, 3.8) for sy, a, b, h in S]                                                    # jump
    froms += [(yy + 1, xx, xx, 4.5) for yy in range(room.H) for xx in range(room.W) if room.g[yy][xx] == 'M']  # bounce
    froms += [(yy, xx, xx, 3.0) for yy in range(room.H) for xx in range(room.W) if room.g[yy][xx] in '|+']     # rope
    for sy, a, b, rise in froms:
        if sy > bottom + 1: continue
        dx = 0 if a <= x <= b else min(abs(x - a), abs(x - b))
        body_top = sy + rise + 1.5
        if (dx <= 7 and bottom <= body_top) or (dx <= 2 and bottom <= body_top + 1.5):   # side slash / up-slash
            return bottom, None
    return bottom, f'hangs at ≈{bottom:.1f}, out of reach'


def analyse(room):
    S = surfaces(room)
    floor_y = min(s[0] for s in S)
    notes = []
    for letter, x, y, ch, *_ in room.spawns:
        t = BY_LETTER.get(letter)
        if t and t not in room.types: notes.append(f'marker {letter} ({t}) is not in the room\'s enemy list')
    for t in room.types:
        letter, pref, width, height, jump, flies = ENEMIES[t]
        if t in TRUNK_ONLY and room.biome == 'Canopy': notes.append(f'{t} is Trunk-only')
        if t in ROOTS_ONLY and room.biome != 'Roots': notes.append(f'{t} is Roots-only')
        if flies:
            if t == 'WaspNest' and not any(l == 'n' for l, *_ in room.spawns):
                notes.append('Wasp Nest without a marker: it only spawns where a ceiling is ≤3 above a flyer spot')
            continue
        fit = [s for s in S if s[2] - s[1] + 1 >= width and s[3] >= height]
        if not fit: notes.append(f'{t}: NO surface fits (needs {width} wide, {height} tall)'); continue
        if pref == 'Floor' and not [s for s in fit if s[0] == floor_y]:
            notes.append(f'{t}: no floor lane {width}+ wide (would be placed on a platform)')
        if jump == 0 and pref == 'Floor':
            longest = max(s[2] - s[1] + 1 for s in S if s[0] == floor_y)
            if longest < width: notes.append(f'{t}: the floor is chopped into short pieces (longest {longest})')
        low = [s for s in S if s[3] < height]
        if low and height >= 2.5:
            notes.append(f'{t}: low ceiling at y={low[0][0]} x={low[0][1]}-{low[0][2]} (headroom {low[0][3]})')
    for letter, x, y, ch, *_ in room.spawns:
        if letter == 'n':
            _, err = nest_reachable(room, S, x, y)
            if err: notes.append(f'nest at ({x},{y}) {err}')
            continue
        t = BY_LETTER.get(letter)
        if not t or ENEMIES[t][5]: continue
        if letter == 'c' and any(room.g[y + dy][x + dx] in SOLID for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                                 if 0 <= x + dx < room.W and 0 <= y + dy < room.H) and \
                not any(s[0] == y and s[1] <= x <= s[2] for s in S):
            continue  # a caterpillar latched to a wall or ceiling (Nov 29)
        s = next((s for s in S if s[0] == y and s[1] <= x <= s[2]), None)
        if s is None: notes.append(f'marker {letter} at ({x},{y}) is not on a surface'); continue
        w = s[2] - s[1] + 1
        if w < ENEMIES[t][2]: notes.append(f'marker {letter} ({t}) on a surface only {w} wide (needs {ENEMIES[t][2]})')
        if s[3] < ENEMIES[t][3]: notes.append(f'marker {letter} ({t}) under a {s[3]}-tile ceiling (body {ENEMIES[t][3]})')
    # no enemy standing on top of a rope (where you climb up onto a plank)
    for letter, x, y, ch, *_ in room.spawns:
        if any(room.g[yy][xx] in '|+' for xx in range(x - 1, x + 2) for yy in (y - 1, y)
               if 0 <= xx < room.W and 0 <= yy < room.H):
            notes.append(f'marker {letter} at ({x},{y}) stands on a rope (you climb up into it)')
    # encounter sets: which floors each set can show up on; later waves shouldn't pop in at a doorway
    doorcells = {c for d in room.doors for c in opening(room, *d)}
    for st, ms in sets_of(room).items():
        waves = sorted({w for *_, w in ms})
        if waves != list(range(1, len(waves) + 1)): notes.append(f'set {st}: waves {waves} skip a number')
        for l, x, y, ch, w in ms:
            if w > 1 and any(abs(x - dx) + abs(y - dy) <= 3 for dx, dy in doorcells):
                notes.append(f'set {st} wave {w}: marker {l} at ({x},{y}) is right by a door')
    return S, notes


def set_summary(room):
    parts = []
    for st, ms in sets_of(room).items():
        unlock = ROOTS_UNLOCK if room.biome == 'Roots' else TRUNK_UNLOCK if room.biome != 'Canopy' else CANOPY_UNLOCK
        lvl = 'Roots' if room.biome == 'Roots' else 'Trunk' if room.biome != 'Canopy' else 'floor'
        f = set_floor(ms, unlock)
        waves = max(w for *_, w in ms)
        parts.append(f'{st}: ' + ''.join(l for l, *_ in ms) + (f' ({waves} waves)' if waves > 1 else '') +
                     (f' {lvl} {f}+' if f else f' not on the {lvl}'))
    return '   sets ' + ('; '.join(parts) if parts else 'none (random fill)')


if __name__ == '__main__':
    want = [a for a in sys.argv[1:] if not a.startswith('--')]
    bad = 0
    for room in OLD + N:
        if want and not any(w.lower() in room.name.lower() for w in want): continue
        S, notes = analyse(room)
        bad += len(notes)
        print(('OK  ' if not notes else 'FIX ') + f'{room.name} {room.types}' + set_summary(room))
        for n in notes: print('     !', n)
        if '--map' in sys.argv:
            print('     markers:', [tuple(sp) for sp in room.spawns])
            for r in room.rows(): print('     ' + r)
    sys.exit(1 if bad else 0)
