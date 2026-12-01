"""Boss 3: Old Brock, the badger sensei (Roots boss), 56x48, facing right. Drawn with shapes like nest_mother.py.
A stocky old badger standing upright like a fighter: grey back, black legs and arms, the striped face, bushy white
brows and a little beard, a red headband with fluttering tails and a red sash.

Tags: idle (2), walk (2), windup (claw raised: combo tell), swipe (claw slash), guard (counter stance, arms crossed,
eyes shut), counter (palm strike), dig (diving into the floor), uppercut (bursting up), dazed (sat down, stars),
fling (dirt in the paw, arm back), sit (meditating: the intro).

Also writes the hub NPC frames (the same badger meditating on a cushion, 4 frames: breathe, breathe, breathe, one eye
peeks open) as merged PNGs. Pass the folder: python3 old_brock.py [hub_out_dir]

Run from a scratch folder: python3 <path>/old_brock.py <project>/Assets/_Project/Art/Hub
  -> layer PNGs, ob_meta.json, ob_preview.png (+ OldBrock_Hub_0-3.png in the hub folder)
Then build the .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

PAL = dict(k='#1f1d22', K='#38353c', g='#6c686f', G='#9a9599', w='#ebe6dc', W='#bdb5a6', n='#0d0b0e',
           e='#e8b93c', r='#a83a2c', R='#6e2420', c='#efe3c4', d='#6e4b2e', D='#4a3220', y='#f4e04c',
           m='#4e4470', M='#363052')
W, H = 56, 48
G = 46                                       # ground row (outline goes on 47)


def blob(cv, x0, y0, x1, y1, col, r=1.6):
    """A thick limb: a run of small discs from (x0, y0) to (x1, y1)."""
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for i in range(n + 1):
        t = i / n
        cv.ellipse(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r, r, col)


def paw(cv, x, y, claws='right'):
    """A black paw with three cream claws pointing that way."""
    cv.ellipse(x, y, 2.2, 2.0, 'k')
    if claws == 'right':
        for dy in (-1, 0, 1): cv.put(x + 2.5, y + dy, 'c'); cv.put(x + 3.5, y + dy + 0.5, 'c')
    elif claws == 'up':
        for dx in (-1, 0, 1): cv.put(x + dx, y - 2.5, 'c'); cv.put(x + dx + 0.5, y - 3.5, 'c')
    elif claws == 'down':
        for dx in (-1, 0, 1): cv.put(x + dx, y + 2.5, 'c'); cv.put(x + dx + 0.5, y + 3.5, 'c')


def arm(cv, sx, sy, ex, ey, px, py, claws='right', col='k'):
    blob(cv, sx, sy, ex, ey, col, 1.8)
    blob(cv, ex, ey, px, py, col, 1.5)
    paw(cv, px, py, claws)


def head(cv, hx, hy, eyes='open', tilt=0, flutter=0):
    """Side view facing right: white head, black stripe through the eye to the ear, black nose, bushy white brow,
    a wisp of beard, and the red headband with two tails flying back."""
    # headband tails behind (drawn first so the head covers their root)
    t = flutter
    cv.line(hx - 6, hy - 3, hx - 13, hy - 6 + t, 'r', w=2)
    cv.line(hx - 6, hy - 2, hx - 12, hy + 1 - t, 'R', w=2)
    cv.put(hx - 14, hy - 6 + t, 'r'); cv.put(hx - 13, hy + 2 - t, 'R')
    # ear
    cv.ellipse(hx - 5, hy - 4, 2.4, 2.4, 'k'); cv.put(hx - 6, hy - 6, 'w'); cv.put(hx - 5, hy - 6, 'w')
    # head + long snout
    cv.ellipse(hx, hy, 7, 5.5, 'w')
    cv.ellipse(hx + 6, hy + 2 + tilt, 5, 3, 'w')
    cv.ellipse(hx - 1, hy + 3, 5, 2.5, 'W')                         # shaded jaw
    # the black stripe: from the snout, through the eye, back to the ear
    for i in range(15):
        f = i / 14
        x = hx + 9 - f * 14
        y = hy + 1 + tilt - f * 4
        cv.rect(int(round(x)), int(round(y - 1)), int(round(x)), int(round(y + 1)), 'k')
    cv.rect(hx + 10, hy + 1 + tilt, hx + 11, hy + 2 + tilt, 'n')     # nose
    cv.put(hx + 12, hy + 1 + tilt, 'n')
    # eye
    ex, ey = hx + 3, hy - 1 + tilt // 2
    if eyes == 'open':
        cv.rect(ex, ey, ex + 1, ey, 'e'); cv.put(ex + 1, ey - 1, 'w')
    elif eyes == 'peek':
        cv.put(ex + 1, ey, 'e')
    elif eyes == 'x':
        cv.put(ex, ey - 1, 'W'); cv.put(ex + 2, ey + 1, 'W'); cv.put(ex + 1, ey, 'W'); cv.put(ex + 2, ey - 1, 'W'); cv.put(ex, ey + 1, 'W')
    # (closed: the stripe stays black: a calm, shut eye)
    # bushy white brow over the stripe, sticking out forward
    cv.line(hx, hy - 3, hx + 6, hy - 3 + (1 if eyes in ('closed', 'peek') else 0), 'w', w=2)
    cv.put(hx + 7, hy - 2, 'w')
    # headband across the forehead
    cv.line(hx - 6, hy - 3, hx + 1, hy - 5, 'r', w=2)
    cv.put(hx - 6, hy - 2, 'R')
    # beard wisp under the chin
    cv.line(hx + 5, hy + 5 + tilt, hx + 4, hy + 8 + tilt, 'w')
    cv.line(hx + 6, hy + 5 + tilt, hx + 6, hy + 7 + tilt, 'W')


def torso(cv, cx, cy, rx=9.5, ry=9.5):
    cv.ellipse(cx - 7, cy + 7, 3, 2.4, 'G')                          # stubby tail
    cv.ellipse(cx, cy, rx, ry, 'g')
    cv.ellipse(cx - 3, cy - 3, rx - 4, ry - 4, 'G')                  # silvery back
    cv.ellipse(cx + 4, cy + 1, rx - 4, ry - 2, 'K')                  # dark front
    # sash with a knot and hanging ends
    sy = int(cy + ry * 0.45)
    for x in range(int(cx - rx), int(cx + rx) + 1):
        for yy in (sy, sy + 1):
            if cv.g[yy][x]: cv.g[yy][x] = 'r'
    cv.put(cx + rx - 2, sy + 2, 'R'); cv.put(cx + rx - 2, sy + 3, 'R'); cv.put(cx + rx - 1, sy + 3, 'r')


def legs(cv, cx, hip_y, stance):
    """Short thick black legs. stance: (back foot x, front foot x) offsets from cx."""
    bx, fx = stance
    blob(cv, cx - 3, hip_y, cx + bx, G - 1, 'k', 2.2)
    blob(cv, cx + 3, hip_y, cx + fx, G - 1, 'k', 2.2)
    cv.rect(int(cx + bx - 2), G, int(cx + bx + 3), G, 'k')
    cv.rect(int(cx + fx - 2), G, int(cx + fx + 3), G, 'k')
    cv.put(cx + fx + 4, G, 'c')


def brock(pose='idle', phase=0):
    cv = Canvas(W, H)
    bob = phase if pose == 'idle' else 0
    cx, cy = 23, 30 + bob                     # torso center
    hx, hy = 31, 19 + bob                     # head center (sunk into the shoulders: no neck)
    if pose == 'idle':
        arm(cv, cx - 3, cy - 5, cx + 1, cy + 1, cx + 6, cy - 1, 'right', 'K')         # back arm: guard by the chest
        legs(cv, cx, cy + 6, (-6, 7))
        torso(cv, cx, cy)
        head(cv, hx, hy, flutter=phase)
        arm(cv, cx + 4, cy - 5, cx + 10, cy - 2, cx + 15, cy - 5)                      # lead paw forward
    elif pose == 'walk':
        arm(cv, cx - 3, cy - 5, cx + 1, cy + 1, cx + 6, cy - 1, 'right', 'K')
        legs(cv, cx, cy + 6, (-3, 4) if phase == 0 else (-7, 8))
        torso(cv, cx, cy - (1 if phase else 0))
        head(cv, hx, hy - (1 if phase else 0), flutter=phase)
        arm(cv, cx + 4, cy - 5, cx + 10, cy - 2, cx + 15, cy - 4 + phase)
    elif pose == 'windup':
        cx, hx = cx - 2, hx - 3
        arm(cv, cx - 3, cy - 5, cx + 3, cy, cx + 8, cy - 2, 'right', 'K')
        legs(cv, cx + 2, cy + 6, (-8, 7))
        torso(cv, cx, cy)
        head(cv, hx, hy + 1)
        arm(cv, cx + 2, cy - 6, cx - 2, cy - 14, cx + 3, cy - 21, 'up')               # claw raised high
    elif pose == 'swipe':
        cx, hx, hy = cx + 3, hx + 5, hy + 2
        legs(cv, cx - 2, cy + 6, (-9, 9))
        arm(cv, cx - 3, cy - 5, cx - 7, cy + 1, cx - 9, cy - 3, 'right', 'K')        # back arm swung back
        torso(cv, cx, cy)
        head(cv, hx, hy, flutter=2)
        arm(cv, cx + 4, cy - 5, cx + 13, cy - 1, cx + 22, cy + 1)                     # claw through
        for i, rad in enumerate((10, 12.5, 15)):                                       # slash trail: thin arcs
            for a in range(-70, 75, 4):
                r_ = math.radians(a)
                cv.put(cx + 13 + math.cos(r_) * rad, cy - 3 + math.sin(r_) * rad, 'w' if i == 1 else 'W')
    elif pose == 'guard':
        cy, hy = cy + 3, hy + 4
        legs(cv, cx, cy + 5, (-8, 8))
        torso(cv, cx, cy)
        head(cv, hx, hy, eyes='closed')
        arm(cv, cx + 4, cy - 5, cx + 10, cy - 2, cx + 9, cy - 11, 'up')               # arms crossed before the face
        arm(cv, cx - 1, cy - 4, cx + 8, cy - 3, cx + 12, cy - 9, 'up', 'K')
    elif pose == 'counter':
        cx, hx, hy = cx + 4, hx + 6, hy + 1
        legs(cv, cx - 3, cy + 6, (-10, 8))
        arm(cv, cx - 3, cy - 5, cx - 7, cy - 1, cx - 8, cy + 3, 'right', 'K')
        torso(cv, cx, cy)
        head(cv, hx, hy, flutter=2)
        arm(cv, cx + 4, cy - 6, cx + 13, cy - 8, cx + 22, cy - 9)                     # straight palm strike
        for i in range(3):                                                             # impact lines
            cv.line(cx + 24, cy - 13 + i * 4, cx + 27, cy - 15 + i * 6, 'w')
    elif pose == 'dig':
        # nose-dive into the floor: body low and long, claws scooping down, dirt flying back
        cv.ellipse(cx - 2, G - 6, 3, 2.4, 'G')
        blob(cv, cx - 4, G - 4, cx - 8, G - 1, 'k', 2.2)
        cv.ellipse(cx + 2, G - 7, 12, 6.5, 'g')
        cv.ellipse(cx, G - 9, 9, 3.5, 'G')
        for x in range(cx - 10, cx + 14):
            if cv.g[G - 5][x]: cv.g[G - 5][x] = 'r'
        head(cv, cx + 16, G - 6, eyes='closed', tilt=2)
        arm(cv, cx + 8, G - 7, cx + 15, G - 3, cx + 22, G - 1, 'down')
        for (dx, dy, c) in ((-12, -10, 'd'), (-15, -14, 'D'), (-9, -16, 'd'), (-17, -8, 'd'), (-13, -19, 'D'), (-6, -12, 'D')):
            cv.ellipse(cx + dx, G + dy, 1.3, 1.1, c)
        cv.rect(cx + 12, G - 1, cx + 27, G, 'd')                                      # the dirt mound he's opening
        cv.rect(cx + 15, G - 2, cx + 23, G - 2, 'D')
    elif pose == 'uppercut':
        cy, hy = cy - 6, hy - 6
        blob(cv, cx - 2, cy + 6, cx - 5, cy + 15, 'k', 2.2)                            # legs trailing
        blob(cv, cx + 2, cy + 6, cx + 1, cy + 16, 'k', 2.2)
        torso(cv, cx, cy, 9, 10)
        head(cv, hx - 1, hy, flutter=-2)
        arm(cv, cx - 3, cy - 5, cx + 1, cy + 2, cx + 7, cy, 'right', 'K')
        arm(cv, cx + 4, cy - 6, cx + 8, cy - 14, cx + 10, cy - 21, 'up')               # claw straight up
        for (dx, dy, c) in ((-9, 16, 'd'), (5, 15, 'D'), (-4, 18, 'd'), (9, 12, 'd'), (-12, 11, 'D')):
            cv.ellipse(cx + dx, cy + dy, 1.3, 1.1, c)
    elif pose == 'dazed':
        cy = G - 7
        cv.ellipse(cx + 6, G - 1, 4, 1.8, 'k'); cv.ellipse(cx + 12, G - 1, 2.5, 1.6, 'k')   # legs out front
        torso(cv, cx, cy, 9, 8)
        head(cv, cx + 8, cy - 12, eyes='x', tilt=1)
        arm(cv, cx - 4, cy - 4, cx - 9, cy + 1, cx - 10, cy + 5, 'down', 'K')         # propped on a paw
        arm(cv, cx + 4, cy - 4, cx + 8, cy + 1, cx + 13, cy + 3, 'right')
        for (sx, sy) in ((cx + 1, cy - 22), (cx + 9, cy - 24), (cx + 16, cy - 21)):    # stars
            cv.put(sx, sy, 'y'); cv.put(sx - 1, sy, 'y'); cv.put(sx + 1, sy, 'y'); cv.put(sx, sy - 1, 'y'); cv.put(sx, sy + 1, 'y')
    elif pose == 'fling':
        cx, hx = cx + 1, hx + 1
        legs(cv, cx, cy + 6, (-8, 8))
        arm(cv, cx - 3, cy - 5, cx - 9, cy + 1, cx - 14, cy + 6, 'down', 'K')         # dirt scooped low behind
        cv.ellipse(cx - 15, cy + 9, 3, 2.4, 'd'); cv.put(cx - 16, cy + 8, 'D'); cv.put(cx - 13, cy + 10, 'D')
        torso(cv, cx, cy)
        head(cv, hx, hy + 1)
        arm(cv, cx + 4, cy - 5, cx + 10, cy - 3, cx + 14, cy - 7)
    elif pose in ('sit', 'hub0', 'hub1', 'hub2'):
        # meditating, legs crossed; hub frames sit on a cushion and breathe (hub2: one eye peeks)
        breath = 1 if pose == 'hub1' else 0
        if pose.startswith('hub'):
            cv.ellipse(cx + 3, G - 1, 14, 2.6, 'm'); cv.rect(cx - 9, G, cx + 15, G, 'M')
            cv.put(cx - 11, G - 2, 'r'); cv.put(cx + 17, G - 2, 'r')                   # cushion tassels
        base = G - 3 if pose.startswith('hub') else G - 1
        cv.ellipse(cx + 3, base - 1, 11, 3, 'k')                                       # crossed legs
        cv.ellipse(cx - 3, base - 1, 3, 2, 'K'); cv.ellipse(cx + 10, base - 1, 3, 2, 'K')
        tcy = base - 10 + breath
        torso(cv, cx + 1, tcy, 9, 9 - breath * 0.5)
        head(cv, cx + 8, tcy - 11 + breath, eyes='peek' if pose == 'hub2' else 'closed', flutter=breath)
        arm(cv, cx - 2, tcy - 4, cx - 5, tcy + 4, cx + 1, base - 4, 'right', 'K')     # paws resting on the knees
        arm(cv, cx + 5, tcy - 4, cx + 9, tcy + 3, cx + 12, base - 4, 'right')
    return cv.g


FRAMES = [brock('idle', 0), brock('idle', 1), brock('walk', 0), brock('walk', 1), brock('windup'), brock('swipe'),
          brock('guard'), brock('counter'), brock('dig'), brock('uppercut'), brock('dazed'), brock('fling'), brock('sit')]
DUR = [0.45, 0.45, 0.18, 0.18, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.6]
TAGS = [('idle', 1, 2), ('walk', 3, 4), ('windup', 5, 5), ('swipe', 6, 6), ('guard', 7, 7), ('counter', 8, 8),
        ('dig', 9, 9), ('uppercut', 10, 10), ('dazed', 11, 11), ('fling', 12, 12), ('sit', 13, 13)]
HUB = [brock('hub0'), brock('hub1'), brock('hub0'), brock('hub2')]

if __name__ == '__main__':
    name = 'OldBrock'
    pal = {k: hexrgb(v) for k, v in PAL.items()}; pal['o'] = hexrgb(OUTLINE)
    rgba = lambda L: [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L]
    merged = []
    for i, main in enumerate(FRAMES):
        ol = outline(main, W, H)
        for lname, L in (('Outline', ol), ('Main', main)):
            png(f'{name}_{lname}_{i}.png', rgba(L), W, H)
        merged.append(merge(ol, main))
    meta = {name: dict(w=W, h=H, frames=len(merged), dur=','.join(map(str, DUR)),
                       tags=','.join(f'{t}:{a}-{b}' for t, a, b in TAGS), pal=','.join([OUTLINE] + list(PAL.values())))}
    json.dump(meta, open('ob_meta.json', 'w'), indent=1)

    hub_merged = [merge(outline(f, W, H), f) for f in HUB]
    if len(sys.argv) > 1:
        os.makedirs(sys.argv[1], exist_ok=True)
        for i, f in enumerate(hub_merged): png(os.path.join(sys.argv[1], f'{name}_Hub_{i}.png'), rgba(f), W, H)

    S, pad = 5, 8
    rows = [merged, hub_merged]
    cols = max(len(r) for r in rows)
    img = [[(60, 70, 90, 255)] * (cols * (W * S + pad)) for _ in range(len(rows) * (H * S + pad))]
    for ri, row in enumerate(rows):
        for n, fr in enumerate(row):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[ri * (H * S + pad) + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
    png('ob_preview.png', img, cols * (W * S + pad), len(rows) * (H * S + pad))
    print('ok', name)
