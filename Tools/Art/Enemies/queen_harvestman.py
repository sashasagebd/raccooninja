"""Placeholder art (Nov 30): the Termite Queen (Boss 2), her Termite Worker, and the Harvestman. Facing right, drawn with
shapes like trunk_enemies.py. Feet/ground on the bottom row (the importer's pivot sits at the hitbox's feet).
  TermiteQueen  72x56: idle (2), screech, brood, spit, pulse, rest
  TermiteWorker 16x12: idle, walk (2)
  Harvestman    40x24: idle, walk (2)
Run from a scratch folder: python3 <path>/queen_harvestman.py  -> layer PNGs, qh_meta.json, qh_preview.png
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas


# ====================================================================== TERMITE QUEEN (72x56)
QUEEN = dict(a='#efe2c2', b='#c9b58e', d='#a8916a', t='#7a4a26', T='#4a2a14', c='#f2c440', C='#b8860b',
             e='#f4e04c', p='#140f0e', w='#fffbe8', g='#8cd43c', m='#c0504a', r='#e8503c')

def queen(pose='idle', phase=0):
    W, H, G = 72, 56, 55
    cv = Canvas(W, H)
    swell = {'brood': 2, 'pulse': 2}.get(pose, 0) + (phase if pose == 'idle' else 0)
    # ---- the huge abdomen (back, left), banded
    ax, ay, rx, ry = 29, G - 15 + (0 if swell == 0 else -1), 25 + swell, 14 + swell
    if pose == 'pulse': cv.ellipse(ax, ay, rx + 1, ry + 1, 'r')                 # glowing rim: the shockwave builds
    cv.ellipse(ax, ay, rx, ry, 'a')
    cv.ellipse(ax + 2, ay + ry * 0.55, rx * 0.85, ry * 0.35, 'd')               # belly shade
    for i in range(-3, 4):                                                       # bands
        x = ax + i * 6
        top, bot = ay - int(ry * 0.9), ay + int(ry * 0.9)
        cv.line(x, top + abs(i), x + 1, bot - abs(i), 'b')
    cv.ellipse(ax - 6, ay - ry + 4, 6, 2, 'w')                                   # shine
    if pose == 'brood':                                                          # eggs at the tail end
        for (ex, ey) in ((5, G - 6), (8, G - 3), (3, G - 2), (11, G - 1)):
            cv.ellipse(ex, ey, 2, 1.5, 'w'); cv.put(ex - 1, ey - 1, 'b')
    # ---- thorax and legs (front, right)
    hx_off = {'spit': 2, 'rest': 1}.get(pose, 0)
    tx, ty = 54 + hx_off, G - 14
    cv.ellipse(tx, ty, 7, 6, 't')
    cv.ellipse(tx - 1, ty + 3, 5, 2, 'T')
    for i, lx in enumerate((tx - 6, tx - 2, tx + 3)):                             # legs
        cv.line(lx, ty + 4, lx - 2 + i, G, 'T')
        cv.put(lx - 2 + i, G, 'T'); cv.put(lx - 1 + i, G, 'T')
    # ---- head (raised for a screech, drooped at rest), joined to the thorax
    lift = {'screech': -3, 'rest': 3, 'spit': 1}.get(pose, 0)
    hx, hy = 62 + hx_off, G - 22 + lift
    cv.line(tx + 3, ty - 3, hx - 3, hy + 2, 't', w=3)                            # neck
    cv.ellipse(hx, hy, 5.5, 5, 't')                                              # round termite head
    cv.ellipse(hx - 1, hy + 2, 4, 1.8, 'T')
    # beaded antennae, reaching forward and up
    ant = -2 if pose == 'screech' else (2 if pose == 'rest' else 0)
    for (ox, sx) in ((2, 0), (0, -2)):
        x0, y0 = hx + ox, hy - 4
        x1, y1 = hx + ox + 3 + sx, hy - 8 + ant
        x2, y2 = hx + ox + 7 + sx, hy - 7 + ant + (2 if pose == 'rest' else 0)
        cv.line(x0, y0, x1, y1, 'T'); cv.line(x1, y1, x2, y2, 'T')
        cv.put(x2, y2, 'd')
    # a small gold tiara on the brow
    cv.rect(hx - 3, hy - 5, hx + 2, hy - 4, 'c'); cv.put(hx - 1, hy - 6, 'c'); cv.put(hx + 1, hy - 6, 'C'); cv.put(hx - 3, hy - 6, 'C')
    # eye
    if pose == 'rest':
        cv.line(hx + 2, hy - 1, hx + 4, hy - 1, 'p')
    else:
        cv.rect(hx + 2, hy - 2, hx + 4, hy - 1, 'e'); cv.put(hx + 4, hy - 1, 'p')
    # chunky pincers (open wider to screech or spit)
    gape = {'screech': 3, 'spit': 2, 'pulse': 1}.get(pose, 0)
    cv.line(hx + 5, hy + 1, hx + 9, hy - gape, 'T', w=2)
    cv.line(hx + 5, hy + 3, hx + 9, hy + 3 + gape, 'T', w=2)
    if gape: cv.rect(hx + 5, hy + 1, hx + 6, hy + 2 + gape // 2, 'm')
    if pose == 'spit':
        cv.ellipse(hx + 9, hy + 2, 1.6, 1.6, 'g')
        cv.put(hx + 6, hy + 5, 'g'); cv.put(hx + 7, hy + 6, 'g')
    return cv.g, W, H


# ====================================================================== TERMITE WORKER (16x12)
WORKER = dict(a='#e4cfa4', b='#b89a6a', h='#6a3e1e', H='#3e2210', e='#f4e04c')

def worker(pose='idle', phase=0):
    W, H, G = 16, 12, 11
    cv = Canvas(W, H)
    cy = G - 3
    cv.ellipse(5, cy, 4, 2.6, 'a')                                               # abdomen
    cv.line(4, cy - 2, 4, cy + 2, 'b')
    cv.ellipse(10, cy, 2.4, 2.2, 'b')                                            # thorax
    cv.ellipse(13, cy - 1, 2.2, 2, 'h')                                          # head
    cv.put(14, cy - 2, 'e')
    cv.line(15, cy, 15, cy + 1, 'H')                                             # mandible
    step = 1 if (pose == 'walk' and phase) else 0
    for i, lx in enumerate((8, 10, 12)):                                         # legs
        d = (step if i % 2 == 0 else -step)
        cv.line(lx, cy + 2, lx + d, G, 'H')
    return cv.g, W, H


# ====================================================================== HARVESTMAN (32x24)
HARV = dict(a='#8a6448', A='#62442e', l='#b89a78', e='#f0e0b0')

def harvestman(pose='idle', phase=0):
    W, H, G = 40, 24, 23
    cv = Canvas(W, H)
    bx, by = 20, G - 4
    lift = (1 if phase else -1) if pose == 'walk' else 0
    # 4 legs a side: up to a high knee, then down to a tip on the bottom row, fanned well apart
    for i in range(4):
        for side in (-1, 1):
            k = lift if (i + (side > 0)) % 2 == 0 else -lift
            kx, ky = bx + side * (4 + i * 3), 2 + i * 3 + k
            tx = max(0, min(W - 1, bx + side * (8 + i * 4)))
            cv.line(bx + side * 2, by - 1, kx, ky, 'l')
            cv.line(kx, ky, tx, G, 'l')
    cv.ellipse(bx, by, 4, 3, 'a')                                                # body
    cv.ellipse(bx, by + 1, 3, 1.5, 'A')
    cv.put(bx + 2, by - 1, 'e'); cv.put(bx + 3, by - 1, 'e')                     # eyes
    return cv.g, W, H


SPRITES = {
    'TermiteQueen': (QUEEN, queen, [('idle', 0), ('idle', 1), ('screech', 0), ('brood', 0), ('spit', 0), ('pulse', 0), ('rest', 0)],
                     [0.5, 0.5, 0.2, 0.2, 0.2, 0.2, 0.2],
                     [('idle', 1, 2), ('screech', 3, 3), ('brood', 4, 4), ('spit', 5, 5), ('pulse', 6, 6), ('rest', 7, 7)]),
    'TermiteWorker': (WORKER, worker, [('idle', 0), ('walk', 0), ('walk', 1)], [0.4, 0.12, 0.12],
                      [('idle', 1, 1), ('walk', 2, 3)]),
    'Harvestman': (HARV, harvestman, [('idle', 0), ('walk', 0), ('walk', 1)], [0.4, 0.18, 0.18],
                   [('idle', 1, 1), ('walk', 2, 3)]),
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
    json.dump(meta, open('qh_meta.json', 'w'), indent=1)
    S, pad = 6, 6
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
    png('qh_preview.png', img, PW, PH)
    print('ok', ', '.join(SPRITES))
