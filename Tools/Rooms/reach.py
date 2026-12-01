"""Approximate reachability checker for room layouts (y up). Base moves only: run, jump (rise 4 onto solid, 3 onto
planks; gaps up to 6), drops, ropes (≈3 past the top), updrafts (land ≤2 rows above the top), mushrooms (rise ≈4.5, 5 with a mantle), pogo orbs (≈2.2 rise: land ≤3 rows above the orb)."""
SOLID = set('#=^BWLT-M')
PLANK = set('_+/\\')  # planks and stair ramps (/ rises right, \ rises left): stand on them, pass up through them
ROPE = set('|+')
from collections import deque

def check(room, opening, gated=None):
    """gated: extra gated side doors as (side, cells, needs). A mock-up door tuple with a 5th item (needs, e.g.
    'DoubleJump') is gated too. A gated door must NOT be reachable with the base moves (else the gate is too easy); you
    must be able to get back down from it; surfaces only reachable from it are fine (they're behind the gate)."""
    g, W, H = room.g, room.W, room.H
    def c(x, y): return g[y][x] if 0 <= x < W and 0 <= y < H else '#'
    gated = list(gated or [])
    plain = []
    for d in room.doors:
        if len(d) > 4 and d[4]: gated.append((d[0], opening(room, *d[:4]), d[4]))
        else: plain.append(tuple(d[:4]))
    doorcells = {cc for d in plain for cc in opening(room, *d)} | {cc for _, cells, _ in gated for cc in cells}
    def cell(x, y):
        if (x, y) in doorcells: return ' '
        return c(x, y)
    def passable(x, y): return 0 <= x < W and 0 <= y < H and cell(x, y) not in SOLID
    def support(x, y): return cell(x, y) in SOLID or cell(x, y) in PLANK
    def standing(x, y): return passable(x, y) and passable(x, y + 1) and y >= 1 and support(x, y - 1) and cell(x, y) != 'X'
    stands = [(x, y) for y in range(1, H - 1) for x in range(1, W - 1) if standing(x, y)]
    S = set(stands)
    # rope runs (a rope column continues through planks)
    ropes = {(x, y) for y in range(H) for x in range(W) if cell(x, y) in ROPE}
    runs = []
    seen = set()
    for (x, y) in sorted(ropes):
        if (x, y) in seen: continue
        y1 = y
        while (x, y1 + 1) in ropes: y1 += 1
        for k in range(y, y1 + 1): seen.add((x, k))
        runs.append((x, y, y1))
    winds = []
    for x in range(W):
        y = 0
        while y < H:
            if cell(x, y) == 'A':
                y0 = y
                while y < H and cell(x, y) == 'A': y += 1
                # an updraft carries you up at 9 u/s; past its top you coast ≈1.1 more, +0.9 mantle: so you can land
                # at most 2 rows above its top cell (the same reach the rope rule below allows past r1)
                winds.append((x, y0, y - 1))
            else: y += 1
    orbs = [(x, y) for y in range(H) for x in range(W) if cell(x, y) == 'O']

    def neighbors(s):
        sx, sy = s
        bounce = cell(sx, sy - 1) == 'M'
        out = set()
        for t in S:
            tx, ty = t
            dx = abs(tx - sx)
            if ty <= sy:
                if dx <= 6 + (sy - ty) // 2: out.add(t)
            else:
                rise = ty - sy
                lim = (4 if cell(tx, ty - 1) in PLANK else 5) if bounce else (3 if cell(tx, ty - 1) in PLANK else 4)  # mushroom ≈4.5 + mantle
                if rise <= lim and dx <= 6: out.add(t)
        # climbing: ropes and updrafts reachable from here
        for (rx, r0, r1) in runs + winds:
            if abs(rx - sx) <= 2 and r0 <= sy + 3 and r1 >= sy - 1:
                top = r1
                for t in S:
                    tx, ty = t
                    if abs(tx - rx) <= 4 and ty <= top + 2 and ty >= min(r0, sy) - 12: out.add(t)
        # pogo orbs (Cuphead-style: touch one in the air, press Jump): the spring is 12.5 u/s against the jump's gravity
        # (3.8 high, 0.46 s to apex) = only ≈2.2 tiles of rise, from as high as the orb's top. So you land at most 3
        # rows above the orb's row.
        for (ox, oy) in orbs:
            if abs(ox - sx) <= 6 and sy - 6 <= oy <= sy + 3:
                for t in S:
                    if abs(t[0] - ox) <= 4 and t[1] - oy <= 3: out.add(t)
        return out

    def reach(start):
        q, got = deque([start]), {start}
        while q:
            s = q.popleft()
            for t in neighbors(s):
                if t not in got: got.add(t); q.append(t)
        return got

    issues = []
    P = next(((x, y) for y in range(H) for x in range(W) if g[y][x] == 'P'), None)
    if P is None or P not in S: issues.append(f'player spawn not standing: {P}'); return issues
    R = reach(P)
    door_stands = []
    behind = set()  # surfaces you only reach from a gated door
    for side, cells, needs in gated:
        if side not in ('Left', 'Right'): issues.append(f'gated {side} door: only side doors can be gated'); continue
        x = 1 if side == 'Left' else W - 2
        yb = min(y for _, y in cells)
        st = (x, yb) if (x, yb) in S else (x, yb - 1)
        if st not in S: issues.append(f'gated {side} door (needs {needs}): no floor at the door ({st})'); continue
        if st in R: issues.append(f'gated {side} door (needs {needs}) is reachable with the base moves: the gate is too easy')
        G = reach(st)
        behind |= G
        if P not in G: issues.append(f'gated {side} door (needs {needs}): you can\'t get back down to the spawn from it')
    for d in plain:
        side = d[0]
        cells = opening(room, *d)
        if side in ('Left', 'Right'):
            x = 1 if side == 'Left' else W - 2
            yb = min(y for _, y in cells)
            st = (x, yb) if (x, yb) in S else (x, yb - 1)   # a 1-tile step up into the doorway is fine
            if st not in S: issues.append(f'{d}: no floor at the door ({st})'); continue
            if st not in R: issues.append(f'{d}: not reachable from the spawn')
            door_stands.append((d, st))
        elif side == 'Up':
            for (x, _) in cells:
                y = H - 2
                while y > 0 and not standing(x, y): y -= 1
                if y <= 0 or cell(x, y) == 'X': issues.append(f'{d}: dropping in at x={x} lands badly (y={y})')
                elif (x, y) not in R: issues.append(f'{d}: landing ({x},{y}) not connected to the spawn')
                elif P not in reach((x, y)): issues.append(f'{d}: dropping in at x={x}, you can\'t get from the landing ({x},{y}) to the rest of the room')
        else:  # Down: walk into the hole
            xs = [x for x, _ in cells]
            near = [(x, 1) for x in (min(xs) - 1, max(xs) + 1)]
            # walk into it from the floor beside it, or drop into it from anything above (a stalk, a ledge)
            above = any(t in R and min(xs) - 1 <= t[0] <= max(xs) + 1 for t in S)
            if not any(n in R for n in near) and not above: issues.append(f'{d}: floor hole not reachable')
    for d, st in door_stands:
        if P not in reach(st): issues.append(f'{d}: can\'t get back to the spawn from this door')
    # markers
    for (letter, x, y, ch, *_) in room.spawns:
        if letter in 'knxvtdl2': continue  # flyers (crows, nest, bat roost, moth, viper, woodpecker) and the Harvestman (on the back wall)
        # caterpillars spawn latched to the nearest surface: a marker against a wall or under a ceiling is fine (Nov 29)
        if letter == 'c' and any(room.g[y + dy][x + dx] in SOLID for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                                 if 0 <= x + dx < room.W and 0 <= y + dy < room.H): continue
        if (x, y) not in S: issues.append(f'marker {letter} at ({x},{y}) not on a surface')
        elif (x, y) not in R: issues.append(f'marker {letter} at ({x},{y}) not reachable from the spawn (a locked fight '
                                            f'could need a double jump)')
    # any surface a walker could be placed on but you can't reach (enemies can be spawned on any standing spot)
    lost = sorted(S - R - behind)
    if lost: issues.append(f'{len(lost)} standing spots unreachable, e.g. {lost[:4]}')
    return issues
