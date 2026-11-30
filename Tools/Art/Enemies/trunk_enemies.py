"""Trunk enemies (Dec 2): Heartwood Borer, Amber Slug, Shellback Snail. Facing right, drawn with shapes (big_enemies.py).
  HeartwoodBorer 32x24: idle (2), windup, lunge, emerge, burrow, stunned
  AmberSlug      40x28: idle (2), rear, spit
  ShellbackSnail 36x28: idle (2), tuck, windup, jab, stunned
Run from a scratch folder: python3 <path>/trunk_enemies.py  -> layer PNGs, tr_meta.json, tr_preview.png
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas


# ====================================================================== HEARTWOOD BORER (32x24)
BORER = dict(g='#e8dcc0', G='#c9b48e', d='#9c855e', h='#5a3a22', H='#3a2416', s='#d9c27a', S='#8c6c3a',
             e='#f4e04c', p='#140f0e', w='#a88a60')

def borer(pose='idle', phase=0):
    W, H, G = 32, 24, 22
    cv = Canvas(W, H)
    sink = {'emerge': 3, 'burrow': 6}.get(pose, 0)          # half in the wood
    lean = {'windup': -2, 'lunge': 1}.get(pose, 0)
    bob = phase if pose == 'idle' else 0
    cy = G - 4 + sink + bob
    # ---- grub body: four fat segments, back to front
    for i, (sx, r) in enumerate(((-9, 3.6), (-5, 4.2), (-1, 4.6), (3, 4.4))):
        cv.ellipse(13 + sx + lean, cy, r, r * 0.95, 'g')
        cv.line(13 + sx + lean + r - 1, cy - r + 1, 13 + sx + lean + r - 1, cy + r - 1, 'G')   # segment line
    cv.rect(3 + lean, cy + 2, 18 + lean, cy + 3, 'G')                                          # belly shade
    for i in range(4): cv.put(5 + i * 4 + lean, cy + 4, 'd')                                   # little legs
    # ---- head + spear mandible
    hx, hy = 19 + lean, cy - 1
    cv.ellipse(hx, hy, 3.6, 3.4, 'h')
    cv.put(hx - 1, hy - 2, 'H'); cv.put(hx + 1, hy - 2, 'H')
    cv.rect(hx + 1, hy - 1, hx + 2, hy, 'e'); cv.put(hx + 2, hy, 'p')                           # eye
    reach = {'windup': 3, 'lunge': 8, 'stunned': 2}.get(pose, 5)
    tilt = -1 if pose == 'stunned' else 0
    cv.line(hx + 3, hy + 1, hx + 3 + reach, hy + 1 + tilt, 's', w=2 if pose == 'lunge' else 1)
    cv.put(hx + 4 + reach, hy + 1 + tilt, 'S')                                                  # spear tip
    if pose == 'lunge':
        for k in range(3): cv.put(hx - 6 - k * 3, hy - 4 + k, 'w')                              # speed lines
    if pose in ('emerge', 'burrow'):                                                            # wood chips around it
        for x, y in ((4, G - 2), (8, G - 4), (26, G - 3), (29, G - 1), (12, G - 1)):
            cv.put(x, y, 'w'); cv.put(x + 1, y, 'd')
        cv.rect(2, G - 1 + (1 if pose == 'emerge' else 0), 30, G, 'H')                         # the hole
    if pose == 'stunned':
        for x in (14, 18): cv.put(x, cy - 6, 'e'); cv.put(x + 1, cy - 7, 'e')
    # keep the body off the canvas bottom (rows under the ground are cut: it's in the wood)
    for y in range(G + 1, H): cv.g[y] = [None] * W
    return cv.g, W, H


# ====================================================================== AMBER SLUG (40x28)
SLUG = dict(a='#e8a032', A='#c47a1c', l='#f6c860', L='#fde7a0', d='#8c5414', e='#2a1a0c', s='#f0b850',
            S='#b06a14', w='#fff4c8')

def slug(pose='idle', phase=0):
    W, H, G = 40, 28, 26
    cv = Canvas(W, H)
    rear = pose in ('rear', 'spit')
    bob = phase if pose == 'idle' else 0
    # ---- body: a long low blob, front raised when rearing
    cv.ellipse(18, G - 4 + bob, 15, 4.5, 'a')
    cv.rect(4, G - 1, 33, G, 'A')                                    # foot
    if rear:
        cv.ellipse(29, G - 9, 5.5, 7.5, 'a')                         # reared-up front
        hx, hy = 31, G - 15
    else:
        cv.ellipse(31, G - 5 + bob, 5.5, 4.5, 'a')
        hx, hy = 33, G - 8 + bob
    # ---- glossy back + sap blobs inside
    cv.ellipse(15, G - 7 + bob, 9, 1.6, 'l'); cv.put(12, G - 7 + bob, 'L'); cv.put(18, G - 8 + bob, 'L')
    for x, y in ((9, G - 3), (16, G - 2), (22, G - 4)): cv.put(x, y + bob, 'A'); cv.put(x + 1, y + bob, 'A')
    # ---- eyestalks
    for dx, ln in ((0, 5), (3, 4)):
        cv.line(hx + dx - 1, hy, hx + dx + 1, hy - ln, 'A')
        cv.put(hx + dx + 1, hy - ln - 1, 'e'); cv.put(hx + dx + 2, hy - ln - 1, 'e')
    # ---- mouth: open with a glob when spitting
    if pose == 'spit':
        cv.ellipse(hx + 4, hy + 3, 1.8, 1.4, 'd')
        cv.ellipse(hx + 7, hy + 1, 2.2, 2.0, 's'); cv.put(hx + 7, hy, 'w')
    elif pose == 'rear':
        cv.rect(hx + 2, hy + 3, hx + 4, hy + 3, 'd')
        cv.put(hx + 4, hy + 5, 's'); cv.put(hx + 4, hy + 6, 's')     # drool
    else:
        cv.put(hx + 3, hy + 3, 'd'); cv.put(hx + 4, hy + 3, 'd')
    # sap drips under the tail
    cv.put(5, G, 'S'); cv.put(8, G, 'S')
    return cv.g, W, H


# ====================================================================== SHELLBACK SNAIL (36x28)
SNAIL = dict(b='#d8d0b4', B='#b0a684', m='#7a6248', M='#5a4632', r='#9c8064', R='#3e2e22', e='#140f0e',
             y='#f4e04c', k='#c9b890')

def snail(pose='idle', phase=0):
    W, H, G = 36, 28, 26
    cv = Canvas(W, H)
    bob = phase if pose == 'idle' else 0
    tuck = pose == 'tuck'
    stun = pose == 'stunned'
    # ---- foot/body under the shell, head out front
    cv.rect(6, G - 2, 28 if not tuck else 22, G, 'b')
    cv.rect(6, G, 28 if not tuck else 22, G, 'B')
    head = {'windup': -2, 'jab': 6, 'tuck': -8, 'stunned': 0}.get(pose, 0)
    if not tuck:
        hx, hy = 28 + head, G - 5
        cv.ellipse(hx, hy, 3.6, 3.4, 'b')
        cv.line(hx - 4, G - 2, hx - 1, hy + 1, 'b', w=2)             # neck
        cv.put(hx + 1, hy - 1, 'e'); cv.put(hx + 3, hy + 1, 'B')    # eye, mouth
        for dx, ln in ((-1, 5), (1, 4)):                             # eyestalks
            cv.line(hx + dx, hy - 2, hx + dx + 1, hy - 2 - ln, 'B')
            cv.put(hx + dx + 1, hy - 3 - ln, 'e')
        if pose == 'jab':
            for k in range(3): cv.put(hx - 9 - k * 2, hy - 1 + k, 'k')
    # ---- the shell: big spiral, ridged; lifted a bit and tilted when stunned
    sy = G - 10 + bob - (2 if stun else 0)
    sx = 14 + (1 if tuck else 0)
    cv.ellipse(sx, sy, 10, 9, 'm')
    cv.ellipse(sx + 1, sy - 1, 7, 6.5, 'r')
    cv.ellipse(sx + 2, sy - 1, 4.5, 4.2, 'm')
    cv.ellipse(sx + 2, sy - 1, 2, 2, 'r')
    cv.put(sx + 2, sy - 1, 'R')
    for i in range(6):                                               # ridges on the rim (the armored back)
        a = math.radians(110 + i * 28)
        cv.line(sx + math.cos(a) * 7, sy - math.sin(a) * 6.5, sx + math.cos(a) * 10, sy - math.sin(a) * 9, 'M')
    cv.line(sx - 8, sy + 7, sx + 8, sy + 7, 'M')                     # shell lip
    if stun:
        for x in (sx - 3, sx + 3): cv.put(x, sy - 11, 'y'); cv.put(x + 1, sy - 12, 'y')
    return cv.g, W, H


SPRITES = {
    'HeartwoodBorer': (BORER, borer, [('idle', 0), ('idle', 1), ('windup', 0), ('lunge', 0), ('emerge', 0), ('burrow', 0), ('stunned', 0)],
                       [0.3, 0.3, 0.2, 0.2, 0.2, 0.2, 0.2],
                       [('idle', 1, 2), ('windup', 3, 3), ('lunge', 4, 4), ('emerge', 5, 5), ('burrow', 6, 6), ('stunned', 7, 7)]),
    'AmberSlug': (SLUG, slug, [('idle', 0), ('idle', 1), ('rear', 0), ('spit', 0)], [0.5, 0.5, 0.2, 0.2],
                  [('idle', 1, 2), ('rear', 3, 3), ('spit', 4, 4)]),
    'ShellbackSnail': (SNAIL, snail, [('idle', 0), ('idle', 1), ('tuck', 0), ('windup', 0), ('jab', 0), ('stunned', 0)],
                       [0.5, 0.5, 0.2, 0.2, 0.2, 0.2],
                       [('idle', 1, 2), ('tuck', 3, 3), ('windup', 4, 4), ('jab', 5, 5), ('stunned', 6, 6)]),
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
    json.dump(meta, open('tr_meta.json', 'w'), indent=1)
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
    png('tr_preview.png', img, PW, PH)
    print('ok', ', '.join(SPRITES))
