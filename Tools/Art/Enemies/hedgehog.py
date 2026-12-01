"""Burr Hedgehog (Dec 2026, Canopy anti-pogo): a small hedgehog whose spines stand straight up when you're above it.
Facing right, drawn with shapes (big_enemies.py).
  BurrHedgehog 28x30: idle (2), tell, bristle, flat, windup, butt, stunned
Run from a scratch folder: python3 <path>/hedgehog.py  -> layer PNGs, hh_meta.json, hh_preview.png
Then build the .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

# s/S spines (tips light), b body, B belly, f face, n nose, e eye, w white (speed lines), y dizzy stars
HH = dict(s='#5a4030', S='#c8b48c', b='#7a5a40', B='#d8c4a0', f='#e6d2ae', n='#1a1210', e='#141010',
          w='#f3f3f3', y='#f4e04c', d='#3a2a20')


def hedgehog(pose='idle', phase=0):
    W, H, G = 28, 30, 29
    cv = Canvas(W, H)
    bob = phase if pose == 'idle' else 0
    lean = {'windup': -2, 'butt': 3}.get(pose, 0)
    flat = pose == 'flat'
    cx, cy = 12 + lean, G - 5 + bob + (1 if flat else 0)
    ry = 4.2 if flat else 5.2
    # ---- spines: lying back along the body, or standing straight up (tell: half up)
    up = {'bristle': 1.0, 'tell': 0.5}.get(pose, 0.0)
    n = 9
    for i in range(n):
        t = i / (n - 1)
        bx = cx - 7 + t * 12                       # base along the back
        by = cy - ry * math.sin(math.pi * (0.15 + 0.7 * t)) + 1
        if up > 0:
            ln = (8 + 7 * up) * (0.7 + 0.3 * math.sin(math.pi * t))
            ang = math.radians(90 + (0.5 - t) * 40 * (1.2 - up))     # fan, straighter when fully up
        else:
            ln = 6 if not flat else 4
            ang = math.radians(160 - t * 40)                          # swept back
        tx, ty = bx + math.cos(ang) * ln, by - math.sin(ang) * ln
        cv.line(bx, by, tx, ty, 's')
        cv.put(tx, ty, 'S')
    # ---- body
    cv.ellipse(cx, cy, 8, ry, 'b')
    cv.rect(int(cx - 6), int(cy + 2), int(cx + 5), int(cy + ry - 1), 'B')   # belly
    for lx in (cx - 4, cx + 3):                                             # feet
        cv.put(lx, G, 'd'); cv.put(lx + 1, G, 'd')
    # ---- face out front
    fx, fy = cx + 7, cy + 1
    cv.ellipse(fx, fy, 3.2, 2.6, 'f')
    cv.put(fx + 3, fy, 'n'); cv.put(fx + 4, fy, 'n')                        # nose
    if pose == 'stunned':
        cv.put(fx - 1, fy - 2, 'e'); cv.put(fx, fy - 1, 'e')                # squint
        for x in (cx - 3, cx + 2): cv.put(x, cy - 9, 'y'); cv.put(x + 1, cy - 10, 'y')
    else:
        cv.put(fx, fy - 1, 'e')
    if pose == 'butt':
        for k in range(3): cv.put(cx - 10 - k * 2, cy - 2 + k * 2, 'w')     # speed lines
    return cv.g, W, H


SPRITES = {
    'BurrHedgehog': (HH, hedgehog,
                     [('idle', 0), ('idle', 1), ('tell', 0), ('bristle', 0), ('flat', 0), ('windup', 0), ('butt', 0), ('stunned', 0)],
                     [0.4, 0.4, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2],
                     [('idle', 1, 2), ('tell', 3, 3), ('bristle', 4, 4), ('flat', 5, 5), ('windup', 6, 6), ('butt', 7, 7),
                      ('stunned', 8, 8)]),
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
    json.dump(meta, open('hh_meta.json', 'w'), indent=1)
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
    png('hh_preview.png', img, PW, PH)
    print('ok', ', '.join(SPRITES))
