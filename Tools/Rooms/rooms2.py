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
r = room('Mock_PillbugRamp', (2, 1), 'Canopy',
         'pinball steps: pillbugs roll down a stepped floor and bounce off the far wall; dodge up onto the planks',
         ['PillbugRoller', 'RoninRat'], [('Left', 0, 0, 1), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 2)])
r.fill(1, 10, 1, 5, 'W'); r.fill(11, 20, 1, 3, 'W'); r.fill(21, 30, 1, 1, 'W')
r.fill(14, 22, 8, 8, '_'); r.fill(33, 41, 5, 5, '_'); r.rope(37, 1, 5)
r.put(3, 6, 'P'); r.put(40, 1, 'R')
r.spawn('u', 15, 4); r.spawn('u', 43, 1, 0.6); r.spawn('r', 18, 9, 0.5)

# 3 Nest Hollow (1x1)
r = room('Mock_NestHollow', (1, 1), 'Canopy',
         'wasp hollow: a nest under the central beam; jump-slash it from the side planks while a beetle patrols the floor',
         ['WaspNest', 'BarkBeetle'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 0)])
r.fill(8, 15, 10, 11, 'W'); r.fill(1, 6, 3, 3, '_'); r.fill(17, 22, 3, 3, '_')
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

# 6 Termite Towers (2x2)
r = room('Mock_TermiteTowers', (2, 2), 'Canopy',
         'termite towers: termites hold two bark towers; climb the ropes and cross the plank bridge under fire, using the middle cover',
         ['TermiteSoldier', 'LeafMantis', 'BarkBeetle'],
         [('Left', 0, 1, 0), ('Right', 1, 1, 0), ('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1), ('Down', 0, 1, 2)])
r.fill(10, 15, 1, 12, 'B'); r.fill(32, 37, 1, 12, 'B'); r.rope(9, 1, 13); r.rope(38, 1, 13)
r.fill(16, 31, 12, 12, '_'); r.fill(23, 24, 13, 14, 'B')
r.fill(1, 8, 16, 16, 'W'); r.fill(39, 46, 16, 16, 'W')
r.put(3, 1, 'P'); r.put(25, 1, 'R')
r.spawn('e', 12, 13); r.spawn('e', 35, 13, 0.7); r.spawn('b', 28, 1, 0.6); r.spawn('m', 4, 17, 0.5)

# 7 Rat Rooftops (2x1)
r = room('Mock_RatRooftops', (2, 1), 'Canopy',
         'rooftop chase: broken wood rooftops with mushroom-bounce gaps; rats leap gap to gap',
         ['RoninRat', 'WeaverSpider', 'WaspNest'], [('Left', 0, 0, 1), ('Right', 1, 0, 1), ('Up', 0, 0, 2), ('Up', 1, 0, 1)])
for (x0, x1, top) in ((1, 8, 6), (12, 18, 8), (22, 27, 6), (31, 37, 9), (41, 46, 6)): r.fill(x0, x1, 1, top - 1, 'W')
for x0 in (9, 19, 28, 38): r.fill(x0, x0 + 2, 0, 0, 'M')
r.put(3, 6, 'P'); r.put(24, 6, 'R')
r.spawn('r', 15, 8); r.spawn('r', 34, 9, 0.5); r.spawn('w', 44, 6, 0.5)

# 8 Spider Lattice (2x2)
r = room('Mock_SpiderLattice', (2, 2), 'Canopy',
         'spider lattice: a loose diamond of leaf branches up the middle; spiders leap across it, a nest hangs from the top, ropes on the walls',
         ['WeaverSpider', 'WaspNest', 'CaterpillarCrawler'],
         [('Left', 0, 1, 0), ('Right', 1, 1, 0), ('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1), ('Down', 1, 1, 0)])
for (x0, x1, row) in ((5, 8, 4), (39, 42, 4), (13, 16, 7), (31, 34, 7), (21, 26, 9), (8, 11, 11), (36, 39, 11),
                      (15, 18, 15), (29, 32, 15), (21, 26, 18)): r.fill(x0, x1, row, row, '-')
r.fill(1, 6, 16, 16, '_'); r.rope(3, 1, 16); r.fill(41, 46, 16, 16, '_'); r.rope(44, 1, 16)
r.put(2, 1, 'P'); r.put(23, 10, 'R')
r.spawn('w', 23, 10); r.spawn('w', 23, 19, 0.6); r.spawn('n', 24, 26, 0.7); r.spawn('c', 6, 5, 0.5)

# 9 Brute Pit (2x2)
r = room('Mock_BrutePit', (2, 2), 'Canopy',
         'brute pit: a wide floor with two bark stumps to slam the brute into; ropes up to plank tiers when it stampedes',
         ['QuillBrute', 'PillbugRoller', 'CrowBomber'],
         [('Left', 0, 1, 0), ('Right', 1, 1, 0), ('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1)])
r.fill(15, 16, 1, 3, 'B'); r.fill(31, 32, 1, 3, 'B')
r.fill(1, 12, 8, 8, '_'); r.rope(6, 1, 8); r.fill(35, 46, 8, 8, '_'); r.rope(41, 1, 8)
r.fill(18, 29, 12, 12, '-')
r.fill(1, 8, 16, 16, '_'); r.rope(4, 9, 16); r.fill(39, 46, 16, 16, '_'); r.rope(43, 9, 16)
r.put(2, 1, 'P'); r.put(24, 13, 'R')
r.spawn('q', 24, 1); r.spawn('u', 9, 9, 0.6); r.spawn('k', 24, 20, 0.5)

# 10 Crow Cliffs (1x2)
r = room('Mock_CrowCliffs', (1, 2), 'Canopy',
         'crow cliffs: drop down wide wood ledges under crow bombs; log stubs zig-zag back up',
         ['CrowBomber', 'PillbugRoller', 'LeafMantis'],
         [('Up', 0, 0, 1), ('Right', 0, 0, 1), ('Left', 0, 0, 0), ('Left', 0, 1, 0), ('Right', 0, 1, 0), ('Down', 0, 1, 1)])
r.fill(1, 13, 26, 26, 'W'); r.fill(11, 22, 21, 21, 'W'); r.fill(1, 12, 16, 16, 'W'); r.fill(11, 22, 10, 10, 'W')
for (x, y) in ((4, 4), (8, 7), (17, 14), (5, 20), (18, 25)): r.put(x, y, 'L')
r.put(2, 1, 'P'); r.put(17, 1, 'R')
r.spawn('k', 6, 23); r.spawn('u', 18, 11, 0.6); r.spawn('m', 4, 17, 0.6)

# 11 Termite Bunker (1x1)
r = room('Mock_TermiteBunker', (1, 1), 'Canopy',
         'termite bunker: termites on ledges either side, a sunken middle with cover and an escape hole; a pillbug bounces between the walls',
         ['TermiteSoldier', 'PillbugRoller'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Up', 0, 0, 0), ('Down', 0, 0, 1)])
r.fill(1, 4, 1, 5, 'W'); r.fill(19, 22, 1, 5, 'W'); r.fill(8, 8, 1, 2, 'B'); r.fill(15, 15, 1, 2, 'B')
r.fill(9, 14, 6, 6, '-')
r.put(6, 1, 'P'); r.put(11, 7, 'R')
r.spawn('e', 2, 6); r.spawn('e', 21, 6, 0.6); r.spawn('u', 17, 1, 0.6)

# 12 Wasp Chimney (1x3)
r = room('Mock_WaspChimney', (1, 3), 'Canopy',
         'wasp chimney: a tall climb by updrafts and a rope between ledges; a nest hangs under the middle ledge',
         ['WaspNest', 'WeaverSpider', 'SporePuff'],
         [('Up', 0, 0, 2), ('Left', 0, 0, 1), ('Right', 0, 1, 1), ('Left', 0, 2, 0), ('Right', 0, 2, 0), ('Down', 0, 2, 2)])
r.fill(1, 9, 11, 11, 'W'); r.fill(10, 11, 1, 10, 'A')
r.rope(11, 11, 22); r.fill(14, 22, 21, 21, 'W')     # the first updraft carries you into the rope
r.fill(11, 12, 23, 34, 'A'); r.fill(1, 9, 37, 37, 'W')
r.put(3, 1, 'P'); r.put(14, 1, 'R')
r.spawn('n', 18, 18); r.spawn('w', 5, 12, 0.7); r.spawn('p', 5, 38, 0.5)

# 13 Mantis Reeds (2x1)
r = room('Mock_MantisReeds', (2, 1), 'Canopy',
         'reed field: bark stalks of different heights to weave over; mantises hide between them, and a charger rams the stalks',
         ['LeafMantis', 'QuillBrute', 'TermiteSoldier'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1), ('Down', 1, 0, 0)])
for (x, top) in ((6, 4), (11, 5), (16, 3), (21, 5), (26, 4), (31, 5), (36, 3), (41, 4)): r.fill(x, x, 1, top - 1, 'B')
r.fill(8, 13, 7, 7, '-'); r.fill(18, 24, 8, 8, '-'); r.fill(28, 34, 7, 7, '-'); r.fill(38, 43, 8, 8, '-')
r.put(2, 1, 'P'); r.put(21, 9, 'R')
r.spawn('m', 14, 1); r.spawn('m', 34, 1, 0.5); r.spawn('q', 24, 1, 0.5); r.spawn('e', 40, 9, 0.6)

# 14 Brute Gauntlet (2x1)
r = room('Mock_BruteGauntlet', (2, 1), 'Canopy',
         'brute gauntlet: the brute owns the floor lane while a termite snipes from a high shelf; climb the rope to silence it',
         ['QuillBrute', 'TermiteSoldier', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Right', 1, 0, 2), ('Up', 0, 0, 1)])
r.fill(34, 46, 9, 10, 'W'); r.rope(33, 1, 11)
r.fill(8, 13, 4, 4, '-'); r.fill(20, 25, 4, 4, '-')
r.put(2, 1, 'P'); r.put(10, 5, 'R')
r.spawn('q', 18, 1); r.spawn('e', 42, 11); r.spawn('r', 22, 5, 0.5)

# 15 Spore Spring (1x2): four tiers ~5 apart, mushrooms bounce you up each one (a bounce is ≈4.5 tiles)
r = room('Mock_SporeSpring', (1, 2), 'Canopy',
         'spore spring: mushroom pads bounce you up four tiers past puff-guarded shelves; a nest hangs under the top shelf',
         ['SporePuff', 'PillbugRoller', 'WaspNest'],
         [('Left', 0, 1, 0), ('Right', 0, 1, 0), ('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1), ('Down', 0, 1, 1)])
r.put(8, 0, 'M'); r.put(15, 0, 'M')                              # floor pads either side of the floor exit
r.fill(1, 6, 5, 5, 'W'); r.fill(17, 22, 5, 5, 'W')                # tier 1 shelves (top 6), puffs
r.put(6, 5, 'M'); r.put(17, 5, 'M')
r.fill(8, 15, 10, 10, 'W'); r.put(9, 10, 'M'); r.put(14, 10, 'M')  # tier 2 center (top 11)
r.fill(1, 5, 15, 15, 'W'); r.fill(18, 22, 15, 15, 'W')            # tier 3 ledges (top 16) by the upper doors
r.put(5, 15, 'M'); r.put(18, 15, 'M')
r.fill(8, 15, 20, 20, 'W')                                        # tier 4 top shelf (top 21); drop-in lands here
r.put(2, 1, 'P'); r.put(11, 21, 'R')
r.spawn('p', 19, 6); r.spawn('p', 3, 6, 0.5); r.spawn('u', 20, 1, 0.6); r.spawn('n', 12, 17, 0.6)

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
                    rows=r.rows(), spawns=r.spawns) for r in N], open('rooms2.json', 'w'), indent=1)
