"""Raccoon animation set built from the idle parts in base.py (posed per frame)."""
import json, sys
from base import *   # W,H,PAL,X0,Y0,HEAD,SCARF_A,SCARF_B,BODY,ARM,LEGS,blank,stamp,outline_layer,png,rgba,tail_layer as _unused

PAL = dict(PAL); PAL['k'] = (214, 220, 232); PAL['K'] = (140, 146, 162)  # blade light / dark

def tail(tip, ctrl, hip=(13.0, 17.0), dx=0, dy=0):
    import math
    L = blank(); p0 = (hip[0] + dx, hip[1] + dy); p1 = ctrl; p2 = tip
    for i in range(201):
        t = i / 200
        x = (1-t)**2*p0[0] + 2*(1-t)*t*p1[0] + t*t*p2[0]
        y = (1-t)**2*p0[1] + 2*(1-t)*t*p1[1] + t*t*p2[1]
        r = 2.6 - 0.6*t if t < 0.85 else (2.0 - (t-0.85)*6)
        band = 't' if (int(t*7) % 2 == 1 or t > 0.86) else 's'
        for yy in range(int(y-r)-1, int(y+r)+2):
            for xx in range(int(x-r)-1, int(x+r)+2):
                if (xx-x)**2 + (yy-y)**2 <= r*r:
                    X, Y = X0+xx, Y0+yy
                    if 0 <= X < W and 0 <= Y < H: L[Y][X] = band
    return L

def eyes(rows, mode):
    rows = list(rows)
    if mode == 'closed':
        rows[6] = rows[6].replace('ww', 'mm'); rows[7] = rows[7][:16] + 'll' + rows[7][18:]
    elif mode == 'squint':
        rows[6] = rows[6].replace('ww', 'mm')
    return rows

def at(rows, row):
    """Pad a short sprite so its first line lands on local row `row`."""
    return [""] * row + list(rows)

# ---------------------------------------------------------------- legs (local rows 19-22)
LEGS_RUN = [
    at(["..............dd...dd", ".............dd.....dd", "............dd.......dd", "..........ppp........ppp"], 19),
    at(["..............ddddd", "..............dd.ddd", "..............dd...pp", ".............ppp"], 19),
    at(["..............dd...dd", "..............ddd..dd", "...............dd...dd", "..............ppp...ppp"], 19),
    at(["..............ddddd", "...............dddd.", ".............ppdd", "...............ppp"], 19),
]
LEGS_TUCK = at(["..............ddddd", ".............dd..ddd", ".............pp...pp"], 19)
LEGS_DANGLE = at(["..............dd...dd", "..............dd...dd", "..............dd...dd", "..............pp...pp"], 19)
LEGS_SQUAT = at([".............ddd...ddd", "............ppp.....ppp"], 21)
LEGS_HALF = at(["..............dd...dd", ".............dd.....dd", "............ppp.....ppp"], 20)
LEGS_DASH = at(["..........ddddd", "........ddddd.dd", "......pp......pp"], 19)
LEGS_KNEEL = at([".............dddd", "............dddddddpp", "............pp"], 20)
LEGS_SPLAY = at(["", ".........pdddd.....ddddp"], 21)
LEGS_CROSS = at(["............dddddddddd", "...........pppddddddppp"], 21)

# ---------------------------------------------------------------- scarves (local rows 11-14)
SCARF_TRAIL = at(["............rrrrrrrrrrrrr", "......RRRRrrRRrrrrrrrrrrR", "...RRRrr"], 11)
SCARF_TRAIL2 = at(["............rrrrrrrrrrrrr", ".......RRRrrrRrrrrrrrrrrR", "....RRrr...", "..RR"], 11)
SCARF_UP = at(["........R", ".........RR", "..........rrrrrrrrrrrrrrr", "...........RRRrrrrrrrrrrR"], 9)
SCARF_DOWN = at(["............rrrrrrrrrrrrr", "...........RRrrrrrrrrrrrR", "..........Rr", "..........R", "..........R"], 11)

# ---------------------------------------------------------------- arms + blade (top layer, local coords)
# 'd' arm, 'p' paw, 'K' blade edge/back, 'k' blade, 'w' glint
ARM_IDLE = ARM
ARM_BACK = at([".........w", ".........kK", "..........kK", "...........kK", "............kK", ".............p", "..............dd",
               "...............ddd"], 6)          # windup: blade raised behind the head
ARM_STRIKE = at(["", "..................dddddpkkkkkkkkw", "...................KKKKKKKKKKKK"], 14)                     # extended forward
ARM_STRIKE = at(["..................dddddpKkkkkkkkkkw"], 15)
ARM_FOLLOW = at(["....................ddd", "......................dp", ".......................kK", "........................kK", ".........................kw"], 15)
ARM_UP_BACK = at(["....................dd", ".....................dd", "......................pkkkkw", "......................KKKKK"], 14)                  # windup: blade low in front
ARM_UP = at([".............................w", ".............................k", "............................kK", "............................kK",
             "............................kK", "............................kK", "............................kK", "............................pp",
             "...........................dd", "..........................dd", ".........................dd", "........................dd",
             ".......................dd", "......................dd"], -3)
ARM_UP_FOLLOW = at(["..............................w", ".............................kK", "............................kK", "...........................kK",
                    "..........................pp", ".........................dd", "........................dd", ".......................dd",
                    "......................dd"], 4)
ARM_DOWN = at(["...................dd", "...................dd", "...................dd", "..................pp", "..................kK", "..................kK",
               "..................kK", "..................kK", "..................kK", "...................w"], 16)
ARM_GUARD = at(["...........................k", "...........................kK", "...........................kK", "...........................kK",
                "...........................kK", "........................dddpp", "...........................kK", "...........................kK",
                "...........................K"], 9)
ARM_GUARD_GLINT = at(["..........................w.w", "...........................w", "..........................wkw", "...........................kK",
                      "...........................kK", "...........................kK", "...........................kK", "........................dddpp",
                      "...........................kK", "...........................kK", "...........................K"], 7)
ARM_FLAIL = at(["........................pp", ".......................dd", "......................dd", ".....................dd"], 10)
ARM_PRAY = at(["", "....................pp", "...................ddp"], 14)
ARM_LIMP = at(["..................dd", "...................pp"], 17)

def frame(legs=None, scarf=SCARF_A, arm=ARM_IDLE, torso=(0, 0), head=(0, 0), tailp=((1.5, 10), (1.0, 21.5)), eye='open',
          legs_dy=0, blade_layer=False, arm_dy=0):
    tx, ty = torso; hx, hy = head
    L = {n: blank() for n in ('Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade')}
    L['Tail'] = tail(tailp[0], tailp[1], dx=tx, dy=ty)
    stamp(L['Legs'], legs if legs is not None else LEGS, 0, legs_dy)
    stamp(L['Body'], BODY, tx, ty)
    stamp(L['Head'], eyes(HEAD, eye), tx + hx, ty + hy)
    stamp(L['Scarf'], scarf, tx + hx, ty + hy)
    stamp(L['Blade' if blade_layer else 'Body'], arm, tx, ty + arm_dy)
    L['Outline'] = outline_layer([L[n] for n in ('Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade')])
    return L

IDLE_TAIL = lambda tip: ((1.5, tip), (1.0, 21.5))
TAIL_BACK = ((-3, 14), (3, 19))
TAIL_BACK2 = ((-3, 12), (3, 19))
TAIL_UP = ((2, 4), (1, 16))
TAIL_DOWN = ((0, 22), (2, 22))
TAIL_STRAIGHT = ((-6, 16), (4, 17))
TAIL_LIMP = ((-4, 22), (4, 22))

ANIMS = []  # (tag, [(frame, duration)], loop)
ANIMS.append(('idle', [(frame(None, s, ARM_IDLE, (0, b), tailp=IDLE_TAIL(t)), d)
                       for (b, t, s, d) in [(0, 10, SCARF_A, 0.18), (0, 9, SCARF_B, 0.14), (1, 9, SCARF_A, 0.18), (1, 10, SCARF_B, 0.14)]], True))
ANIMS.append(('run', [(frame(LEGS_RUN[i], [SCARF_TRAIL, SCARF_TRAIL2][i % 2], ARM_IDLE, (1, [0, -1, 0, -1][i]),
                             tailp=[TAIL_BACK, TAIL_BACK2][i % 2]), 0.09) for i in range(4)], True))
ANIMS.append(('jump', [(frame(LEGS_TUCK, SCARF_DOWN, ARM_IDLE, (0, -1), tailp=TAIL_DOWN), 0.2)], True))
ANIMS.append(('fall', [(frame(LEGS_DANGLE, s, ARM_IDLE, (0, 0), tailp=TAIL_UP), 0.12) for s in (SCARF_UP, SCARF_A)], True))
ANIMS.append(('land', [(frame(LEGS_SQUAT, SCARF_DOWN, ARM_IDLE, (0, 2)), 0.06), (frame(LEGS_HALF, SCARF_A, ARM_IDLE, (0, 1)), 0.07)], False))
ANIMS.append(('dash', [(frame(LEGS_DASH, s, ARM_IDLE, (3, 1), (1, 1), tailp=TAIL_STRAIGHT, eye='squint'), 0.05)
                       for s in (SCARF_TRAIL, SCARF_TRAIL2)], True))
ANIMS.append(('attack', [(frame(LEGS, SCARF_A, ARM_BACK, (-1, 0), blade_layer=True), 0.03),
                         (frame(LEGS_HALF, SCARF_TRAIL, ARM_STRIKE, (2, 1), (1, 0), tailp=TAIL_BACK, blade_layer=True), 0.08),
                         (frame(LEGS_HALF, SCARF_TRAIL2, ARM_FOLLOW, (1, 1), blade_layer=True), 0.1)], False))
ANIMS.append(('attack_up', [(frame(LEGS, SCARF_A, ARM_UP_BACK, (0, 1), blade_layer=True), 0.03),
                            (frame(LEGS, SCARF_DOWN, ARM_UP, (0, -1), (0, -1), blade_layer=True), 0.08),
                            (frame(LEGS, SCARF_A, ARM_UP_FOLLOW, (0, 0), blade_layer=True), 0.1)], False))
ANIMS.append(('attack_down', [(frame(LEGS_TUCK, SCARF_UP, ARM_DOWN, (0, -3), tailp=TAIL_UP, legs_dy=-3, blade_layer=True), 0.08),
                              (frame(LEGS_TUCK, SCARF_A, ARM_DOWN, (0, -3), tailp=TAIL_UP, legs_dy=-3, blade_layer=True), 0.12)], False))
ANIMS.append(('parry', [(frame(LEGS_HALF, SCARF_A, a, (-1, 1), blade_layer=True), 0.08) for a in (ARM_GUARD, ARM_GUARD_GLINT)], True))
ANIMS.append(('parry_success', [(frame(LEGS_HALF, SCARF_TRAIL, ARM_STRIKE, (2, 1), (1, 0), tailp=TAIL_BACK, blade_layer=True), 0.08),
                                (frame(LEGS_HALF, SCARF_TRAIL2, ARM_FOLLOW, (1, 1), blade_layer=True), 0.12),
                                (frame(LEGS, SCARF_A, ARM_IDLE, (0, 0)), 0.1)], False))
ANIMS.append(('hurt', [(frame(LEGS_DANGLE, s, ARM_FLAIL, (-1, 0), (-1, -1), tailp=TAIL_UP, eye='closed', blade_layer=True), 0.08)
                       for s in (SCARF_UP, SCARF_B)], True))
ANIMS.append(('focus', [(frame(LEGS_CROSS, s, ARM_PRAY, (0, b), eye='closed', tailp=IDLE_TAIL(t)), 0.25)
                        for (s, b, t) in [(SCARF_A, 3, 12), (SCARF_B, 2, 11)]], True))
ANIMS.append(('death', [(frame(LEGS_DANGLE, SCARF_UP, ARM_FLAIL, (-1, 0), (-1, -1), tailp=TAIL_UP, eye='closed'), 0.12),
                        (frame(LEGS_KNEEL, SCARF_DOWN, ARM_LIMP, (0, 3), (1, 1), tailp=TAIL_LIMP, eye='closed'), 0.18),
                        (frame(LEGS_SPLAY, SCARF_DOWN, ARM_LIMP, (0, 5), (3, 6), tailp=TAIL_LIMP, eye='closed'), 1.0)], False))

# ---------------------------------------------------------------- climbing (rope): arms reaching up, legs alternating
# dark arm wraps so the reaching arm reads against the head
ARM_CLIMB_HIGH = ["........................ppp", "........................ppp"] + [".........................pp"] * 17 + ["........................pp"]
ARM_CLIMB_LOW = ["........................ppp", "........................ppp"] + [".........................pp"] * 12 + ["........................pp"]
LEGS_CLIMB_A = at(["..............ddd..dd", "...............dd.dd", "...............pp..dd", "...................ppp"], 19)
LEGS_CLIMB_B = at(["..............dd..ddd", "..............dd.dd", "..............dd..pp", ".............ppp"], 19)
ANIMS.append(('climb', [(frame(LEGS_CLIMB_A, SCARF_DOWN, ARM_CLIMB_HIGH, (0, 0), (0, -1), tailp=TAIL_DOWN, blade_layer=True, arm_dy=-7), 0.12),
                        (frame(LEGS_CLIMB_B, SCARF_DOWN, ARM_CLIMB_LOW, (0, 1), (0, 0), tailp=TAIL_DOWN, blade_layer=True, arm_dy=-2), 0.12)], True))

# ---------------------------------------------------------------- sprint (Dec 2026): ninja run
# Torso leans forward (sheared), head low and forward, both arms trailing straight back, long stride, scarf streaming.
PAL['b'] = (139, 94, 60); PAL['B'] = (92, 60, 40)   # shield wood light / dark

def shear(layer, pivot, k):
    """Shift each canvas row above `pivot` forward by (pivot - y) * k pixels (a lean)."""
    for Y in range(pivot):
        d = int(round((pivot - Y) * k))
        if d: layer[Y] = [None] * d + layer[Y][:W - d]

LEGS_SPRINT = [
    at(["...........ddddddddd", "........ddd.........dd", ".......pp............dd", ".....................ppp"], 19),   # reach
    at(["..............dddddd", "..............dd..ddd", ".............dd....pp", "............ppp"], 19),              # pass
    at(["............dddddddd", ".........dddd.......dd", "........pp...........dd", "....................ppp"], 19),     # reach
    at(["..............dddddd", "...............dd.dddd", "..............ppp...pp", ""], 19),                      # pass
]
SCARF_STREAM = [at(["...RRrr", ".RRrrrrRRr", "......RRrrrRRrrrrrrrrrrrrrr", "............RRRrrrrrrrrrrrR"], 8),
                at([".", "RRRrrrr", "....RRrrrRRRrrrrrrrrrrrrrrr", "............RRRrrrrrrrrrrrR"], 8)]

def line(layer, a, b, ch, thick=2, dx=0, dy=0):
    n = max(abs(b[0] - a[0]), abs(b[1] - a[1])) * 2 + 1
    for i in range(n + 1):
        t = i / n; x = round(a[0] + (b[0] - a[0]) * t); y = round(a[1] + (b[1] - a[1]) * t)
        for k in range(thick):
            X, Y = X0 + x + dx, Y0 + y + k + dy
            if 0 <= X < W and 0 <= Y < H: layer[Y][X] = ch

def sprint_frame(i):
    bob = [0, -1, 0, -1][i]; sway = [0, 1, 0, -1][i]
    L = {n: blank() for n in ('Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade')}
    L['Tail'] = tail((-6, 8 + sway), (2, 13), dy=bob)
    stamp(L['Legs'], LEGS_SPRINT[i], 0, 0)
    line(L['Legs'], (20, 14), (9, 17 - sway), 'p', dy=bob)                   # far arm, behind the body
    L['Legs'][Y0 + 17 - sway + bob][X0 + 8] = 'p'
    stamp(L['Body'], BODY, 1, bob)
    shear(L['Body'], Y0 + 19 + bob, 0.5)
    stamp(L['Head'], eyes(HEAD, 'squint'), 5, 3 + bob)
    stamp(L['Scarf'], SCARF_STREAM[i % 2], 5, 3 + bob)
    arm = blank()                                                            # near arm, straight back, own outline
    line(arm, (22, 15), (8, 19 + sway), 'g', dy=bob)
    line(arm, (22, 16), (9, 20 + sway), 'd', thick=1, dy=bob)
    line(arm, (7, 19 + sway), (6, 19 + sway), 'p', dy=bob)                  # paw
    edge = outline_layer([arm])
    for Y in range(H):
        for X in range(W):
            if edge[Y][X] and X < X0 + 21: L['Blade'][Y][X] = 'o'
            if arm[Y][X]: L['Blade'][Y][X] = arm[Y][X]
    L['Outline'] = outline_layer([L[n] for n in ('Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade')])
    return L

ANIMS.append(('sprint', [(sprint_frame(i), 0.07) for i in range(4)], True))

# ---------------------------------------------------------------- parry (Dec 2026): facing the screen behind a shield
HEAD_FRONT = [
    ".dd.........dd.",
    ".dgg.......ggd.",
    ".ggggggggggggg.",
    "ggggggglggggggg",
    "gggggglllgggggg",
    "gmmmmmlllmmmmmg",
    "mmwwmmmlmmmwwmm",
    "mmwnmmlllmmnwmm",
    "gmmmmlllllmmmmg",
    "ggllllnnnllllgg",
    ".gglllllllllgg.",
]
SCARF_FRONT = at(["..rrrrrrrrrrr..", "..RrrrrrrrrrR..", "..Rr", "..R"], 11)
BODY_FRONT = at(["..ggglllllggg..", ".gggglllllgggg.", ".ggggllllllggg.", ".dggglllllgggd.", "..dgggggggggd..", "...ddgggggdd..."], 13)
LEGS_FRONT = at(["...dd.......dd", "..dd.........dd", ".ppp.........ppp"], 19)

def shield(cx, cy, r, glint):
    L = blank()
    for y in range(-r - 1, r + 2):
        for x in range(-r - 1, r + 2):
            d = (x * x + y * y) ** 0.5
            if d > r + 0.3: continue
            if d > r - 1.2: c = 'k' if (x + y < -5) else 'K'          # metal rim, lit top-left
            elif d < 1.6: c = 'r'                                       # boss
            elif d < 2.6: c = 'R'
            else: c = 'B' if x % 3 == 0 else 'b'                         # planks
            X, Y = X0 + cx + x, Y0 + cy + y
            if 0 <= X < W and 0 <= Y < H: L[Y][X] = c
    if glint:
        gx, gy = X0 + cx + r - 2, Y0 + cy - r + 1
        for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2)):
            if 0 <= gx + dx < W and 0 <= gy + dy < H: L[gy + dy][gx + dx] = 'w'
    return L

def parry_frame(glint, dy):
    L = {n: blank() for n in ('Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade')}
    L['Tail'] = tail((3, 7 + dy), (2, 19), hip=(14.0, 18.0))
    stamp(L['Legs'], LEGS_FRONT, 12, 0)
    stamp(L['Body'], BODY_FRONT, 12, dy)
    stamp(L['Head'], HEAD_FRONT, 12, dy)
    stamp(L['Scarf'], SCARF_FRONT, 12, dy)
    L['Blade'] = shield(20, 16 + dy, 6, glint)
    for (x, y) in ((13, 15), (14, 15), (13, 16), (14, 16), (26, 15), (27, 15), (26, 16), (27, 16)):  # paws on the rim
        L['Blade'][Y0 + y + dy][X0 + x] = 'g' if y == 15 else 'd'
    L['Outline'] = outline_layer([L[n] for n in ('Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade')])
    return L

for k, (tag, fr, loop) in enumerate(ANIMS):
    if tag == 'parry': ANIMS[k] = ('parry', [(parry_frame(False, 1), 0.05), (parry_frame(True, 0), 0.1), (parry_frame(False, 0), 0.1)], True)

ORDER = ['Outline', 'Tail', 'Legs', 'Body', 'Head', 'Scarf', 'Blade']

def merged(L):
    out = blank()
    for n in ORDER:
        for y in range(H):
            for x in range(W):
                if L[n][y][x]: out[y][x] = L[n][y][x]
    return out

if __name__ == '__main__':
    frames = [f for _, fr, _ in ANIMS for f in fr]
    for i, (L, _) in enumerate(frames):
        for n in ORDER: png(f'{n}_{i}.png', [[(PAL[c] + (255,)) if c else (0, 0, 0, 0) for c in row] for row in L[n]], W, H)
    tags, k = [], 1
    for name, fr, loop in ANIMS:
        tags.append(dict(name=name, a=k, b=k + len(fr) - 1, loop=loop)); k += len(fr)
    json.dump(dict(frames=len(frames), dur=[d for _, d in frames], tags=tags, layers=ORDER,
                   pal=['#%02x%02x%02x' % v for v in dict.fromkeys(PAL.values())]), open('manifest.json', 'w'))
    # preview sheet: one row per animation
    S = 4; cols = max(len(fr) for _, fr, _ in ANIMS); pad = 6
    pw = cols * (W * S + pad); ph = len(ANIMS) * (H * S + pad)
    img = [[(60, 90, 60, 255)] * pw for _ in range(ph)]
    for r, (name, fr, _) in enumerate(ANIMS):
        for c, (L, _) in enumerate(fr):
            m = merged(L)
            for y in range(H):
                for x in range(W):
                    ch = m[y][x]
                    if not ch: continue
                    for a in range(S):
                        for b in range(S): img[r * (H * S + pad) + y * S + a][c * (W * S + pad) + x * S + b] = PAL[ch] + (255,)
    png('anim_preview.png', img, pw, ph)
    print('frames', len(frames), [t['name'] for t in tags])
