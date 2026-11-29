"""Leaf Mantis, Pillbug Roller, Wasp Nest and Wasp (32x32 each, faces right, feet on the bottom row).
Run from a scratch folder: python3 <path>/duel_swarm_enemies.py -> layer PNGs, ds_meta.json, ds_preview.png.
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

# ====================================================================== LEAF MANTIS (≈19 px tall = raccoon height)
MA = dict(g='#5f9a3c', G='#3f6e28', l='#9ccc5a', e='#f0e86a', k='#121214', v='#2c4f1c')

def mantis(pose='idle', phase=0):
    cv = Canvas(32, 32)
    G = 30
    lean = {'idle': 0, 'guard': 0, 'windup': -2, 'slash': 2, 'stunned': -1}[pose]
    sag = 3 if pose == 'stunned' else 0
    hx, hy = 18 + lean, 13 + sag + (phase if pose == 'idle' else 0)   # head
    # legs (thin, two pairs)
    for fx in (11, 14, 19, 21):
        cv.poly([(fx + lean // 2, 22 + sag // 2), (fx - 1 + lean // 2, 26), (fx - 2 + (1 if fx > 15 else 0), G)], 'G')
    # abdomen: a long leaf angled down-back
    for i in range(10):
        cv.ellipse(15 - i * 0.9 + lean / 2, 21 + i * 0.25 + sag / 2, 3.2 - i * 0.18, 2.2, 'g' if i % 3 else 'G')
    cv.line(7, 23 + sag // 2, 15 + lean // 2, 21 + sag // 2, 'v')                  # leaf vein
    # thorax: upright neck
    cv.line(16 + lean // 2, 20 + sag // 2, hx - 1, hy + 2, 'g', w=2)
    # head: triangle with big eyes
    cv.ellipse(hx, hy, 2.6, 2, 'l')
    cv.put(hx + 2, hy + 1, 'g'); cv.put(hx + 3, hy + 1, 'G')
    cv.put(hx - 1, hy - 1, 'e'); cv.put(hx + 1, hy - 1, 'e'); cv.put(hx + 1, hy, 'k')
    cv.line(hx - 1, hy - 2, hx - 3, hy - 6, 'G'); cv.line(hx + 1, hy - 2, hx + 2, hy - 6, 'G')   # antennae
    # raptorial arms
    sx, sy = hx - 1, hy + 3
    if pose == 'guard':      # raised high, crossed
        cv.poly([(sx, sy), (sx + 3, sy - 5), (sx + 1, sy - 9)], 'l', w=2)
        cv.poly([(sx, sy), (sx + 5, sy - 4), (sx + 6, sy - 8)], 'g', w=2)
    elif pose == 'windup':   # pulled back
        cv.poly([(sx, sy), (sx - 3, sy - 2), (sx - 5, sy + 1)], 'l', w=2)
    elif pose == 'slash':    # thrust forward
        cv.poly([(sx, sy), (sx + 5, sy - 1), (sx + 10, sy + 1)], 'l', w=2)
        cv.put(sx + 11, sy + 2, 'e')
    elif pose == 'stunned':
        cv.poly([(sx, sy), (sx + 1, sy + 4), (sx + 3, sy + 6)], 'l')
    else:                    # folded, praying
        cv.poly([(sx, sy), (sx + 3, sy + 1), (sx + 3, sy - 2)], 'l', w=2)
    return cv.g

# ====================================================================== PILLBUG ROLLER (≈ 22 x 11 px)
PB = dict(p='#7c8494', P='#555c6a', d='#3a3f4a', l='#a9b0bd', k='#121214', w='#f3f3f3', y='#f0e86a')

def pillbug(pose='idle', phase=0):
    cv = Canvas(32, 32)
    G = 30
    if pose in ('curl', 'roll'):
        cx, cy, r = 16, G - 6, 6.5
        cv.ellipse(cx, cy, r, r, 'p')
        a0 = phase * 0.6
        for i in range(4):                      # plate lines (rotate while rolling)
            a = a0 + i * math.pi / 4
            cv.line(cx + math.cos(a) * r, cy + math.sin(a) * r, cx - math.cos(a) * r, cy - math.sin(a) * r, 'P')
        cv.ellipse(cx - 2, cy - 3, 2, 1.2, 'l')
        return cv.g
    cx, cy = 15, G - 5
    cv.ellipse(cx, cy, 11, 5.5, 'p')            # dome
    cv.rect(4, G - 1, 26, G, 'p')
    for i, x in enumerate(range(7, 25, 3)):     # plates
        cv.line(x, cy - 5, x - 1, G - 1, 'P')
    cv.ellipse(cx - 2, cy - 3, 6, 1.3, 'l')     # shine
    cv.ellipse(26, G - 2, 2.5, 2, 'd')          # head (front)
    cv.put(27, G - 3, 'w' if pose != 'dizzy' else 'y')
    cv.line(27, G - 4, 30, G - 7, 'd'); cv.line(28, G - 3, 31, G - 5, 'd')   # antennae
    for i, lx in enumerate(range(7, 24, 4)):    # little legs
        off = (1 if (i + phase) % 2 else 0)
        cv.put(lx + off, G + 1 - 1, 'd')
    if pose == 'dizzy':
        for i in range(5):                      # little stars
            a = i * 1.3
            cv.put(16 + math.cos(a) * 5, G - 13 + math.sin(a) * 2, 'y')
    return cv.g

# ====================================================================== WASP NEST (≈ 18 px tall, hangs)
NE = dict(n='#c9b48a', N='#9c8660', d='#6e5c40', h='#2a1d15', s='#5a4a32', y='#f2c230')

def nest(pose='idle', phase=0):
    cv = Canvas(32, 32)
    B = 30                                      # bottom of the nest
    cv.rect(15, 8, 16, 12, 's')                 # stalk up to the ceiling
    cv.ellipse(16, 21, 8 + (0.5 if phase else 0), 9.5, 'n')
    for y in range(13, 30, 3):                  # paper layers
        w = 8 * math.sqrt(max(0, 1 - ((y - 21) / 9.5) ** 2))
        cv.line(16 - w + 1, y, 16 + w - 1, y, 'N')
    cv.ellipse(16, B - 2, 2.2, 1.6, 'h')        # entrance hole
    if pose == 'buzz':
        cv.put(14, B - 3, 'y'); cv.put(18, B - 2, 'y'); cv.put(16, B - 4, 'y')
    return cv.g

# ====================================================================== WASP (≈ 10 px)
WA = dict(y='#f2c230', k='#1a1610', w='#dfe8f0', W='#a9bccb', r='#c03a2a')

def wasp(pose='idle', phase=0):
    cv = Canvas(32, 32)
    cy = 28                                      # body sits on the feet line (bottom of the canvas)
    cv.ellipse(13, cy, 3.6, 2.2, 'y')           # abdomen
    cv.line(11, cy - 2, 11, cy + 2, 'k'); cv.line(14, cy - 2, 14, cy + 2, 'k')
    cv.put(9, cy + (1 if pose == 'dart' else 0), 'k')   # stinger
    cv.ellipse(18, cy - 0.5, 2, 1.8, 'y')       # head
    cv.put(19, cy - 1, 'r')
    if pose == 'dart':
        cv.poly([(15, cy - 2), (11, cy - 4), (9, cy - 3)], 'w')
    else:
        up = phase == 0
        cv.ellipse(15, cy - 4 if up else cy - 2, 2.5, 1.5 if up else 1, 'w')
        cv.ellipse(13, cy - 4 if up else cy - 2, 1.8, 1.2, 'W')
    return cv.g

BUILD = {
    'LeafMantis': dict(pal=MA, frames=[mantis('idle', 0), mantis('idle', 1), mantis('guard'), mantis('windup'), mantis('slash'), mantis('stunned')],
                       dur=[0.5, 0.5, 0.2, 0.2, 0.2, 0.2],
                       tags=[('idle', 1, 2), ('guard', 3, 3), ('windup', 4, 4), ('slash', 5, 5), ('stunned', 6, 6)]),
    'PillbugRoller': dict(pal=PB, frames=[pillbug('idle', 0), pillbug('idle', 1), pillbug('curl'), pillbug('roll', 1), pillbug('roll', 2), pillbug('dizzy')],
                          dur=[0.25, 0.25, 0.2, 0.06, 0.06, 0.2],
                          tags=[('idle', 1, 2), ('curl', 3, 3), ('roll', 4, 5), ('dizzy', 6, 6)]),
    'WaspNest': dict(pal=NE, frames=[nest('idle', 0), nest('idle', 1), nest('buzz')], dur=[0.6, 0.6, 0.2],
                     tags=[('idle', 1, 2), ('buzz', 3, 3)]),
    'Wasp': dict(pal=WA, frames=[wasp('idle', 0), wasp('idle', 1), wasp('dart')], dur=[0.05, 0.05, 0.2],
                 tags=[('idle', 1, 2), ('dart', 3, 3)]),
}

if __name__ == '__main__':
    meta, prev = {}, []
    W = H = 32
    for name, e in BUILD.items():
        pal = {k: hexrgb(v) for k, v in e['pal'].items()}; pal['o'] = hexrgb(OUTLINE)
        merged = []
        for i, main in enumerate(e['frames']):
            ol = outline(main, W, H)
            for lname, L in (('Outline', ol), ('Main', main)):
                png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], W, H)
            merged.append(merge(ol, main))
        meta[name] = dict(w=W, h=H, frames=len(merged), dur=','.join(map(str, e['dur'])),
                          tags=','.join(f'{t}:{a}-{b}' for t, a, b in e['tags']),
                          pal=','.join([OUTLINE] + list(e['pal'].values())))
        prev.append((merged, pal))
    json.dump(meta, open('ds_meta.json', 'w'), indent=1)
    S, pad = 7, 8
    pw = max(len(f) for f, _ in prev) * (W * S + pad); ph = len(prev) * (H * S + pad)
    img = [[(60, 90, 60, 255)] * pw for _ in range(ph)]
    for r, (frames, pal) in enumerate(prev):
        for n, fr in enumerate(frames):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[r * (H * S + pad) + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
    png('ds_preview.png', img, pw, ph)
    print('ok', list(meta))
