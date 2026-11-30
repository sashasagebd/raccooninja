"""Boss 1: the Nest Mother (Nov 30), a huge brown bird, 64x56, facing right. Drawn with shapes like big_enemies.py.
Tags: idle (2 frames), crouch (pounce tell), air (hops and pounces), spray (feather tell), screech (orbs, intro, rage),
stuck (beak in the floor after a pounce; also her stagger),
dash (Dec 1: low lunge, wings swept back: the dash slash's glint and the dash itself).
Run from a scratch folder: python3 <path>/nest_mother.py  -> layer PNGs, nm_meta.json, nm_preview.png
Then build the .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

PAL = dict(b='#3f2b20', f='#6b4a33', F='#8c6747', c='#e6d6b4', C='#c4ad86', k='#eaa632', K='#a86a1c',
           e='#f4e04c', p='#140f0e', l='#c98a2e', L='#8c5c1c', w='#f8f0dc')
W, H = 64, 56
G = 54                                       # ground row (outline goes on 55)


def wing_fan(cv, x0, y0, angles, length, col_a='b', col_b='f'):
    """Feathers radiating from (x0, y0): one line each, alternating shades, darker tips."""
    for i, a in enumerate(angles):
        r = math.radians(a)
        x1, y1 = x0 + math.cos(r) * length, y0 - math.sin(r) * length
        cv.line(x0, y0, x1, y1, col_a if i % 2 else col_b, w=2)
        cv.put(x1, y1, 'b')


def bird(pose='idle', phase=0):
    cv = Canvas(W, H)
    bob = phase if pose == 'idle' else 0
    dy = {'idle': 0, 'crouch': 5, 'air': -3, 'spray': 0, 'screech': -1, 'stuck': 4, 'dash': 4}[pose]
    cx, cy = 28, G - 17 + dy + bob           # body center
    lean = 4 if pose == 'stuck' else 0

    # ---- wings behind the body (spread for air/spray)
    if pose == 'spray':
        wing_fan(cv, cx - 4, cy - 6, [100, 112, 124, 136, 148, 160], 20)
    elif pose == 'dash':
        wing_fan(cv, cx - 2, cy - 5, [158, 166, 174, 182], 22)        # swept straight back
    elif pose == 'air':
        wing_fan(cv, cx - 2, cy - 4, [150, 160, 170, 180, 190], 24)
        wing_fan(cv, cx + 2, cy - 6, [60, 75, 90, 105], 18, 'f', 'F')

    # ---- tail: long feathers trailing back
    for i, (tx, ty) in enumerate(((-27, -5), (-28, -1), (-27, 3), (-24, 6))):
        cv.line(cx - 12, cy + 1, cx + tx, cy + ty + (2 if pose == 'stuck' else 0), 'b' if i % 2 else 'f', w=2)

    # ---- legs
    if pose == 'air':
        for lx in (-4, 3):
            cv.line(cx + lx, cy + 10, cx + lx - 4, cy + 15, 'l')
            cv.line(cx + lx - 4, cy + 15, cx + lx - 1, cy + 17, 'L')
    else:
        for lx in (-5, 4):
            knee = cy + 11 + (2 if pose == 'crouch' else 0)
            cv.line(cx + lx, knee, cx + lx + (1 if pose == 'crouch' else 0), G, 'l', w=2)
            cv.line(cx + lx - 2, G, cx + lx + 4, G, 'L')          # toes
            cv.put(cx + lx + 5, G, 'p')                            # talon

    # ---- body
    cv.ellipse(cx + lean, cy, 16, 12.5, 'f')
    cv.ellipse(cx - 3 + lean, cy - 5, 12, 6, 'b')                 # dark back
    cv.ellipse(cx - 3 + lean, cy, 11, 7, 'F')                     # folded wing
    for i in range(4):                                             # wing feather lines
        x = cx - 11 + lean + i * 5
        cv.line(x, cy + 2, x + 4, cy - 3, 'b')
    cv.ellipse(cx + 8 + lean, cy + 3, 8, 9, 'c')                  # cream breast
    for i in range(3):                                             # breast chevrons
        yy = cy + i * 3
        cv.line(cx + 5 + lean, yy, cx + 7 + lean, yy + 1, 'C'); cv.line(cx + 7 + lean, yy + 1, cx + 9 + lean, yy, 'C')

    # ---- head
    if pose == 'stuck':
        hx, hy = cx + 19, G - 7                                     # head down at the floor
    elif pose == 'screech':
        hx, hy = cx + 12, cy - 17
    elif pose == 'crouch':
        hx, hy = cx + 15, cy - 9
    elif pose == 'dash':
        hx, hy = cx + 19, cy - 6                                    # neck stretched forward
    else:
        hx, hy = cx + 13, cy - 13
    cv.line(cx + 8 + lean, cy - 6, hx - 2, hy + 3, 'f', w=2)           # neck
    cv.ellipse(hx, hy, 7.5, 6.5, 'f')
    cv.ellipse(hx + 2, hy + 2, 4, 3, 'c')                              # pale face
    # crest tufts (up and back)
    for i, (ax, ay) in enumerate(((-4, -9), (-7, -7), (-1, -10))):
        cv.line(hx - 2 + i, hy - 5, hx + ax, hy + ay, 'b')
    # eye + angry brow
    ex, ey = hx + 3, hy - 1
    cv.rect(ex, ey, ex + 1, ey + 1, 'e'); cv.put(ex + 1, ey + 1, 'p')
    cv.line(ex - 2, ey - 2, ex + 3, ey - 1, 'b')
    # beak
    if pose == 'stuck':
        cv.line(hx + 4, hy + 2, hx + 6, G, 'k', w=2)                  # stabbed into the floor
        cv.line(hx + 3, hy + 3, hx + 4, G, 'K')
    elif pose == 'screech':
        cv.line(hx + 6, hy - 1, hx + 13, hy - 5, 'k', w=2)            # open: upper up, lower down
        cv.line(hx + 6, hy + 2, hx + 12, hy + 5, 'K', w=2)
        cv.put(hx + 13, hy - 5, 'K')
    else:
        cv.line(hx + 6, hy, hx + 12, hy + 2, 'k', w=2)
        cv.line(hx + 6, hy + 2, hx + 11, hy + 3, 'K')
        cv.put(hx + 12, hy + 3, 'K')
    if pose == 'spray':                                                # a few loose feathers ready to fly
        for fy in (cy - 14, cy - 8, cy - 2):
            cv.line(cx + 18, fy, cx + 23, fy, 'w')
    return cv.g


FRAMES = [bird('idle', 0), bird('idle', 1), bird('crouch'), bird('air'), bird('spray'), bird('screech'), bird('stuck'), bird('dash')]
DUR = [0.4, 0.4, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2]
TAGS = [('idle', 1, 2), ('crouch', 3, 3), ('air', 4, 4), ('spray', 5, 5), ('screech', 6, 6), ('stuck', 7, 7), ('dash', 8, 8)]

if __name__ == '__main__':
    name = 'NestMother'
    pal = {k: hexrgb(v) for k, v in PAL.items()}; pal['o'] = hexrgb(OUTLINE)
    merged = []
    for i, main in enumerate(FRAMES):
        ol = outline(main, W, H)
        for lname, L in (('Outline', ol), ('Main', main)):
            png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], W, H)
        merged.append(merge(ol, main))
    meta = {name: dict(w=W, h=H, frames=len(merged), dur=','.join(map(str, DUR)),
                       tags=','.join(f'{t}:{a}-{b}' for t, a, b in TAGS), pal=','.join([OUTLINE] + list(PAL.values())))}
    json.dump(meta, open('nm_meta.json', 'w'), indent=1)
    S, pad = 5, 8
    img = [[(60, 90, 60, 255)] * (len(merged) * (W * S + pad)) for _ in range(H * S)]
    for n, fr in enumerate(merged):
        for y in range(H):
            for x in range(W):
                if fr[y][x]:
                    for a in range(S):
                        for b in range(S): img[y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
    png('nm_preview.png', img, len(merged) * (W * S + pad), H * S)
    print('ok', name)
