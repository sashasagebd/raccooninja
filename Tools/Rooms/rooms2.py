import json, sys
from rooms import Room, R as OLD, opening, COL, ENEMY, png
from reach import check
ENEMY.update({'m': (90, 200, 60), 'u': (150, 155, 170), 'n': (210, 180, 120)})
N = []
def room(*a):
    r = Room(*a); N.append(r); return r

# 1 Mantis Grove (1x1)
r = room('Mock_MantisGrove', (1, 1), 'Canopy',
         'mantis grove: leaf perches at three heights where mantises wait; drop onto their heads to break a guard',
         ['LeafMantis', 'SporePuff', 'CaterpillarCrawler'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1), ('Down', 0, 0, 1)])
r.fill(4, 8, 4, 4, '-'); r.fill(15, 19, 4, 4, '-'); r.fill(9, 14, 8, 8, '-'); r.fill(3, 5, 11, 11, '-'); r.fill(18, 20, 11, 11, '-')
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('m', 6, 5); r.spawn('m', 17, 5, 0.5); r.spawn('p', 19, 12, 0.5)

# 2 Pillbug Ramp (2x1)
r = room('Mock_BeetleRamp', (2, 1), 'Canopy',
         'beetle steps: beetles charge down a stepped floor and drop off each step; dodge up onto the planks',
         ['BarkBeetle', 'RoninRat'], [('Left', 0, 0, 1), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 2)])
r.fill(1, 10, 1, 5, 'W'); r.fill(11, 20, 1, 3, 'W'); r.fill(21, 30, 1, 1, 'W')
r.fill(14, 22, 8, 8, '_'); r.fill(33, 41, 5, 5, '_'); r.rope(37, 1, 5)
r.put(3, 6, 'P'); r.put(40, 1, 'R')
r.spawn('b', 15, 4); r.spawn('b', 43, 1, 0.6); r.spawn('r', 18, 9, 0.5)

# 3 Nest Hollow (1x1)
r = room('Mock_NestHollow', (1, 1), 'Canopy',
         'wasp hollow: a nest under the central beam; jump-slash it from the side planks while a beetle patrols the floor',
         ['WaspNest', 'BarkBeetle'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 0)])
r.fill(8, 15, 10, 11, 'W'); r.fill(1, 6, 3, 3, '_'); r.fill(17, 22, 3, 3, '_')
r.rope(7, 1, 12)  # climb onto the beam (enemies can be spawned on top of it)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('n', 12, 7); r.spawn('b', 18, 1, 0.6)

# 4 Spore Gallery (2x1)
r = room('Mock_SporeGallery', (2, 1), 'Canopy',
         'spore gallery: puffs on high perches rain spores; advance from bark cover to cover, hop up to pop them',
         ['SporePuff', 'RoninRat', 'LeafMantis'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 2), ('Up', 1, 0, 1), ('Down', 1, 0, 0)])
for x in (9, 23, 37): r.fill(x, x + 1, 1, 2, 'B')
r.fill(3, 7, 6, 6, '-'); r.fill(12, 17, 6, 6, '-'); r.fill(26, 31, 6, 6, '-'); r.fill(40, 45, 6, 6, '-')
r.put(2, 1, 'P'); r.put(20, 1, 'R')
r.spawn('p', 14, 7); r.spawn('p', 43, 7, 0.6); r.spawn('m', 33, 1, 0.5)

# 5 Beetle Bridge (2x1)
r = room('Mock_BeetleBridge', (2, 1), 'Canopy',
         'beetle bridge: a long plank bridge over thorns; beetles charge along it, so jump them or climb to the perches',
         ['BarkBeetle', 'CrowBomber', 'WeaverSpider'],
         [('Left', 0, 0, 1), ('Right', 1, 0, 1), ('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1)])
r.fill(1, 46, 5, 5, '_'); r.fill(10, 37, 1, 1, 'X'); r.rope(5, 1, 5); r.rope(42, 1, 5)
r.fill(12, 17, 9, 9, '-'); r.fill(30, 35, 9, 9, '-')
r.put(2, 1, 'P'); r.put(24, 6, 'R')
r.spawn('b', 20, 6); r.spawn('b', 35, 6, 0.5); r.spawn('k', 24, 12, 0.5)

# 7 Rat Rooftops (2x1)
r = room('Mock_RatRooftops', (2, 1), 'Canopy',
         'rooftop chase: broken wood rooftops with mushroom-bounce gaps; rats leap gap to gap, a termite snipes from a roof',
         ['RoninRat', 'WeaverSpider', 'TermiteSoldier'], [('Left', 0, 0, 1), ('Right', 1, 0, 1), ('Up', 0, 0, 2), ('Up', 1, 0, 1)])
for (x0, x1, top) in ((1, 8, 6), (12, 18, 8), (22, 27, 6), (31, 37, 9), (41, 46, 6)): r.fill(x0, x1, 1, top - 1, 'W')
for x0 in (9, 19, 28, 38): r.fill(x0, x0 + 2, 0, 0, 'M')
r.put(3, 6, 'P'); r.put(24, 6, 'R')
r.spawn('r', 15, 8); r.spawn('r', 34, 9, 0.5); r.spawn('w', 44, 6, 0.5); r.spawn('e', 25, 6, 0.6)  # termite sniper

# 10 Crow Cliffs (1x2)
r = room('Mock_CrowCliffs', (1, 2), 'Canopy',
         'crow cliffs: drop down wide wood ledges under crow bombs; log stubs zig-zag back up',
         ['CrowBomber', 'RoninRat', 'LeafMantis'],
         [('Up', 0, 0, 1), ('Right', 0, 0, 1), ('Left', 0, 0, 0), ('Left', 0, 1, 0), ('Right', 0, 1, 0), ('Down', 0, 1, 1)])
r.fill(1, 13, 26, 26, 'W'); r.fill(11, 22, 21, 21, 'W'); r.fill(1, 12, 16, 16, 'W'); r.fill(11, 22, 10, 10, 'W')
for (x, y) in ((4, 4), (8, 7), (17, 14), (5, 20), (18, 25)): r.put(x, y, 'L')
r.put(2, 1, 'P'); r.put(17, 1, 'R')
r.spawn('k', 6, 23); r.spawn('r', 18, 11, 0.6); r.spawn('m', 4, 17, 0.6)

# 11 Termite Bunker (1x1)
r = room('Mock_TermiteBunker', (1, 1), 'Canopy',
         'termite bunker: termites on ledges either side, a sunken middle with cover and an escape hole; a ronin rat duels you in the pit',
         ['TermiteSoldier', 'RoninRat'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Up', 0, 0, 0), ('Down', 0, 0, 1)])
r.fill(1, 4, 1, 5, 'W'); r.fill(19, 22, 1, 5, 'W'); r.fill(8, 8, 1, 2, 'B'); r.fill(15, 15, 1, 2, 'B')
r.fill(9, 14, 6, 6, '-')
r.put(6, 1, 'P'); r.put(11, 7, 'R')
r.spawn('e', 2, 6); r.spawn('e', 21, 6, 0.6); r.spawn('r', 17, 1, 0.6)

# 12 Wasp Chimney (1x3)
r = room('Mock_WaspChimney', (1, 3), 'Canopy',
         'wasp chimney: a tall climb by updrafts and a rope between ledges; a nest hangs under the middle ledge',
         ['WaspNest', 'WeaverSpider', 'SporePuff'],
         [('Up', 0, 0, 2), ('Left', 0, 0, 1), ('Right', 0, 1, 1), ('Left', 0, 2, 0), ('Right', 0, 2, 0), ('Down', 0, 2, 2)])
r.fill(1, 9, 11, 11, 'W'); r.fill(10, 11, 1, 10, 'A')
r.rope(11, 11, 22); r.fill(14, 22, 21, 21, 'W')     # the first updraft carries you into the rope
r.fill(11, 12, 23, 36, 'A'); r.fill(1, 9, 37, 37, 'W')   # updraft tops out level with the top shelf
r.put(3, 1, 'P'); r.put(14, 1, 'R')
r.spawn('n', 18, 18); r.spawn('w', 5, 12, 0.7); r.spawn('p', 5, 38, 0.5)

# 13 Mantis Reeds (2x1)
r = room('Mock_MantisReeds', (2, 1), 'Canopy',
         'reed field: bark stalks of different heights to weave over; mantises hide between them, and a spider leaps over the stalks',
         ['LeafMantis', 'WeaverSpider', 'TermiteSoldier'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1), ('Down', 1, 0, 0)])
for (x, top) in ((6, 4), (11, 5), (16, 3), (21, 5), (26, 4), (31, 5), (36, 3), (41, 4)): r.fill(x, x, 1, top - 1, 'B')
r.fill(8, 13, 7, 7, '-'); r.fill(18, 24, 8, 8, '-'); r.fill(28, 34, 7, 7, '-'); r.fill(38, 43, 8, 8, '-')
r.put(2, 1, 'P'); r.put(21, 9, 'R')
r.spawn('m', 14, 1); r.spawn('m', 34, 1, 0.5); r.spawn('w', 24, 1, 0.5); r.spawn('e', 40, 9, 0.6)

# 14 Brute Gauntlet (2x1)
r = room('Mock_BruteGauntlet', (2, 1), 'Canopy',
         'brute gauntlet: the brute owns the floor lane while a termite snipes from a high shelf; climb the rope to silence it',
         ['QuillBrute', 'TermiteSoldier', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Right', 1, 0, 2), ('Up', 0, 0, 1)])
r.fill(34, 46, 9, 10, 'W'); r.rope(33, 1, 11)
r.fill(8, 13, 4, 4, '-'); r.fill(20, 25, 4, 4, '-')
r.put(2, 1, 'P'); r.put(10, 5, 'R')
r.spawn('q', 18, 1); r.spawn('e', 42, 11); r.spawn('r', 22, 5, 0.5)

# Hot Spring (1x1): the bath room (Nov 28). Bath-only, so every bath uses it and it's never used for anything else.
# The spring (3 tiles wide) sits on the reward marker R, framed by two wood lips; benches by the doors, bark
# stalactites overhead. No enemies. Doors at floor level on both sides so it can hang off either side as a dead end.
r = room('Mock_HotSpring', (1, 1), 'Canopy',
         'hot spring: a quiet grotto with a steaming bath; pay to soak and heal before the boss',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0)])
r.allowed = ['Bath']
r.fill(3, 4, 1, 1, 'W'); r.fill(19, 20, 1, 1, 'W')          # benches by the doors
r.fill(9, 9, 1, 1, 'W'); r.fill(13, 13, 1, 1, 'W')          # the basin's wood lips (the spring fills x10-12)
r.fill(6, 6, 13, 14, 'B'); r.fill(16, 17, 12, 14, 'B')     # bark stalactites from the ceiling
r.fill(11, 11, 14, 14, 'B')
r.put(1, 1, 'P'); r.put(11, 1, 'R')

# Shelved rooms: kept and still checked, but built with *Shelved* on, so they're left off every floor.
# (Nov 28: the 2×2 arenas and Spore Spring were shelved, then deleted.)
SHELVED = set()
for _r in OLD + N:
    _r.shelved = _r.name in SHELVED

if __name__ == '__main__':
    bad = 0
    for rm in OLD + N:
        for d in rm.doors:
            for (x, y) in opening(rm, *d):
                if rm.g[y][x] not in '#=^': print('door over content!', rm.name, d, (x, y), repr(rm.g[y][x])); bad += 1
        iss = check(rm, opening)
        print(('OK  ' if not iss else 'FIX ') + rm.name, *(['\n     - ' + i for i in iss] if iss else []))
        bad += len(iss)
    # coverage
    from collections import Counter
    cnt = Counter(t for rm in OLD + N for t in rm.types)
    print(dict(sorted(cnt.items(), key=lambda kv: -kv[1])))
    json.dump([dict(name=r.name, cells=r.cells, biome=r.biome, idea=r.idea, types=r.types, doors=r.doors,
                    rows=r.rows(), spawns=r.spawns, shelved=r.shelved, allowed=r.allowed) for r in N], open('rooms2.json', 'w'), indent=1)
