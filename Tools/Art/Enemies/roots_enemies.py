"""Roots enemies (Nov 30), placeholder art. Facing right, drawn with shapes (big_enemies.py), feet on the bottom row.
  CaveCricket 28x20: idle (2), crouch, leap, dazed
  Earthworm   18x16: idle, breach (the head; its body segments are drawn by the game)
The Rat King and its King Rats reuse the Ronin Rat art (scaled and tinted in the builder).
Run from a scratch folder: python3 <path>/roots_enemies.py  -> layer PNGs, ro_meta.json, ro_preview.png
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

CRICKET = dict(a='#8c84a8', A='#5e5878', l='#c2bad8', e='#e8f4ff', p='#140f0e', s='#3e3a52')

def cricket(pose='idle', phase=0):
    W, H, G = 28, 20, 19
    cv = Canvas(W, H)
    crouch = {'crouch': 2, 'dazed': 1}.get(pose, 0)
    rise = {'leap': -3}.get(pose, 0)
    cy = G - 5 + crouch + rise + (phase if pose == 'idle' else 0)
    cv.ellipse(12, cy, 7, 3.6, 'a')                                              # body
    cv.ellipse(11, cy + 2, 5, 1.4, 'A')
    cv.ellipse(19, cy - 1, 3, 2.8, 'a')                                          # head
    cv.put(20, cy - 2, 'e'); cv.put(21, cy - 2, 'p')
    # antennae sweeping back over the body
    cv.line(20, cy - 4, 14, cy - 9, 's'); cv.line(14, cy - 9, 6, cy - 10, 's')
    cv.line(21, cy - 3, 16, cy - 8 + (1 if pose == 'dazed' else 0), 's')
    # the big hind leg: folded high (crouch), kicked straight out (leap)
    if pose == 'leap':
        cv.line(7, cy, 2, cy + 6, 'l', w=2); cv.line(2, cy + 6, 0, G, 'l')
    else:
        kx, ky = 8, cy - 4 - crouch
        cv.line(9, cy, kx, ky, 'l', w=2); cv.line(kx, ky, 3, G, 'l', w=1)
    for lx in (14, 17):                                                          # front legs
        cv.line(lx, cy + 2, lx + (1 if pose != 'leap' else 3), G if pose != 'leap' else G - 3, 's')
    if pose == 'dazed':
        for x in (11, 15): cv.put(x, cy - 6, 'e'); cv.put(x + 1, cy - 7, 'e')
    return cv.g, W, H

WORM = dict(a='#e09a96', A='#b86a68', d='#7a3a3a', m='#3a1414', e='#140f0e', t='#f0c8c0')

def worm(pose='idle', phase=0):
    W, H = 18, 16
    cv = Canvas(W, H)
    cv.ellipse(8, 8, 7, 6.5, 'a')                                               # round head
    cv.ellipse(7, 11, 5, 2, 'A')
    for k in range(3): cv.line(3 + k * 3, 3, 3 + k * 3, 13, 'A')                # ring lines
    gape = 3 if pose == 'breach' else 1
    cv.ellipse(14, 8, 2.5, gape, 'm')                                            # mouth
    for y in range(8 - gape, 8 + gape + 1, 2): cv.put(16, y, 't')               # little teeth
    cv.put(11, 5, 'e')                                                           # (tiny eye)
    return cv.g, W, H

SPRITES = {
    'CaveCricket': (CRICKET, cricket, [('idle', 0), ('idle', 1), ('crouch', 0), ('leap', 0), ('dazed', 0)],
                    [0.4, 0.4, 0.2, 0.2, 0.2], [('idle', 1, 2), ('crouch', 3, 3), ('leap', 4, 4), ('dazed', 5, 5)]),
    'Earthworm': (WORM, worm, [('idle', 0), ('breach', 0)], [0.3, 0.2], [('idle', 1, 1), ('breach', 2, 2)]),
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
    json.dump(meta, open('ro_meta.json', 'w'), indent=1)
    S, pad = 8, 6
    PW = max(len(m) * (w * S + pad) for m, _, w, _ in previews)
    PH = sum(h * S + pad for *_, h in previews)
    img = [[(40, 40, 70, 255)] * PW for _ in range(PH)]
    oy = 0
    for merged, pal, W, H in previews:
        for n, fr in enumerate(merged):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[oy + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
        oy += H * S + pad
    png('ro_preview.png', img, PW, PH)
    print('ok', ', '.join(SPRITES))
