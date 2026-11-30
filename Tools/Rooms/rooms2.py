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

# ============================================================== Boss 1 arena (Nov 30)
# The Nest Mother's arena: a plain 2x2 box, no platforms or hazards (decided: start plain, add structure later).
# No doors: the boss floor is just this room. You drop in at P; she drops in at R (the middle), and her Legendary
# totem rises there when she falls. Shelved, so it's never a normal room; Floor_Boss1's Boss Arena points at it.
r = room('Mock_BossNest', (2, 2), 'Canopy',
         'boss arena: the Nest Mother\'s nest floor, wide open so you can read her feathers, pounces and orbs',
         [], [])
r.allowed = ['Boss']
r.put(4, 1, 'P'); r.put(24, 1, 'R')

# Shelved rooms: kept and still checked, but built with *Shelved* on, so they're left off every floor.
# (Nov 28: the 2×2 arenas and Spore Spring were shelved, then deleted.)
SHELVED = {'Mock_BossNest'}  # the boss arena: only Floor_Boss1 uses it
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
