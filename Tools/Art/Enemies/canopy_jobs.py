"""Canopy job enemies (Dec 2026), placeholder art drawn with shapes (big_enemies.py). All face right; the bottom row is
the collider's bottom (the game puts the art's feet there).
  DustwingMoth   28x22: idle (2), tell, dust (2), windup, swoop, stunned
  VineViper      20x20: idle (2), tell, strike, stunned           (the game draws the neck during a strike)
  CicadaShrieker 24x20: idle (2), charge (2), shriek, stunned
  AcornWeevil    24x16: idle (2), aim, shoot, stunned          (crawls on any surface; the game rotates it)
  ToadShaman     24x20: idle (2), cast (2), hop, stunned
Run from a scratch folder: python3 <path>/canopy_jobs.py  -> layer PNGs, cj_meta.json, cj_preview.png
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

def fill(cv, pts, c):
    """Filled polygon (even-odd rule, pixel centers)."""
    for y in range(cv.h):
        for x in range(cv.w):
            px, py, inside = x + 0.5, y + 0.5, False
            for (x0, y0), (x1, y1) in zip(pts, pts[1:] + pts[:1]):
                if (y0 > py) != (y1 > py) and px < x0 + (py - y0) * (x1 - x0) / (y1 - y0): inside = not inside
            if inside: cv.g[y][x] = c


# ---------------------------------------------------------------- Dustwing Moth
# b body, B body light (fuzz), w wing, W wing light (powder), v wing vein / back wing, e eye, a antenna, d dust,
# y dizzy stars, s speed line
MO = dict(b='#6e5e48', B='#b8a588', w='#d9ccaa', W='#f2ead2', v='#a08c68', e='#1a1410', a='#4a3a2a', d='#efe4c4',
          y='#f4e04c', s='#f3f3f3')


def moth(pose='idle', phase=0):
    W, H = 28, 22
    cv = Canvas(W, H)
    lean = {'windup': -2, 'swoop': 2}.get(pose, 0)
    cx, cy = 14 + lean, 17 + (1 if pose == 'stunned' else 0)
    # wing lift: 1 = raised high, 0 = level, -0.6 = pushed down (the dust flap)
    lift = {'idle': (1.0, 0.45)[phase], 'tell': 1.0, 'dust': (-0.6, 0.3)[phase], 'windup': 1.1, 'swoop': 0.15,
            'stunned': -0.3}[pose]
    sx, sy = cx + 1, cy - 2                                  # shoulder
    for dx, col in ((-3, 'v'), (0, 'w')):                    # back wing peeks out behind, front wing on top
        tip = (sx - 7 + dx, sy - 12 * lift - 2 + (1 if dx else 0))
        hind = (sx - 12 + dx, sy + 2 - 3 * lift)
        fill(cv, [(sx, sy), (sx + 1 + dx * 0.3, sy - 9 * lift - 1), tip, hind, (sx - 4, sy + 2)], col)
        if not dx:
            cv.line(sx, sy, tip[0] + 1, tip[1] + 1, 'v')     # veins
            cv.line(sx - 1, sy + 1, hind[0] + 2, hind[1], 'v')
            cv.put(tip[0] + 2, tip[1] + 3, 'W'); cv.put(tip[0] + 3, tip[1] + 4, 'W'); cv.put(hind[0] + 4, hind[1] - 1, 'W')
    # fuzzy body and head (drawn over the wing roots)
    cv.ellipse(cx - 1, cy, 6, 2.8, 'b')
    for k in range(4): cv.put(cx - 5 + k * 2, cy + 1, 'B')   # stripes
    hx, hy = cx + 5, cy - 1
    cv.ellipse(hx, hy, 2.8, 2.6, 'B')
    if pose == 'stunned':
        cv.put(hx + 1, hy - 1, 'e'); cv.put(hx + 2, hy, 'e')
        for x in (cx - 3, cx + 2): cv.put(x, cy - 6, 'y'); cv.put(x + 1, cy - 7, 'y')
    else:
        cv.put(hx + 1, hy - 1, 'e'); cv.put(hx + 2, hy - 1, 'e')
    # feathery antennae curling forward
    cv.line(hx + 1, hy - 2, hx + 3, hy - 5, 'a'); cv.line(hx + 3, hy - 5, hx + 5, hy - 5, 'a')
    cv.put(hx + 2, hy - 5, 'a'); cv.put(hx + 4, hy - 6, 'a')
    if pose in ('tell', 'dust'):
        for k in range(5 if pose == 'dust' else 3):          # powder falling off
            cv.put(cx - 5 + k * 2 + phase, H - 1 - (k * 2 + phase) % 3, 'd')
    if pose == 'swoop':
        for k in range(3): cv.put(cx - 11 - k * 2, cy - 5 + k * 2, 's')
    return cv.g, W, H


# ---------------------------------------------------------------- Vine Viper
# g scales, G belly, l leaf, L leaf light, e eye, k pupil, m mouth, f fang, t tongue, y dizzy stars, n band
VV = dict(g='#3f6a2a', G='#9ab858', n='#2a4a1c', l='#2e5a26', L='#58923c', e='#f0d040', k='#141410', m='#7a2030',
          f='#f3f0e0', t='#d84050', y='#f4e04c')


def viper(pose='idle', phase=0):
    W, H = 20, 20
    cv = Canvas(W, H)
    rear = {'tell': -2, 'strike': 2}.get(pose, 0)
    hx, hy = 10 + rear, 15 - (1 if pose == 'tell' else 0)
    # body hangs from the top in an S curve, down to the head (strike / stunned: head only, the game draws the neck)
    pts = []
    for i in range(25):
        t = i / 24
        y = t * (hy - 3)
        x = 9 + 5 * math.sin(t * math.pi * 1.6) * (1 - 0.6 * t) + (hx - 9) * t
        pts.append((x, y))
    if pose not in ('strike', 'stunned'):
        for (x, y) in pts:
            cv.ellipse(x, y, 1.9, 1.9, 'g')
        for i, (x, y) in enumerate(pts):
            if i % 5 == 2: cv.put(x - 1, y, 'n'); cv.put(x, y, 'n')
            else: cv.put(x + 1, y, 'G')
        cv.put(4, 0, 'l'); cv.put(5, 0, 'L'); cv.put(14, 0, 'l'); cv.put(15, 1, 'L')   # leaves on its branch
    # head: a wedge facing right
    open_ = pose in ('tell', 'strike')
    cv.ellipse(hx + 1, hy, 4.4, 2.8 if not open_ else 3.4, 'g')
    cv.ellipse(hx + 1, hy + 1, 3, 1, 'G')
    if open_:
        cv.rect(int(hx + 2), int(hy), int(hx + 5), int(hy + 1), 'm')
        cv.put(hx + 3, hy, 'f'); cv.put(hx + 5, hy, 'f')
    elif phase == 1:
        cv.put(hx + 6, hy + 1, 't'); cv.put(hx + 7, hy, 't'); cv.put(hx + 7, hy + 2, 't')   # tongue flick
    if pose == 'stunned':
        cv.put(hx + 2, hy - 2, 'k'); cv.put(hx + 3, hy - 1, 'k')
        cv.put(hx - 2, hy - 5, 'y'); cv.put(hx + 4, hy - 5, 'y')
    else:
        cv.put(hx + 2, hy - 1, 'e'); cv.put(hx + 3, hy - 1, 'k')
    return cv.g, W, H


# ---------------------------------------------------------------- Cicada Shrieker
# b body, B body light, w wing, W wing light, v vein, e eye, r red eye (charge), l leg, s sound line, y dizzy stars
CI = dict(b='#4c5e2e', B='#7a8c44', w='#b8d0c8', W='#eef6f2', v='#5c7468', e='#1a1410', r='#e03a2a', l='#2e3a1c',
          s='#ffd0d0', y='#f4e04c')


def cicada(pose='idle', phase=0):
    W, H, G = 24, 20, 19
    cv = Canvas(W, H)
    shake = (phase * 2 - 1) if pose == 'charge' else 0
    cx, cy = 11 + shake, G - 5
    for lx in (cx - 3, cx, cx + 3):                          # legs gripping the ledge
        cv.line(lx, cy + 2, lx - 1, G, 'l')
    cv.ellipse(cx, cy, 6, 3.4, 'b')
    for k in range(3): cv.put(cx - 4 + k * 2, cy + 2, 'B')   # belly rings
    hx, hy = cx + 6, cy - 1
    cv.ellipse(hx, hy, 2.6, 2.6, 'B')
    # glassy wing folded over the back, lifting open to shriek
    lift = {'charge': 0.4, 'shriek': 1.0}.get(pose, 0.0)
    rx, ry = cx + 3, cy - 2
    tip = (cx - 10, cy - 1 - 7 * lift)
    fill(cv, [(rx, ry), (rx - 3, ry - 2 - 3 * lift), tip, (tip[0] + 2, tip[1] + 2), (rx - 2, ry + 1)], 'w')
    cv.line(rx, ry, tip[0] + 1, tip[1] + 1, 'v'); cv.line(rx - 2, ry - 1, tip[0] + 3, tip[1], 'W')
    cv.line(cx - 3, cy - 2 - 3 * lift, cx - 3, cy - 0.5 - 2 * lift, 'v')
    eye = 'r' if pose in ('charge', 'shriek') else 'e'
    if pose == 'stunned':
        cv.put(hx + 1, hy - 2, 'e'); cv.put(hx + 2, hy - 1, 'e')
        for x in (cx - 2, cx + 3): cv.put(x, cy - 7, 'y'); cv.put(x + 1, cy - 8, 'y')
    else:
        cv.put(hx + 1, hy - 1, eye); cv.put(hx + 2, hy - 1, eye); cv.put(hx + 1, hy - 2, eye)
    if pose == 'shriek':
        for r in (3, 5):                                     # sound arcs
            for a in range(-3, 4):
                ang = math.radians(a * 22)
                cv.put(hx + 2 + math.cos(ang) * r, hy + math.sin(ang) * r, 's')
    return cv.g, W, H



# ---------------------------------------------------------------- Acorn Weevil
# n nut shell, N nut light, c cap, C cap light, s snout, e eye, l leg, p seed puff, y dizzy stars
AW = dict(n='#8a5a2c', N='#b88246', c='#5a3c22', C='#7c5634', s='#3e2a18', e='#f0e0a0', l='#2e2014', p='#d8c090',
          y='#f4e04c')


def weevil(pose='idle', phase=0):
    W, H, G = 24, 16, 15
    cv = Canvas(W, H)
    cx, cy = 10, G - 5
    for i, lx in enumerate((cx - 4, cx - 1, cx + 2)):                  # legs, stepping
        off = (1 if (i + phase) % 2 else 0) if pose == 'idle' else 0
        cv.line(lx, cy + 2, lx - 1 + off, G, 'l')
    cv.ellipse(cx, cy, 6.5, 4.2, 'n')                                   # the nut
    cv.ellipse(cx - 1, cy + 1, 4, 1.6, 'N')
    for x in range(int(cx - 6), int(cx + 6)):                           # the cap: textured top half
        for y in range(int(cy - 5), int(cy - 1)):
            if ((x - cx) / 6.6) ** 2 + ((y - cy) / 4.4) ** 2 <= 1:
                cv.put(x, y, 'C' if (x + y) % 3 == 0 else 'c')
    cv.put(cx - 1, cy - 5, 'c'); cv.put(cx - 1, cy - 6, 'c')            # stalk
    # snout: long, pointing forward; raised when aiming, pulled back when it spits
    hx, hy = cx + 6, cy
    tip = {'aim': (hx + 7, hy - 4), 'shoot': (hx + 5, hy - 3)}.get(pose, (hx + 7, hy + 2))
    cv.ellipse(hx + 1, hy, 2.6, 2.4, 's')                              # head
    cv.line(hx + 2, hy, *tip, 's')                                      # thin snout
    cv.line(hx + 2, hy + 1, tip[0], tip[1] + 1, 's')
    if pose == 'stunned': cv.put(hx + 1, hy - 1, 'e'); cv.put(hx + 2, hy, 'e')
    else: cv.put(hx + 1, hy - 1, 'e')
    if pose == 'shoot':
        cv.put(tip[0] + 2, tip[1] - 1, 'p'); cv.put(tip[0] + 3, tip[1] - 2, 'p'); cv.put(tip[0] + 2, tip[1] - 2, 'p')
    if pose == 'stunned':
        for x in (cx - 3, cx + 2): cv.put(x, cy - 8, 'y'); cv.put(x + 1, cy - 9, 'y')
    return cv.g, W, H



# ---------------------------------------------------------------- Toad Shaman
# g skin, G skin light, b belly, h leaf hood, H hood light, e eye, s staff, a amber (bark charm / cast glow), y dizzy stars
TS = dict(g='#5a7a3a', G='#7e9c52', b='#d8d0a0', h='#3a5a2a', H='#5e8a3c', e='#e8c040', s='#6a4a2a', a='#f0b040',
          y='#f4e04c', k='#141410')


def toad(pose='idle', phase=0):
    W, H, G = 24, 20, 19
    cv = Canvas(W, H)
    hop = pose == 'hop'
    cx, cy = 11, G - 5 - (2 if hop else 0)
    # staff behind, held up while casting
    up = pose == 'cast'
    sx = cx + 6
    cv.line(sx, cy + 5 - (3 if up else 0), sx + (1 if up else 2), cy - 6 - (3 if up else 0), 's')
    cv.put(sx + (1 if up else 2), cy - 7 - (3 if up else 0), 'a')
    if up and phase: cv.put(sx + 2, cy - 9, 'a'); cv.put(sx, cy - 9, 'a')
    # squat body
    for lx in (cx - 5, cx + 3):                                          # feet / legs
        cv.rect(int(lx), G - (2 if hop else 1), int(lx + 2), G - (1 if hop else 0), 'g')
    cv.ellipse(cx, cy, 7, 4.6, 'g')
    cv.ellipse(cx - 1, cy - 1, 5, 2, 'G')
    throat = 3.2 if pose == 'cast' else (2.4 + 0.4 * phase if pose == 'idle' else 2.2)
    cv.ellipse(cx + 3, cy + 2, throat, throat * 0.7, 'a' if pose == 'cast' else 'b')
    # leaf hood over the head
    for x in range(int(cx - 6), int(cx + 4)):
        for y in range(int(cy - 7), int(cy - 2)):
            if ((x - cx + 1) / 5.5) ** 2 + ((y - cy + 3.5) / 3.2) ** 2 <= 1 and y < cy - 2:
                cv.put(x, y, 'H' if (x + y) % 4 == 0 else 'h')
    cv.put(cx - 6, cy - 2, 'h'); cv.put(cx - 7, cy - 1, 'h')                # hood tip trailing back
    if pose == 'stunned':
        cv.put(cx + 3, cy - 3, 'k'); cv.put(cx + 4, cy - 2, 'k')
        for x in (cx - 3, cx + 2): cv.put(x, cy - 9, 'y'); cv.put(x + 1, cy - 10, 'y')
    else:
        cv.put(cx + 3, cy - 2, 'e'); cv.put(cx + 4, cy - 2, 'k')
    return cv.g, W, H


SPRITES = {
    'DustwingMoth': (MO, moth,
                     [('idle', 0), ('idle', 1), ('tell', 0), ('dust', 0), ('dust', 1), ('windup', 0), ('swoop', 0), ('stunned', 0)],
                     [0.15, 0.15, 0.2, 0.08, 0.08, 0.2, 0.2, 0.2],
                     [('idle', 1, 2), ('tell', 3, 3), ('dust', 4, 5), ('windup', 6, 6), ('swoop', 7, 7), ('stunned', 8, 8)]),
    'VineViper': (VV, viper,
                  [('idle', 0), ('idle', 1), ('tell', 0), ('strike', 0), ('stunned', 0)],
                  [0.6, 0.2, 0.2, 0.2, 0.2],
                  [('idle', 1, 2), ('tell', 3, 3), ('strike', 4, 4), ('stunned', 5, 5)]),
    'CicadaShrieker': (CI, cicada,
                       [('idle', 0), ('idle', 1), ('charge', 0), ('charge', 1), ('shriek', 0), ('stunned', 0)],
                       [0.5, 0.5, 0.05, 0.05, 0.2, 0.2],
                       [('idle', 1, 2), ('charge', 3, 4), ('shriek', 5, 5), ('stunned', 6, 6)]),
    'AcornWeevil': (AW, weevil,
                    [('idle', 0), ('idle', 1), ('aim', 0), ('shoot', 0), ('stunned', 0)],
                    [0.3, 0.3, 0.2, 0.2, 0.2],
                    [('idle', 1, 2), ('aim', 3, 3), ('shoot', 4, 4), ('stunned', 5, 5)]),
    'ToadShaman': (TS, toad,
                   [('idle', 0), ('idle', 1), ('cast', 0), ('cast', 1), ('hop', 0), ('stunned', 0)],
                   [0.5, 0.5, 0.12, 0.12, 0.2, 0.2],
                   [('idle', 1, 2), ('cast', 3, 4), ('hop', 5, 5), ('stunned', 6, 6)]),
}

if __name__ == '__main__':
    meta, previews = {}, []
    for name, (PAL, fn, poses, dur, tags) in SPRITES.items():
        pal = {k: hexrgb(v) for k, v in PAL.items()}; pal['o'] = hexrgb(OUTLINE)
        merged = []
        for i, (pose, ph) in enumerate(poses):
            main, W, H = fn(pose, ph)
            ol = outline(main, W, H)
            for lname, L in (('Outline', ol), ('Main', main)):
                png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], W, H)
            merged.append(merge(ol, main))
        meta[name] = dict(w=W, h=H, frames=len(merged), dur=','.join(map(str, dur)),
                          tags=','.join(f'{t}:{a}-{b}' for t, a, b in tags), pal=','.join([OUTLINE] + list(PAL.values())))
        previews.append((merged, pal, W, H))
    json.dump(meta, open('cj_meta.json', 'w'), indent=1)
    S, pad = 8, 6
    PW = max(len(m) * (w * S + pad) for m, _, w, _ in previews)
    PH = sum(h * S + pad for *_, h in previews)
    img = [[(60, 90, 60, 255)] * PW for _ in range(PH)]
    oy = 0
    for merged, pal, W, H in previews:
        for n, fr in enumerate(merged):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[oy + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
        oy += H * S + pad
    png('cj_preview.png', img, PW, PH)
    print('ok', ', '.join(SPRITES))
