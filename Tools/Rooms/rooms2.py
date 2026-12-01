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

# ============================================================== 8 rooms for the new enemies (Nov 29)
# Each has a floor-1 set (Rat, Caterpillar, Crow, Termite, Puff) and sets built around the new enemies
# (x Sniper Crow, v Bat Roost, f Tongue Frog, y Flying Squirrel). Sets: spawn(..., set='B', wave=2).

# Sniper Roost (2x1): a high nest-ledge at the far end; advance along the floor between bark cover, climb the rope
r = room('Mock_SniperRoost', (2, 1), 'Canopy',
         'sniper roost: a crow perches on a high ledge at the far end; advance between bark cover and climb the rope to knock it off',
         ['SniperCrow', 'RoninRat', 'CaterpillarCrawler', 'TermiteSoldier'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 1), ('Up', 0, 0, 1), ('Down', 0, 0, 2)])
r.fill(6, 7, 1, 2, 'B'); r.fill(26, 27, 1, 2, 'B')          # bark cover on the floor
r.fill(29, 34, 4, 4, '-')                                   # a mid platform (a second line of fire)
r.fill(38, 46, 9, 9, 'W'); r.rope(37, 1, 9)                 # the sniper's ledge, and the rope up to it
r.fill(43, 46, 5, 5, 'W'); r.fill(40, 42, 3, 3, '_')        # ledge under the right door, a plank step to it
r.put(2, 1, 'P'); r.put(24, 1, 'R')
r.spawn('e', 42, 10); r.spawn('r', 31, 5); r.spawn('e', 14, 1, set='A', wave=2)
r.spawn('x', 42, 12, set='B'); r.spawn('r', 31, 5, set='B'); r.spawn('c', 33, 5, set='B', wave=2); r.spawn('r', 14, 1, set='B', wave=2)

# Bat Belfry (1x1): roosts tucked in ceiling pockets; fight the swarm on the open floor, pogo off bats to the ledges
r = room('Mock_BatBelfry', (1, 1), 'Canopy',
         'bat belfry: roosts hang in pockets of a low arched ceiling; fight the swarm on the open floor, pogo off bats to the ledges',
         ['BatRoost', 'CrowBomber', 'RoninRat', 'CaterpillarCrawler'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Down', 0, 0, 1)])
r.fill(1, 6, 12, 14, 'B'); r.fill(10, 13, 12, 14, 'B'); r.fill(17, 22, 12, 14, 'B')   # arches; pockets at 7-9 and 14-16
r.fill(2, 5, 4, 4, 'W'); r.fill(18, 21, 4, 4, 'W')         # side ledges
r.put(2, 1, 'P'); r.put(16, 1, 'R')
r.spawn('c', 4, 11); r.spawn('k', 12, 9); r.spawn('r', 16, 1, wave=2)
r.spawn('v', 8, 13, set='B'); r.spawn('v', 15, 13, set='B'); r.spawn('r', 16, 1, set='B', wave=2)

# Frog Pond (2x1): sap slows you on the floor; lily planks over it where frogs sit and lash across
r = room('Mock_FrogPond', (2, 1), 'Canopy',
         'frog pond: a sap pool slows you on the floor; lily planks over it where tongue frogs sit, so cross by plank and dodge the lashes',
         ['TongueFrog', 'CaterpillarCrawler', 'SporePuff', 'RoninRat', 'TermiteSoldier'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 0), ('Up', 1, 0, 1)])
r.fill(9, 37, 1, 1, '~')                                    # the pond (sap)
r.fill(10, 15, 3, 3, '_'); r.fill(20, 26, 4, 4, '_'); r.fill(28, 32, 3, 3, '_')   # lily planks
r.fill(40, 45, 7, 7, '-'); r.rope(39, 1, 6)                 # a high perch, rope up to it
r.put(2, 1, 'P'); r.put(18, 1, 'R')
r.spawn('p', 42, 8); r.spawn('r', 23, 5); r.spawn('e', 12, 4, wave=2)
r.spawn('f', 12, 4, set='B'); r.spawn('f', 30, 4, set='B'); r.spawn('c', 23, 5, set='B'); r.spawn('p', 42, 8, set='B', wave=2)

# Squirrel Hollow (1x2): tall walls the flying squirrels climb; one wide catch ledge where you fight as they swoop
r = room('Mock_SquirrelHollow', (1, 2), 'Canopy',
         'squirrel hollow: tall walls the flying squirrels climb, a wide catch ledge where you fight as they swoop down',
         ['FlyingSquirrel', 'BatRoost', 'SniperCrow', 'CaterpillarCrawler', 'CrowBomber', 'RoninRat'],
         [('Up', 0, 0, 1), ('Left', 0, 1, 0), ('Right', 0, 0, 0)])
r.fill(1, 6, 14, 14, 'W'); r.rope(7, 1, 13)                 # the catch ledge (off the drop lane), rope up to it
r.fill(18, 22, 16, 16, 'W'); r.rope(16, 1, 16)              # ledge under the right door, rope up to it
r.put(2, 1, 'P'); r.put(12, 1, 'R')
r.spawn('c', 1, 8); r.spawn('c', 22, 24); r.spawn('k', 12, 24); r.spawn('r', 3, 15, wave=2)
r.spawn('y', 19, 1, set='B'); r.spawn('y', 3, 15, set='B', wave=2); r.spawn('c', 1, 8, set='B')
r.spawn('v', 20, 14, set='C'); r.spawn('x', 12, 26, set='C'); r.spawn('c', 22, 24, set='C', wave=2)

# Glider Gap (2x1): two bark towers split the hall; squirrels swoop across from them, a sniper watches the far tower
r = room('Mock_GliderGap', (2, 1), 'Canopy',
         'glider gap: two bark towers split the hall; climb them by rope while squirrels swoop across and a sniper watches',
         ['FlyingSquirrel', 'SniperCrow', 'RoninRat', 'TermiteSoldier', 'CrowBomber', 'CaterpillarCrawler'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Down', 1, 0, 2)])
r.fill(15, 17, 1, 9, 'B'); r.fill(30, 32, 1, 9, 'B')        # the towers
for x in (14, 18, 29, 33): r.rope(x, 1, 9)                  # ropes up both sides of each tower
r.fill(21, 26, 5, 5, '_')                                   # a plank in the middle section
r.put(2, 1, 'P'); r.put(24, 1, 'R')
r.spawn('r', 8, 1); r.spawn('e', 16, 10); r.spawn('k', 24, 12, wave=2)
r.spawn('x', 31, 12, set='B'); r.spawn('r', 8, 1, set='B'); r.spawn('c', 31, 10, set='B', wave=2)
r.spawn('y', 23, 1, set='C'); r.spawn('y', 35, 1, set='C', wave=2); r.spawn('x', 31, 12, set='C')

# Frog Steps (1x1): a short stair climbs to a raised door; frogs on the steps lash down at the floor where you fight
r = room('Mock_FrogSteps', (1, 1), 'Canopy',
         'frog steps: a short stair climbs to a raised door; frogs on the steps lash down at the open floor where you fight',
         ['TongueFrog', 'TermiteSoldier', 'RoninRat', 'SporePuff', 'CaterpillarCrawler'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 1), ('Up', 0, 0, 0)])
r.fill(11, 14, 1, 2, 'W'); r.fill(15, 18, 1, 4, 'W'); r.fill(19, 22, 1, 5, 'W')   # the stair (the door ledge on top)
r.fill(4, 9, 5, 5, '_')                                     # a plank over the fighting floor
r.put(2, 1, 'P'); r.put(6, 1, 'R')
r.spawn('e', 21, 6); r.spawn('r', 16, 5); r.spawn('p', 7, 6, wave=2)
r.spawn('f', 17, 5, set='B'); r.spawn('f', 21, 6, set='B'); r.spawn('c', 12, 3, set='B', wave=2)

# Crawler Cave (1x1): overhangs where caterpillars cling to walls and ceilings; pogo them off the overhang lips
r = room('Mock_CrawlerCave', (1, 1), 'Canopy',
         'crawler cave: low overhangs where caterpillars cling to walls and ceilings; pogo them as they drop off the lips',
         ['CaterpillarCrawler', 'CrowBomber', 'BatRoost', 'RoninRat', 'WaspNest'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.fill(1, 8, 10, 14, 'B'); r.fill(15, 22, 10, 14, 'B')     # overhangs (an open chimney in the middle)
r.fill(2, 6, 4, 4, '-'); r.fill(17, 21, 4, 4, '-')         # platforms under them
r.put(2, 1, 'P'); r.put(12, 1, 'R')
r.spawn('c', 4, 9); r.spawn('c', 19, 9); r.spawn('k', 12, 8, wave=2)
r.spawn('v', 6, 9, set='B'); r.spawn('c', 19, 9, set='B'); r.spawn('r', 12, 1, set='B', wave=2)
r.spawn('n', 18, 9, set='C'); r.spawn('c', 4, 9, set='C'); r.spawn('r', 12, 1, set='C')

# Treetop Trail (2x1): a broken walkway over a thorn floor; pogo orbs in the gaps; a sniper or crows harass the crossing
r = room('Mock_TreetopTrail', (2, 1), 'Canopy',
         'treetop trail: a broken branch walkway over thorns; jump the gaps (orbs help) while a sniper or crows harass the crossing',
         ['SniperCrow', 'CrowBomber', 'RoninRat', 'TermiteSoldier', 'FlyingSquirrel', 'CaterpillarCrawler'],
         [('Left', 0, 0, 1), ('Right', 1, 0, 1), ('Up', 0, 0, 2), ('Up', 1, 0, 2)])
r.fill(1, 9, 1, 5, 'W'); r.fill(38, 46, 1, 5, 'W')          # walkway ends (under the raised doors)
r.fill(14, 21, 1, 4, 'W'); r.fill(26, 33, 1, 4, 'W')        # inner pillars one lower: you can always jump out of a pit
for (x0, x1) in ((10, 13), (22, 25), (34, 37)): r.fill(x0, x1, 1, 1, 'X')          # thorns in the gaps
for x in (12, 24, 36): r.put(x, 8, 'O')                    # pogo orbs over the gaps
r.fill(27, 32, 10, 10, '-')                                # a high branch (reach it off the middle orb)
r.put(2, 6, 'P'); r.put(18, 6, 'R')
r.spawn('k', 24, 12); r.spawn('r', 30, 5); r.spawn('e', 42, 6, wave=2)
r.spawn('x', 30, 12, set='B'); r.spawn('c', 16, 5, set='B'); r.spawn('r', 42, 6, set='B', wave=2)
r.spawn('y', 42, 6, set='C'); r.spawn('x', 30, 12, set='C'); r.spawn('r', 18, 5, set='C', wave=2)

# Treasure Nook (1x1): the treasure room (Nov 29). Treasure-only, so the floor's treasure always uses it and combat
# rooms are never used up as treasure rooms. The item (R) sits on a raised wood platform in the middle; stumps step up
# to wood ledges under the higher doors. No enemies. Doors at floor level and one step up on both sides, so it can
# hang off either side at either height as a dead end.
r = room('Mock_TreasureNook', (1, 1), 'Canopy',
         'treasure nook: a quiet hollow with the item on a raised wood platform',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Left', 0, 0, 1), ('Right', 0, 0, 1)])
r.allowed = ['Treasure']
r.fill(9, 14, 1, 1, 'W')                                   # the platform (the item stands on it)
r.fill(5, 6, 1, 2, 'L'); r.fill(17, 18, 1, 2, 'L')        # stumps: step up toward the ledges
r.fill(1, 3, 5, 5, 'W'); r.fill(20, 22, 5, 5, 'W')        # ledges under the higher doors
r.fill(8, 8, 13, 14, 'B'); r.fill(15, 15, 13, 14, 'B')    # bark stalactites framing the platform
r.fill(11, 12, 14, 14, 'B')
r.put(2, 1, 'P'); r.put(11, 2, 'R')

# Shop Nook (1x1): the shop room (Dec 2026). Shop-only, so the shop never uses up a fight room. A cosy hollow lit by
# firefly paper lanterns (* = the Lantern decor tile, no collision); the firefly shopkeep hovers over a wood counter (R).
# Doors like the Treasure Nook's (floor level and one step up, both sides), so it can hang off either side as a dead end.
r = room('Mock_ShopNook', (1, 1), 'Canopy',
         'shop nook: a lantern-lit hollow where the firefly shopkeep trades over a wood counter',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Left', 0, 0, 1), ('Right', 0, 0, 1)])
r.allowed = ['Shop']
r.fill(8, 15, 1, 1, 'W')                                   # the counter (the shopkeep hovers over it)
r.fill(8, 8, 2, 2, 'L'); r.fill(15, 15, 2, 2, 'L')         # log-end posts at the counter's ends
r.fill(5, 5, 1, 2, 'L'); r.fill(18, 18, 1, 2, 'L')         # stumps: step up toward the ledges
r.fill(1, 3, 5, 5, 'W'); r.fill(20, 22, 5, 5, 'W')         # ledges under the higher doors
r.fill(6, 6, 12, 14, 'B'); r.fill(17, 17, 12, 14, 'B')     # bark drips framing the counter
for x, y in ((3, 14), (9, 13), (14, 13), (20, 14), (2, 4), (21, 4)): r.put(x, y, '*')  # lanterns
r.put(2, 1, 'P'); r.put(11, 2, 'R')

# Start Clearing (1x1): the Canopy start room (Dec 2026). Start-only, so every Canopy floor begins here and no fight
# room is used up as the start. A calm clearing: you land on the floor, leaf perches to hop around on, no enemies.
# Floor-level doors on both sides plus a floor hole, so the path can leave sideways or drop down, and a treasure or
# challenge branch can hang off the other side. The ceiling door (Dec 2026) is where you fall in from the floor above,
# down a long chute; the middle perch catches you so you don't drop straight through the floor hole.
r = room('Mock_StartClearing', (1, 1), 'Canopy',
         'start clearing: a quiet leafy clearing where the run begins; a few perches to warm up your jumps',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Down', 0, 0, 1), ('Up', 0, 0, 1)])
r.allowed = ['Start']
r.fill(3, 7, 5, 5, '-'); r.fill(16, 20, 5, 5, '-')       # low leaf perches over the side doors
r.fill(9, 14, 9, 9, '-')                                   # a higher perch in the middle
r.fill(4, 5, 1, 1, 'L')                                    # a stump to hop
r.fill(6, 6, 12, 14, 'B'); r.fill(17, 17, 13, 14, 'B')     # bark drips from the ceiling
r.put(19, 1, 'P'); r.put(11, 10, 'R')

# ============================================================== Boss 1 arena (Nov 30)
# The Nest Mother's arena: a plain 2x2 box, no platforms or hazards (decided: start plain, add structure later).
# No doors: the boss floor is just this room. You drop in at P; she drops in at R (the middle), and her Legendary
# totem rises there when she falls. Shelved, so it's never a normal room; Floor_Boss1's Boss Arena points at it.
r = room('Mock_BossNest', (2, 2), 'Canopy',
         'boss arena: the Nest Mother\'s nest floor, wide open so you can read her feathers, pounces and orbs',
         [], [])
r.allowed = ['Boss']
r.put(4, 1, 'P'); r.put(24, 1, 'R')

# The Termite Queen's chamber (Nov 30): a plain 2x2 box like the Nest Mother's (structure later). She sits at R (the
# middle, on the floor); her colony tunnels open low in both side walls at runtime. Shelved: only Floor_Boss2 uses it.
r = room('Mock_QueenChamber', (2, 2), 'TrunkInside',
         'boss arena: the Termite Queen\'s chamber, wide open so you can read her columns, broods, acid and pulse',
         [], [])
r.allowed = ['Boss']
r.put(4, 1, 'P'); r.put(24, 1, 'R')

# ============================================================== Trunk rooms (Dec 2)
# Built around the three new Trunk enemies: h Heartwood Borer, g Amber Slug, s Shellback Snail. Trunk unlocks:
# Trunk 1 = Termite, Beetle, Puff, Rat, Slug, Borer (+ the outcrop regulars); Trunk 2 = + Mantis, Spider, Pillbug,
# Snail; Trunk 3 = + Brute, Wasp Nest. Snail rooms carry a set C without snails so they still fight on Trunk 1.
ENEMY.update({'h': (200, 170, 120), 'g': (240, 160, 40), 's': (150, 170, 140)})
ENEMY.update({'o': (120, 85, 60)})  # Burr Hedgehog (Canopy, Dec 2026)
ENEMY.update({'d': (225, 210, 170), 'l': (80, 140, 60), 'a': (130, 160, 90)})  # Moth, Viper, Cicada (Canopy, Dec 2026)

# Borer Burrow (1x1): a hollow floor; borers bore under it and pop out beside you; wood ledges to get off the floor
r = room('Mock_BorerBurrow', (1, 1), 'TrunkInside',
         'borer burrow: borers tunnel under the floor and pop out beside you; read the red crack, parry the spear, use the ledges',
         ['HeartwoodBorer', 'TermiteSoldier'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.put(6, 1, 'B'); r.put(17, 1, 'B')                        # little mounds: hop them
r.fill(2, 6, 4, 4, 'W'); r.fill(17, 21, 4, 4, 'W')         # ledges (the drop lane x10-13 stays clear)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('h', 8, 1); r.spawn('h', 15, 1)
r.spawn('h', 15, 1, set='B'); r.spawn('e', 4, 5, set='B')

# Secret Nook (1x1): the secret room (Nov 30). Secret-only, so every Trunk secret uses it: behind a gated door (an
# ability or a clever pogo) or a cracked wall. A quiet hollow with a hoard on a wood dais; no enemies. Floor-level doors
# on both sides so it can hang off either side as a dead end.
r = room('Mock_TrunkSecretNook', (1, 1), 'TrunkInside',
         'secret nook: a hidden hollow in the heartwood where a critter stashed its hoard',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0)])
r.allowed = ['Secret']
r.fill(8, 15, 1, 1, 'W')                                   # the hoard's dais (R sits on it)
r.fill(3, 5, 4, 4, '-'); r.fill(18, 20, 4, 4, '-')         # little perches
r.fill(7, 7, 12, 14, 'B'); r.fill(16, 16, 11, 14, 'B')     # bark drips from the ceiling
r.put(2, 1, 'P'); r.put(11, 2, 'R')

# Amber Seep (1x1): sap pools on both sides of the floor; the slug crawls the dry middle; fight it from above
r = room('Mock_AmberSeep', (1, 1), 'TrunkInside',
         'amber seep: sap pools on both sides of the floor; the slug crawls the dry middle while you fight from planks and ledges',
         ['AmberSlug', 'SporePuff'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Up', 0, 0, 1)])
r.fill(1, 5, 1, 1, '~'); r.fill(18, 22, 1, 1, '~')         # the sap pools
r.fill(1, 4, 5, 5, 'W'); r.fill(19, 22, 5, 5, 'W')         # ledges under the doors
r.fill(5, 8, 3, 3, '_'); r.fill(15, 18, 3, 3, '_')         # low planks: floor → ledge
r.fill(3, 7, 8, 8, '_'); r.fill(16, 20, 8, 8, '_')         # high planks (a puff sits up there)
r.put(2, 6, 'P'); r.put(11, 1, 'R')
r.spawn('g', 12, 1)
r.spawn('g', 12, 1, set='B'); r.spawn('p', 17, 9, set='B')

# Snail Crossing (1x1): a flat crossing; snails turn at the bumps; drop off the ledges in front of a snail's face
r = room('Mock_SnailCrossing', (1, 1), 'TrunkInside',
         'snail crossing: shells block from behind and above, so drop off a ledge in front of a snail and hit its face',
         ['ShellbackSnail', 'WeaverSpider', 'AmberSlug', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.put(6, 1, 'B'); r.put(17, 1, 'B')                        # bumps: the snails turn at them
r.fill(2, 6, 4, 4, 'W'); r.fill(17, 21, 4, 4, 'W')         # ledges over the bumps
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('s', 9, 1); r.spawn('s', 14, 1)
r.spawn('s', 12, 1, set='B'); r.spawn('w', 19, 5, set='B')
r.spawn('g', 12, 1, set='C'); r.spawn('r', 4, 5, set='C')

# Knothole Lookout (1x1 outcrop): leaf platforms off a knothole, an updraft to a high perch; crow overhead
r = room('Mock_KnotholeLookout', (1, 1), 'TrunkOutcrop',
         'knothole lookout: leaf platforms outside a knothole, an updraft to a high perch; a mantis waits while a crow bombs',
         ['CrowBomber', 'LeafMantis', 'SniperCrow', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 0, 0, 1), ('Down', 0, 0, 1)])
r.fill(18, 22, 5, 5, 'W')                                  # ledge under the right door
r.fill(3, 7, 4, 4, '-'); r.fill(9, 14, 8, 8, '-')          # leaf platforms
r.fill(15, 16, 1, 9, 'A')                                  # updraft
r.fill(16, 21, 11, 11, '-')                                # the high perch
r.put(2, 1, 'P'); r.put(20, 6, 'R')
r.spawn('k', 11, 12); r.spawn('m', 5, 5)
r.spawn('x', 18, 12, set='B'); r.spawn('r', 5, 5, set='B')

# Termite Gallery (1x1): two tiers joined by stair ramps; termites snipe from the gallery and the raised floor
r = room('Mock_TermiteGallery', (1, 1), 'TrunkInside',
         'termite gallery: a raised floor and a high gallery joined by stair ramps; termites snipe along each tier',
         ['TermiteSoldier', 'PillbugRoller', 'SporePuff'], [('Left', 0, 0, 0), ('Right', 0, 0, 1), ('Left', 0, 0, 2)])
r.fill(11, 22, 1, 4, 'W')                                  # the raised floor (stand on y5)
for i in range(4): r.put(7 + i, 1 + i, '/')                # ramp: floor → raised floor
r.fill(1, 6, 9, 9, 'W')                                    # the gallery (stand on y10)
for i in range(5): r.put(7 + i, 9 - i, '\\')               # ramp: raised floor → gallery
r.put(2, 1, 'P'); r.put(16, 5, 'R')
r.spawn('e', 17, 5); r.spawn('e', 5, 10)
r.spawn('u', 15, 5, set='B'); r.spawn('e', 5, 10, set='B')

# Sap Canal (2x1): a sap channel along the floor, wood islands, a plank bridge; slugs crawl the canal
r = room('Mock_SapCanal', (2, 1), 'TrunkInside',
         'sap canal: a long sap channel with wood islands and a plank bridge; slugs crawl the canal and lob sap at you',
         ['AmberSlug', 'BarkBeetle', 'TermiteSoldier'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Up', 1, 0, 1)])
r.fill(15, 41, 1, 1, '~')                                  # the canal
r.fill(15, 19, 1, 2, 'W'); r.fill(29, 33, 1, 2, 'W')       # wood islands (the beetle rams them)
r.fill(20, 28, 5, 5, '_')                                  # the bridge between them
r.fill(39, 44, 3, 3, '_')                                  # a low plank over the far canal
r.put(2, 1, 'P'); r.put(24, 6, 'R')
r.spawn('g', 24, 1); r.spawn('g', 38, 1)
r.spawn('g', 24, 1, set='B'); r.spawn('b', 8, 1, set='B'); r.spawn('e', 31, 3, set='B', wave=2)

# Heartwood Hall (2x1): ramps up to a mid walkway around a big center pillar
r = room('Mock_HeartwoodHall', (2, 1), 'TrunkInside',
         'heartwood hall: ramps up to a walkway around a center pillar; borers pop out on either level, the brute rams the pillar',
         ['HeartwoodBorer', 'QuillBrute', 'RoninRat'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 0), ('Up', 1, 0, 2)])
r.fill(22, 25, 1, 10, 'B')                                 # the pillar (stand on top at y11)
r.fill(14, 21, 6, 6, 'W'); r.fill(26, 33, 6, 6, 'W')       # the walkway (stand on y7)
for i in range(6): r.put(8 + i, 1 + i, '/')                # left ramp up
for i in range(6): r.put(34 + i, 6 - i, '\\')              # right ramp down
r.put(2, 1, 'P'); r.put(17, 7, 'R')
r.spawn('h', 12, 1); r.spawn('q', 31, 1)
r.spawn('h', 12, 1, set='B'); r.spawn('h', 37, 1, set='B'); r.spawn('r', 23, 11, set='B')

# Shell Ledges (1x2 shaft): snails patrol staggered ledges; shells are stepping stones (pogo them); land facing one to hit it
r = room('Mock_ShellLedges', (1, 2), 'TrunkInside',
         'shell ledges: snails patrol staggered ledges down a shaft; pogo their shells on the way down, land facing one to hit its face',
         ['ShellbackSnail', 'SporePuff', 'HeartwoodBorer'],
         [('Up', 0, 0, 1), ('Right', 0, 0, 1), ('Left', 0, 1, 0)])
r.fill(1, 7, 5, 5, 'W'); r.fill(16, 22, 10, 10, 'W'); r.fill(1, 7, 15, 15, 'W')
r.fill(16, 22, 20, 20, 'W'); r.fill(1, 7, 25, 25, 'W')     # the ledges (the drop lane x10-13 stays clear)
r.rope(8, 1, 25); r.rope(15, 1, 20)                        # ropes back up beside the ledges
r.put(3, 1, 'P'); r.put(12, 1, 'R')
r.spawn('s', 4, 16); r.spawn('s', 19, 11)
r.spawn('s', 4, 16, set='B'); r.spawn('p', 19, 21, set='B')
r.spawn('h', 12, 1, set='C'); r.spawn('p', 4, 26, set='C')

# Borer Chimney (1x2 shaft): thick bark walls the borers tunnel through; a catch ledge on each side halfway down
r = room('Mock_BorerChimney', (1, 2), 'TrunkInside',
         'borer chimney: thick bark walls the borers bore through, catch ledges halfway down; they pop out wherever you land',
         ['HeartwoodBorer', 'WeaverSpider'],
         [('Up', 0, 0, 1), ('Right', 0, 0, 1), ('Left', 0, 1, 0)])
r.fill(1, 3, 4, 30, 'B')                                   # left bark wall (a nook under it by the door)
r.fill(19, 22, 4, 20, 'B'); r.fill(19, 22, 25, 30, 'B')    # right bark wall, the door ledge on top of the lower part
r.fill(4, 8, 14, 14, 'W'); r.fill(15, 18, 14, 14, 'W')     # catch ledges
r.fill(15, 18, 17, 17, 'W')                                # step up to the door ledge
r.rope(9, 1, 14); r.rope(14, 1, 14)
r.put(5, 1, 'P'); r.put(12, 1, 'R')
r.spawn('h', 6, 15); r.spawn('h', 16, 1)
r.spawn('h', 6, 15, set='B'); r.spawn('w', 16, 15, set='B')

# Sap Falls (1x3): a long drop; sap on the rest ledges, thorns on the walls, pogo orbs in the lane; the fight is at the bottom
r = room('Mock_SapFalls', (1, 3), 'TrunkInside',
         'sap falls: a long drop past sappy rest ledges and thorny walls, orbs in the lane; slug and snails wait at the bottom',
         ['AmberSlug', 'ShellbackSnail', 'TermiteSoldier', 'HeartwoodBorer'],
         [('Up', 0, 0, 1), ('Right', 0, 0, 0), ('Left', 0, 2, 0), ('Right', 0, 2, 0)])
r.fill(2, 7, 10, 10, 'W'); r.fill(16, 21, 18, 18, 'W'); r.fill(2, 7, 26, 26, 'W')
r.fill(17, 22, 32, 32, 'W'); r.fill(2, 7, 40, 40, 'W')     # rest ledges, alternating sides
r.fill(16, 18, 19, 19, '~'); r.fill(2, 4, 27, 27, '~')     # sap on two of them
r.fill(1, 1, 13, 24, 'X'); r.fill(1, 1, 29, 38, 'X'); r.fill(22, 22, 20, 30, 'X')   # thorns on the walls
r.put(11, 22, 'O'); r.put(12, 36, 'O')                     # pogo orbs in the lane
r.rope(8, 1, 40); r.rope(15, 1, 32)                        # ropes back up, beside the lane
r.put(5, 1, 'B'); r.put(19, 1, 'B')                        # bumps on the bottom floor
r.put(2, 1, 'P'); r.put(12, 1, 'R')
r.spawn('g', 17, 1); r.spawn('s', 19, 19); r.spawn('e', 5, 11)
r.spawn('g', 17, 1, set='B'); r.spawn('s', 19, 19, set='B'); r.spawn('s', 4, 27, set='B')
r.spawn('g', 17, 1, set='C'); r.spawn('e', 5, 11, set='C'); r.spawn('h', 8, 1, set='C')

# ---- Trunk set 2 (Nov 30): replaces the old generated Trunk_*/Outcrop_* greybox rooms. Floor exits, a treasure room,
# more outcrops.

# Treasure Hollow (1x1): the Trunk treasure room. Treasure-only (like the Canopy's Treasure Nook).
r = room('Mock_TrunkTreasureHollow', (1, 1), 'TrunkInside',
         'treasure hollow: a resin-lit hollow with the item on a heartwood dais',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Left', 0, 0, 1), ('Right', 0, 0, 1)])
r.allowed = ['Treasure']
r.fill(9, 14, 1, 1, 'W')                                   # the dais (the item stands on it)
r.fill(5, 6, 1, 2, 'L'); r.fill(17, 18, 1, 2, 'L')        # stumps: step up toward the ledges
r.fill(1, 3, 5, 5, 'W'); r.fill(20, 22, 5, 5, 'W')        # ledges under the higher doors
r.fill(8, 8, 12, 14, 'B'); r.fill(15, 15, 12, 14, 'B')    # bark drips framing the dais
r.put(2, 1, 'P'); r.put(11, 2, 'R')

# Rot Hollow (1x1, exit): a floor hole in the middle; ledges either side, a plank over the hole for the puff
r = room('Mock_RotHollow', (1, 1), 'TrunkInside',
         'rot hollow: a soft rotten floor gives way in the middle; termites hold the ledges while a puff hangs over the hole',
         ['TermiteSoldier', 'SporePuff', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Down', 0, 0, 1)])
r.fill(3, 7, 4, 4, 'W'); r.fill(16, 20, 4, 4, 'W')         # ledges (stand on y5)
r.fill(8, 15, 7, 7, '_')                                   # plank over the hole (stand on y8)
r.put(2, 1, 'P'); r.put(18, 1, 'R')
r.spawn('e', 18, 5); r.spawn('p', 12, 8)
r.spawn('e', 5, 5, set='B'); r.spawn('r', 18, 5, set='B')

# Knot Drop (2x1, exit): a big bark knot in the middle with a plank over it; the floor gives way on the far side
r = room('Mock_KnotDrop', (2, 1), 'TrunkInside',
         'knot drop: borers tunnel around a big bark knot; a rat holds the plank above it; the exit hole is past the knot',
         ['HeartwoodBorer', 'RoninRat', 'BarkBeetle'], [('Left', 0, 0, 0), ('Right', 1, 0, 1), ('Up', 0, 0, 1), ('Down', 1, 0, 1)])
r.fill(20, 27, 1, 3, 'B')                                  # the knot (stand on y4)
r.fill(24, 31, 6, 6, '_')                                  # plank (stand on y7)
r.fill(40, 41, 1, 2, 'L'); r.fill(43, 46, 1, 5, 'W')       # step + ledge under the raised right door
r.put(2, 1, 'P'); r.put(23, 4, 'R')
r.spawn('h', 16, 1); r.spawn('r', 29, 7)
r.spawn('b', 15, 1, set='B'); r.spawn('h', 30, 1, set='B')

# Resin Shaft (1x2, exit): drop in from the top; ropes and resin ledges up the side; the hole is at the bottom right
r = room('Mock_ResinShaft', (1, 2), 'TrunkInside',
         'resin shaft: a tall hollow with resin ledges stepping up the right side; a snail patrols the high ledge, a borer the floor',
         ['ShellbackSnail', 'HeartwoodBorer', 'WeaverSpider'],
         [('Up', 0, 0, 1), ('Left', 0, 0, 0), ('Right', 0, 1, 0), ('Down', 0, 0, 2)])
r.fill(1, 7, 16, 16, 'W')                                  # ledge under the high left door (stand on y17)
r.rope(8, 1, 16)                                           # rope up to it (beside the drop lane)
r.fill(15, 20, 4, 4, 'W'); r.fill(16, 21, 8, 8, 'W')       # resin ledges (stand on y5, y9)
r.put(3, 1, 'P'); r.put(12, 1, 'R')
r.spawn('h', 5, 1); r.spawn('s', 18, 9)
r.spawn('w', 18, 5, set='B'); r.spawn('h', 5, 1, set='B')

# Beetle Run (2x1): a long open lane for beetle charges; planks and a high ledge to hop out of the way
r = room('Mock_BeetleRun', (2, 1), 'TrunkInside',
         'beetle run: a long heartwood lane where beetles charge end to end; hop onto the planks and drop on them after they pass',
         ['BarkBeetle', 'TermiteSoldier', 'PillbugRoller'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 1, 0, 1)])
r.fill(8, 15, 3, 3, '_'); r.fill(20, 27, 3, 3, '_')        # low planks (stand on y4)
r.fill(20, 27, 7, 7, 'W')                                  # high ledge (stand on y8)
r.put(2, 1, 'P'); r.put(24, 4, 'R')
r.spawn('b', 16, 1); r.spawn('e', 24, 8)
r.spawn('b', 30, 1, set='B'); r.spawn('u', 12, 1, set='B')

# Pillbug Bowl (1x1, exit): raised doors, logs down into a bowl with the hole in the middle; pillbugs roll across
r = room('Mock_PillbugBowl', (1, 1), 'TrunkInside',
         'pillbug bowl: pillbugs roll across a sunken floor around the exit hole; fight from the logs and ledges',
         ['PillbugRoller', 'SporePuff', 'TermiteSoldier'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Down', 0, 0, 1)])
r.fill(1, 7, 5, 5, 'W'); r.fill(16, 22, 5, 5, 'W')         # wide ledges under the doors (stand on y6)
r.fill(8, 9, 1, 2, 'L'); r.fill(14, 15, 1, 2, 'L')         # logs: step between the floor and the ledges
r.put(2, 6, 'P'); r.put(20, 6, 'R')
r.spawn('u', 4, 1)
r.spawn('u', 19, 1, set='B'); r.spawn('p', 5, 6, set='B')

# Moss Shelf (2x1 outcrop): mossy shelves stepping up and down outside the bark; crows overhead
r = room('Mock_MossShelf', (2, 1), 'TrunkOutcrop',
         'moss shelf: mossy shelves step up and down outside the trunk; crows dive while a rat holds the shelves',
         ['CrowBomber', 'RoninRat', 'LeafMantis', 'CaterpillarCrawler'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1)])
r.fill(16, 21, 4, 4, '-'); r.fill(26, 31, 8, 8, '-'); r.fill(36, 41, 4, 4, '-')   # shelves (stand on y5, y9, y5)
r.put(2, 1, 'P'); r.put(24, 1, 'R')
r.spawn('k', 28, 13); r.spawn('r', 18, 5)
r.spawn('m', 38, 5, set='B'); r.spawn('c', 29, 9, set='B')

# Woodpecker Holes (1x1 outcrop): bark pocked with holes; a platform up to the raised right door
r = room('Mock_WoodpeckerHoles', (1, 1), 'TrunkOutcrop',
         'woodpecker holes: bark pocked with old holes; a squirrel darts along the floor while a mantis guards the step',
         ['FlyingSquirrel', 'LeafMantis', 'SniperCrow', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 0, 0, 1)])
r.fill(12, 16, 3, 3, '-')                                  # platform (stand on y4)
r.fill(18, 22, 5, 5, 'W')                                  # ledge under the raised right door (stand on y6)
r.fill(7, 7, 9, 14, 'B'); r.fill(4, 4, 11, 14, 'B')        # bark ridges hanging from above
r.put(2, 1, 'P'); r.put(9, 1, 'R')
r.spawn('y', 6, 1); r.spawn('m', 14, 4)
r.spawn('x', 11, 12, set='B'); r.spawn('r', 20, 6, set='B')

# Bracket Steps (1x2 outcrop): bracket fungus shelves zigzag up the outside of the trunk to the high right door
r = room('Mock_BracketSteps', (1, 2), 'TrunkOutcrop',
         'bracket steps: shelf fungus zigzags up the outside of the trunk; caterpillars crawl the shelves, a mantis waits above',
         ['CaterpillarCrawler', 'LeafMantis', 'FlyingSquirrel', 'WeaverSpider', 'CrowBomber'],
         [('Left', 0, 1, 0), ('Right', 0, 0, 0)])
r.fill(15, 20, 4, 4, 'W'); r.fill(4, 9, 8, 8, 'W'); r.fill(15, 20, 12, 12, 'W')   # shelves (stand on y5, y9, y13)
r.fill(17, 22, 16, 16, 'W')                                # ledge under the high right door (stand on y17)
r.put(2, 1, 'P'); r.put(19, 5, 'R')
r.spawn('c', 6, 9); r.spawn('m', 17, 13); r.spawn('y', 12, 1)
r.spawn('w', 16, 5, set='B'); r.spawn('k', 12, 25, set='B')

# Squirrel Drey (1x1 outcrop): leaf platforms up to a squirrel's drey; open sky above
r = room('Mock_SquirrelDrey', (1, 1), 'TrunkOutcrop',
         'squirrel drey: leaf platforms climb to a squirrel nest; squirrels glide between them while a crow circles',
         ['FlyingSquirrel', 'CrowBomber', 'RoninRat', 'SniperCrow'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 2)])
r.fill(3, 8, 4, 4, '-'); r.fill(9, 14, 8, 8, '-')          # leaf platforms (stand on y5, y9)
r.put(2, 1, 'P'); r.put(11, 9, 'R')
r.spawn('y', 12, 1); r.spawn('k', 6, 12)
r.spawn('r', 5, 5, set='B'); r.spawn('x', 12, 13, set='B')

# ============================================================== Roots rooms (Nov 30)
# Built around the Roots enemies: j Rat King (splits into 3 rats), i Cave Cricket (leaps + stomps), z Giant Earthworm
# (breaches out of the floor), t Harvestman (crawls through solids). Roots unlocks: Roots 1 = Cricket, Worm, Rat,
# Crawler, Bat Roost, Harvestman; Roots 2 = + Rat King, Spider, Termite, Pillbug; Roots 3 = + Brute, Snail, Frog.

# Root Cache (1x1): the Roots treasure room (treasure-only).
r = room('Mock_RootCache', (1, 1), 'Roots',
         'root cache: a hollow under the roots where a magpie buried its loot; the item sits on an old tin',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Left', 0, 0, 1), ('Right', 0, 0, 1)])
r.allowed = ['Treasure']
r.fill(9, 14, 1, 1, 'W')                                   # the old tin (the item stands on it)
r.fill(5, 6, 1, 2, 'L'); r.fill(17, 18, 1, 2, 'L')        # root knots: step up toward the ledges
r.fill(1, 3, 5, 5, 'W'); r.fill(20, 22, 5, 5, 'W')        # ledges under the higher doors
r.fill(7, 7, 12, 14, 'B'); r.fill(16, 16, 11, 14, 'B')    # roots hanging from above
r.put(2, 1, 'P'); r.put(11, 2, 'R')

# Secret Burrow (1x1): the Roots secret room (secret-only, like the Trunk's Secret Nook).
r = room('Mock_SecretBurrow', (1, 1), 'Roots',
         'secret burrow: a forgotten burrow full of buried junk, glowing faintly',
         [], [('Left', 0, 0, 0), ('Right', 0, 0, 0)])
r.allowed = ['Secret']
r.fill(8, 15, 1, 1, 'W')
r.fill(3, 5, 4, 4, '-'); r.fill(18, 20, 4, 4, '-')
r.fill(6, 6, 12, 14, 'B'); r.fill(17, 17, 11, 14, 'B')
r.put(2, 1, 'P'); r.put(11, 2, 'R')

# Worm Flats (2x1): a long open dirt floor for the earthworm, planks to dodge onto
r = room('Mock_WormFlats', (2, 1), 'Roots',
         'worm flats: a long soft dirt floor where the earthworm breaches; hop onto the planks and hit it as it arcs',
         ['Earthworm', 'Harvestman', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 1, 0, 1)])
r.fill(8, 15, 3, 3, '_'); r.fill(22, 29, 3, 3, '_'); r.fill(39, 45, 3, 3, '_')   # planks (stand on y4)
r.fill(20, 27, 13, 14, 'B')                                # roots overhead
r.put(2, 1, 'P'); r.put(32, 1, 'R')
r.spawn('z', 24, 1)
r.spawn('z', 16, 1, set='B'); r.spawn('t', 34, 10, set='B')

# Cricket Cavern (1x2, exit): ledges zigzag up a tall cavern; crickets leap between them; the hole is in the middle
r = room('Mock_CricketCavern', (1, 2), 'Roots',
         'cricket cavern: wide ledges zigzag up a tall cave; crickets fling themselves between them, so read the shadows',
         ['CaveCricket', 'Harvestman', 'BatRoost'], [('Left', 0, 0, 0), ('Right', 0, 1, 0), ('Down', 0, 0, 1)])
r.fill(14, 22, 4, 4, 'W'); r.fill(1, 9, 8, 8, 'W'); r.fill(14, 22, 12, 12, 'W'); r.fill(1, 9, 16, 16, 'W')  # stand on 5, 9, 13, 17
r.fill(14, 20, 20, 20, 'W')                                # a high perch (stand on y21)
r.put(3, 1, 'P'); r.put(18, 1, 'R')
r.spawn('i', 5, 9); r.spawn('i', 18, 13)
r.spawn('i', 17, 21, set='B'); r.spawn('t', 12, 22, set='B'); r.spawn('v', 6, 28, set='B')

# Rat King Court (2x1, exit): a wide floor with low stumps for cover; the Rat King holds court in the middle
r = room('Mock_RatKingCourt', (2, 1), 'Roots',
         'rat king court: a wide floor with low stumps; the rat king lumbers at you, then bursts into three when hurt',
         ['RatKing', 'RoninRat', 'CaveCricket', 'Harvestman'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 1), ('Down', 1, 0, 1)])
r.fill(16, 17, 1, 2, 'L'); r.fill(30, 31, 1, 2, 'L')       # stumps (cover, stand on y3)
r.fill(19, 28, 5, 5, '_')                                  # a plank over the middle (stand on y6)
r.put(2, 1, 'P'); r.put(24, 6, 'R')
r.spawn('j', 24, 1)
r.spawn('j', 22, 1, set='B'); r.spawn('t', 40, 10, set='B')
r.spawn('r', 24, 1, set='C'); r.spawn('i', 40, 1, set='C')

# Hanging Roots (1x1): a cramped cellar of hanging roots; a rope up to the left ledge; things crawl the walls
r = room('Mock_HangingRoots', (1, 1), 'Roots',
         'hanging roots: a cramped cellar of hanging roots; harvestmen crawl through them while a bat roost hangs above',
         ['Harvestman', 'BatRoost', 'RoninRat', 'CaterpillarCrawler'], [('Left', 0, 0, 1), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.fill(1, 4, 5, 5, 'W')                                    # ledge under the left door (stand on y6)
r.rope(6, 1, 5)                                            # a root to climb
r.fill(17, 17, 9, 14, 'B'); r.fill(20, 20, 11, 14, 'B'); r.fill(3, 3, 11, 14, 'B')   # hanging roots
r.put(21, 1, 'P'); r.put(12, 1, 'R')
r.spawn('t', 12, 7); r.spawn('v', 18, 8)
r.spawn('r', 16, 1, set='B'); r.spawn('t', 8, 10, set='B')

# Buried Junk (2x1, exit): a buried tin can and a plank off it; the worm breaches past it, crickets use the can
r = room('Mock_BuriedJunk', (2, 1), 'Roots',
         'buried junk: a giant rusted tin can half-buried in the dirt; crickets leap off it while the worm breaches around it',
         ['CaveCricket', 'Earthworm', 'Harvestman', 'RoninRat'],
         [('Left', 0, 0, 0), ('Right', 1, 0, 1), ('Down', 0, 0, 1)])
r.fill(20, 27, 1, 3, 'W')                                  # the tin can (stand on y4)
r.fill(28, 34, 6, 6, '_')                                  # a plank off it (stand on y7)
r.fill(40, 41, 1, 2, 'L'); r.fill(43, 46, 1, 5, 'W')       # step + ledge under the raised right door
r.put(2, 1, 'P'); r.put(31, 1, 'R')
r.spawn('z', 34, 1); r.spawn('i', 24, 4)
r.spawn('i', 8, 1, set='B'); r.spawn('t', 30, 10, set='B')

# Glow Pool (1x1, exit): glowing fungus ledges over a pool hole; a crawler on the ledge, a cricket below
r = room('Mock_GlowPool', (1, 1), 'Roots',
         'glow pool: bioluminescent fungus ledges over a sinkhole; drop through it to go deeper',
         ['CaterpillarCrawler', 'CaveCricket', 'RoninRat', 'Harvestman'], [('Left', 0, 0, 0), ('Up', 0, 0, 0), ('Down', 0, 0, 2)])
r.fill(8, 13, 4, 4, 'W')                                   # fungus ledge (stand on y5)
r.fill(14, 21, 7, 7, '_')                                  # plank high over the hole (stand on y8)
r.put(2, 1, 'P'); r.put(15, 1, 'R')
r.spawn('c', 10, 5); r.spawn('i', 12, 1)
r.spawn('r', 10, 5, set='B'); r.spawn('t', 16, 12, set='B')

# Taproot Shaft (1x3, exit): drop down a long shaft beside the taproot; ledges zigzag back up; crickets on the ledges
r = room('Mock_TaprootShaft', (1, 3), 'Roots',
         'taproot shaft: a long drop beside the taproot; ledges zigzag the walls, crickets leap across, the exit is at the bottom',
         ['CaveCricket', 'Harvestman', 'RoninRat', 'Earthworm'],
         [('Up', 0, 0, 2), ('Left', 0, 1, 0), ('Down', 0, 2, 0)])
for k in range(10):                                         # stand on 5, 9, 13 … 41, zigzagging up the left side
    y = 4 + 4 * k                                           # (the drop lane on the right, x16-21, stays clear)
    if k % 2 == 0: r.fill(9, 14, y, y, 'W')
    else: r.fill(1, 6, y, y, 'W')
r.put(12, 1, 'P'); r.put(12, 5, 'R')
r.spawn('i', 12, 13); r.spawn('i', 4, 25); r.spawn('t', 12, 30)
r.spawn('r', 12, 21, set='B'); r.spawn('z', 17, 1, set='B'); r.spawn('t', 18, 36, set='B')

# Worm Trench (1x1, exit): raised doors, a soft floor between them with the hole in the middle; the worm breaches here
r = room('Mock_WormTrench', (1, 1), 'Roots',
         'worm trench: a soft floor between two ledges; the worm surges up under you, so jump to the ledges when the dirt ripples',
         ['Earthworm', 'Harvestman', 'CaveCricket'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Down', 0, 0, 1)])
r.fill(1, 5, 5, 5, 'W'); r.fill(18, 22, 5, 5, 'W')         # ledges under the doors (stand on y6)
r.rope(6, 1, 5); r.rope(17, 1, 5)                          # roots to climb back up
r.put(2, 6, 'P'); r.put(20, 6, 'R')
r.spawn('z', 4, 1)
r.spawn('z', 19, 1, set='B'); r.spawn('t', 12, 10, set='B')

# Root Knot (1x1): a small knotted hollow (also fits a shop or bath)
r = room('Mock_RootKnot', (1, 1), 'Roots',
         'root knot: a small hollow inside a knot of roots, with a plank to fight from',
         ['RoninRat', 'CaveCricket', 'Harvestman', 'CaterpillarCrawler'], [('Left', 0, 0, 0), ('Right', 0, 0, 0)])
r.fill(8, 15, 3, 3, '_')                                   # plank (stand on y4)
r.fill(9, 14, 13, 14, 'B')                                 # the knot overhead
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('r', 12, 4); r.spawn('t', 18, 10)
r.spawn('i', 12, 1, set='B'); r.spawn('c', 11, 4, set='B')

# Cricket Bridges (2x1): a plank bridge over a thorny root pit; crickets leap onto the bridge and stomp it
r = room('Mock_CricketBridges', (2, 1), 'Roots',
         'cricket bridges: a long plank bridge over thorny roots; crickets leap onto it and stomp, so stay airborne',
         ['CaveCricket', 'Harvestman', 'RoninRat'], [('Left', 0, 0, 0), ('Right', 1, 0, 0), ('Up', 0, 0, 0)])
r.fill(14, 33, 1, 1, 'X')                                  # thorny roots
r.fill(11, 13, 1, 2, 'L'); r.fill(34, 36, 1, 2, 'L')       # stumps up to the bridge (stand on y3)
r.fill(14, 33, 4, 4, '_')                                  # the bridge (stand on y5)
r.fill(20, 27, 8, 8, 'W')                                  # a high ledge (stand on y9)
r.put(6, 1, 'P'); r.put(40, 1, 'R')
r.spawn('i', 24, 9); r.spawn('i', 16, 5)
r.spawn('t', 24, 12, set='B'); r.spawn('r', 30, 5, set='B')

# ============================================================== Boss 3 arena (Dec 2)
# Old Brock's dojo: a plain 2x2 like the other boss arenas (a duel needs open floor: his dig ripple runs along it).
# He meditates at R (the middle); you drop in at P. Shelved: only Floor_Boss3 uses it.
r = room('Mock_BrockDojo', (2, 2), 'Roots',
         'boss arena: Old Brock\'s dojo among the roots, open floor for a duel: combos, counter stance, dig bursts, thrown dirt',
         [], [])
r.allowed = ['Boss']
r.put(4, 1, 'P'); r.put(24, 1, 'R')

# ============================================================== Duel rooms (Dec 2026): 1x1, 1–3 enemies, hard sets
# Silksong-sized fights (GameDesign "Direction (Dec 2026)"): each room is built around one or two job enemies, with a
# floor-1 / level-1 set A and harder sets B/C. Digits are the enemies that came after the 26 letters ran out:
# 1 Shrike Duelist, 2 Woodpecker Sentinel, 3 Assassin Bug, 4 Stag Gladiator, 5 Mole Cricket Drummer, 6 Toad Shaman,
# 7 Acorn Weevil.
ENEMY.update({'1': (150, 150, 165), '2': (60, 60, 70), '3': (120, 65, 50), '4': (80, 55, 35), '5': (130, 95, 65),
              '6': (115, 140, 90), '7': (140, 95, 50)})

# ---- Canopy
# Duel Branch: an open floor for a straight duel; low perches to reset, a high perch to drop from
r = room('Mock_DuelBranch', (1, 1), 'Canopy',
         'duel branch: an open floor for a one-on-one; low perches to reset on, a high perch to drop from',
         ['RoninRat', 'ShrikeDuelist', 'AssassinBug'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.fill(3, 6, 4, 4, '-'); r.fill(17, 20, 4, 4, '-')         # low perches (stand on y5)
r.fill(9, 14, 8, 8, '-')                                   # high perch (stand on y9)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('r', 15, 1); r.spawn('r', 8, 1, wave=2)
r.spawn('1', 16, 1, set='B')
r.spawn('3', 15, 1, set='C'); r.spawn('3', 18, 5, set='C')

# Viper Eaves: vines hang from two low eaves; the plank under the gap is the only high ground, and it's in their reach
r = room('Mock_ViperEaves', (1, 1), 'Canopy',
         'viper eaves: vipers hang from low eaves on both sides, so fight on the floor between their strikes',
         ['VineViper', 'RoninRat', 'TongueFrog', 'BurrHedgehog'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.fill(1, 7, 11, 14, 'B'); r.fill(16, 22, 11, 14, 'B')    # the eaves (vipers hang under them)
r.fill(9, 14, 3, 3, '_')                                   # center plank (stand on y4)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('l', 4, 10); r.spawn('l', 19, 10); r.spawn('r', 11, 4, wave=2)
r.spawn('l', 4, 10, set='B'); r.spawn('f', 18, 1, set='B')
r.spawn('l', 19, 10, set='C'); r.spawn('o', 6, 1, set='C')

# Moth Glade: open sky for moths over your head; the hedgehog set makes you pick when to pogo
r = room('Mock_MothGlade', (1, 1), 'Canopy',
         'moth glade: open air where moths hover over you; pogo them, but not while the hedgehog is under you',
         ['CaterpillarCrawler', 'CrowBomber', 'DustwingMoth', 'ShellbackSnail', 'BurrHedgehog'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 1), ('Up', 0, 0, 0)])
r.fill(18, 22, 5, 5, 'W'); r.fill(14, 16, 3, 3, '-')       # ledge under the right door (y6), a step to it (y4)
r.fill(6, 10, 7, 7, '-')                                   # high perch (stand on y8)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('c', 8, 8); r.spawn('k', 12, 12)
r.spawn('d', 12, 9, set='B'); r.spawn('s', 20, 6, set='B')
r.spawn('o', 12, 1, set='C'); r.spawn('d', 8, 11, set='C'); r.spawn('d', 16, 11, set='C', wave=2)

# Woodpecker Well: two bark columns hang from the ceiling for the woodpecker to cling to; it drills through the plank
r = room('Mock_WoodpeckerWell', (1, 1), 'Canopy',
         'woodpecker well: bark columns hang from the ceiling; the woodpecker clings between moves, so hit it on the wall',
         ['TermiteSoldier', 'CrowBomber', 'WoodpeckerSentinel', 'RoninRat', 'CicadaShrieker'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.fill(7, 8, 8, 14, 'B'); r.fill(15, 16, 8, 14, 'B')      # hanging columns
r.fill(10, 13, 3, 3, '_')                                  # plank (stand on y4); the drill goes through it
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('e', 18, 1); r.spawn('k', 11, 11)
r.spawn('2', 4, 9, set='B'); r.spawn('r', 18, 1, set='B', wave=2)
r.spawn('2', 19, 9, set='C'); r.spawn('a', 11, 4, set='C')

# Shield Court: raised doors, logs down to a sunken court; a toad shields whatever is fighting you from a ledge
r = room('Mock_ShieldCourt', (1, 1), 'Canopy',
         'shield court: a toad shaman shields the brawler from a ledge; reach the toad, or break the shield first',
         ['RoninRat', 'TermiteSoldier', 'ToadShaman', 'BarkBeetle', 'QuillBrute'],
         [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Up', 0, 0, 1)])
r.fill(1, 5, 5, 5, 'W'); r.fill(18, 22, 5, 5, 'W')         # ledges under the doors (stand on y6)
r.fill(6, 7, 1, 2, 'L'); r.fill(16, 17, 1, 2, 'L')         # logs (stand on y3)
r.fill(9, 14, 8, 8, '-')                                   # high perch (stand on y9)
r.put(2, 6, 'P'); r.put(11, 1, 'R')
r.spawn('r', 11, 1); r.spawn('e', 12, 9)
r.spawn('b', 11, 1, set='B'); r.spawn('6', 20, 6, set='B')
r.spawn('q', 12, 1, set='C'); r.spawn('6', 3, 6, set='C')

# ---- Trunk
# Gladiator Pit: thorns under both ledges; the stag throws you toward them
r = room('Mock_GladiatorPit', (1, 1), 'TrunkInside',
         'gladiator pit: thorns under both ledges, and the stag throws you toward the nearest thorns; get behind it',
         ['RoninRat', 'AmberSlug', 'StagGladiator', 'TermiteSoldier'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Up', 0, 0, 1)])
r.fill(1, 4, 5, 5, 'W'); r.fill(19, 22, 5, 5, 'W')         # ledges under the doors (stand on y6)
r.fill(1, 4, 1, 1, 'X'); r.fill(19, 22, 1, 1, 'X')         # thorns under them
r.fill(6, 8, 3, 3, '_'); r.fill(15, 17, 3, 3, '_')         # planks: floor ↔ ledges (stand on y4)
r.put(2, 6, 'P'); r.put(11, 1, 'R')
r.spawn('r', 11, 1); r.spawn('g', 14, 1)
r.spawn('4', 13, 1, set='B')
r.spawn('4', 13, 1, set='C'); r.spawn('e', 7, 4, set='C', wave=2)

# Assassin Gallery: an upper walkway reached by two ropes; the bug blinks behind you wherever you stand
r = room('Mock_AssassinGallery', (1, 1), 'TrunkInside',
         'assassin gallery: an upper walkway on two ropes; borers or assassin bugs, who blink in behind you',
         ['HeartwoodBorer', 'AssassinBug', 'ShellbackSnail'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 0)])
r.fill(1, 8, 7, 7, 'W'); r.fill(15, 22, 7, 7, 'W')         # walkway halves (stand on y8)
r.rope(9, 1, 7); r.rope(14, 1, 7)
r.fill(11, 12, 11, 14, 'B')                                # a knot hanging over the gap
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('h', 6, 1); r.spawn('h', 17, 1)
r.spawn('3', 6, 1, set='B'); r.spawn('3', 18, 8, set='B')
r.spawn('3', 17, 1, set='C'); r.spawn('s', 4, 8, set='C')

# Resin Ring (exit): the hole is in the middle, a plank over it; snails hold the two floor halves
r = room('Mock_ResinRing', (1, 1), 'TrunkInside',
         'resin ring: a floor split by the exit hole, a plank over it, perches above; snails or a brute hold the halves',
         ['AmberSlug', 'TermiteSoldier', 'ShellbackSnail', 'RoninRat', 'QuillBrute'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Down', 0, 0, 1)])
r.fill(9, 14, 3, 3, '_')                                   # plank over the hole (stand on y4)
r.fill(3, 6, 7, 7, '-'); r.fill(17, 20, 7, 7, '-')         # perches (stand on y8)
r.put(2, 1, 'P'); r.put(4, 8, 'R')
r.spawn('g', 5, 1); r.spawn('e', 18, 8)
r.spawn('s', 5, 1, set='B'); r.spawn('s', 18, 1, set='B'); r.spawn('r', 11, 4, set='B', wave=2)
r.spawn('q', 18, 1, set='C'); r.spawn('e', 4, 8, set='C')

# Borer Heart: a bark column splits the room; borers surface on either side of it
r = room('Mock_BorerHeart', (1, 1), 'TrunkInside',
         'borer heart: a bark column hangs in the middle; borers tunnel under it and surface on your side',
         ['HeartwoodBorer', 'LeafMantis', 'AssassinBug', 'SporePuff'], [('Left', 0, 0, 0), ('Right', 0, 0, 1), ('Up', 0, 0, 2)])
r.fill(17, 22, 5, 5, 'W'); r.fill(13, 15, 3, 3, '_')       # ledge under the right door (y6), plank step (y4)
r.fill(8, 9, 6, 14, 'B')                                   # the column
r.fill(2, 6, 4, 4, 'W')                                    # left ledge (stand on y5)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('h', 11, 1); r.spawn('m', 19, 6)
r.spawn('h', 11, 1, set='B'); r.spawn('3', 4, 5, set='B')
r.spawn('h', 6, 1, set='C'); r.spawn('h', 16, 1, set='C'); r.spawn('p', 4, 5, set='C', wave=2)

# Knot Arena: a big knot in the middle to bait chargers into; a knot of bark overhead holds a nest
r = room('Mock_KnotArena', (1, 1), 'TrunkInside',
         'knot arena: bait chargers into the center knot; planks either side; a nest hangs from the bark above it',
         ['BarkBeetle', 'TermiteSoldier', 'PillbugRoller', 'QuillBrute', 'WaspNest'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 0)])
r.fill(10, 13, 1, 3, 'L')                                  # the knot (stand on y4)
r.fill(3, 7, 5, 5, '_'); r.fill(16, 20, 5, 5, '_')         # planks (stand on y6)
r.fill(9, 14, 10, 14, 'B')                                 # bark overhead
r.put(2, 1, 'P'); r.put(11, 4, 'R')
r.spawn('b', 5, 1); r.spawn('e', 18, 6)
r.spawn('b', 5, 1, set='B'); r.spawn('u', 18, 1, set='B')
r.spawn('q', 18, 1, set='C'); r.spawn('n', 11, 9, set='C')

# ---- Roots
# Drum Hollow: a flat floor for the drummer's ground waves; ledges and a plank to hop onto on the beat
r = room('Mock_DrumHollow', (1, 1), 'Roots',
         'drum hollow: a flat floor carries the drummer\'s ground waves; hop onto the ledges on the beat',
         ['CaveCricket', 'Harvestman', 'MoleCricket', 'BatRoost'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 1)])
r.fill(3, 6, 3, 3, 'W'); r.fill(17, 20, 3, 3, 'W')         # low ledges (stand on y4)
r.fill(9, 14, 6, 6, '_')                                   # plank (stand on y7)
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('i', 11, 7); r.spawn('t', 18, 10)
r.spawn('5', 11, 1, set='B')
r.spawn('5', 11, 1, set='C'); r.spawn('v', 11, 13, set='C')

# Cricket Pit (exit): raised doors, roots down into a pit around the exit hole; crickets leap ledge to ledge
r = room('Mock_CricketPit', (1, 1), 'Roots',
         'cricket pit: crickets leap between the ledges over a pit around the exit hole; stay off the floor when they stomp',
         ['CaveCricket', 'RatKing', 'TongueFrog'], [('Left', 0, 0, 1), ('Right', 0, 0, 1), ('Down', 0, 0, 1)])
r.fill(1, 5, 5, 5, 'W'); r.fill(18, 22, 5, 5, 'W')         # ledges under the doors (stand on y6)
r.rope(6, 1, 5); r.rope(17, 1, 5)                          # roots back up
r.fill(9, 14, 8, 8, '_')                                   # plank over the pit (stand on y9)
r.put(2, 6, 'P'); r.put(20, 6, 'R')
r.spawn('i', 3, 6); r.spawn('i', 20, 6)
r.spawn('i', 11, 9, set='B'); r.spawn('j', 8, 1, set='B')
r.spawn('i', 20, 6, set='C'); r.spawn('f', 8, 1, set='C')

# Worm Ridge: a root ridge splits the floor; the worm breaches on either side of it
r = room('Mock_WormRidge', (1, 1), 'Roots',
         'worm ridge: a root ridge splits the floor; the worm breaches on one side while something holds the planks',
         ['Earthworm', 'RoninRat', 'WeaverSpider', 'ShellbackSnail'], [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 0)])
r.fill(10, 13, 1, 2, 'W')                                  # the ridge (stand on y3)
r.fill(3, 7, 4, 4, '_'); r.fill(16, 20, 4, 4, '_')         # planks (stand on y5)
r.put(2, 1, 'P'); r.put(11, 3, 'R')
r.spawn('z', 6, 1); r.spawn('r', 18, 5)
r.spawn('z', 18, 1, set='B'); r.spawn('w', 5, 5, set='B')
r.spawn('z', 6, 1, set='C'); r.spawn('s', 18, 5, set='C')

# King's Cellar: a cellar floor between two stumps where the rat king (or a rat pack) holds court
r = room('Mock_KingsCellar', (1, 1), 'Roots',
         'king\'s cellar: an open floor between two stumps; a rat pack, the rat king, or a brute with a cricket',
         ['RoninRat', 'RatKing', 'Harvestman', 'QuillBrute', 'CaveCricket'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 0), ('Up', 0, 0, 2)])
r.fill(5, 6, 1, 1, 'L'); r.fill(17, 18, 1, 1, 'L')         # stumps (stand on y2)
r.fill(9, 14, 5, 5, '-')                                   # platform (stand on y6)
r.fill(4, 4, 11, 14, 'B'); r.fill(19, 19, 10, 14, 'B')     # hanging roots
r.put(2, 1, 'P'); r.put(11, 1, 'R')
r.spawn('r', 11, 6); r.spawn('r', 20, 1); r.spawn('r', 8, 1, wave=2)
r.spawn('j', 12, 1, set='B'); r.spawn('t', 4, 9, set='B')
r.spawn('q', 12, 1, set='C'); r.spawn('i', 11, 6, set='C')

# Root Snare (exit): roots hang over a central platform; the exit hole is by the left door
r = room('Mock_RootSnare', (1, 1), 'Roots',
         'root snare: roots hang over a central platform; a roost or a spider holds it while something guards the ledge',
         ['BatRoost', 'CaterpillarCrawler', 'WeaverSpider', 'TermiteSoldier', 'ShellbackSnail', 'TongueFrog'],
         [('Left', 0, 0, 0), ('Right', 0, 0, 1), ('Down', 0, 0, 0)])
r.fill(18, 22, 5, 5, 'W'); r.rope(17, 1, 5)                # ledge under the right door (y6), a root to climb
r.fill(8, 13, 4, 4, '-')                                   # platform (stand on y5)
r.fill(8, 8, 11, 14, 'B'); r.fill(14, 14, 10, 14, 'B')     # hanging roots
r.put(9, 1, 'P'); r.put(11, 5, 'R')
r.spawn('v', 11, 13); r.spawn('c', 10, 5)
r.spawn('w', 11, 5, set='B'); r.spawn('e', 20, 6, set='B')
r.spawn('f', 11, 1, set='C'); r.spawn('s', 20, 6, set='C')

# Shelved rooms: kept and still checked, but built with *Shelved* on, so they're left off every floor.
# (Nov 28: the 2×2 arenas and Spore Spring were shelved, then deleted.)
SHELVED = {'Mock_BossNest', 'Mock_QueenChamber', 'Mock_BrockDojo'}  # the boss arenas: only the boss floors use them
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
