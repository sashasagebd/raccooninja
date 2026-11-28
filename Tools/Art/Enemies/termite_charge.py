import json
from enemies import *

def blit(dst, rows, ox, oy):
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c in '. ': continue
            X, Y = ox + x, oy + y
            if 0 <= Y < len(dst) and 0 <= X < len(dst[0]): dst[Y][X] = c

W0 = 24
HEAD = TERMITE[0:7]
BODY = TERMITE[8:14]
LEGS_A = ["........m..m..........", ".......mm..mm.........", "......mmm..mmm........"]
LEGS_B = [".......m....m.........", "......mm....mm........", ".....mmm....mmm......."]  # stride

def charge_pose(legs, head):
    g = [['.'] * W0 for _ in range(17)]
    # body hunches down 1 and back 2, head drops 5 and pushes forward 4: head-first battering ram
    blit(g, BODY, -2, 8)
    blit(g, legs, -2, 14)
    blit(g, head, 4, 5)
    return [''.join(r) for r in g]

HEAD_B = list(HEAD); HEAD_B[3] = "......AaaaawaaAjmm...."; HEAD_B[5] = "......AaaaaaaaAjmm...."
c0 = charge_pose(LEGS_A, HEAD)
c1 = charge_pose(LEGS_B, HEAD_B)
for r in c0: print(r)
print()
for r in c1: print(r)

name = 'TermiteSoldier'
e = ENEMIES[name]
frames = e['frames'] + [c0, c1]
Wc, Hc = e['size']
pal = {k: hexrgb(v) for k, v in e['pal'].items()}; pal['o'] = hexrgb(OUTLINE)
prev = []
for i, rows in enumerate(frames):
    main = place(Wc, Hc, rows, dx=1 if i >= 2 else 0)
    ol = outline(main, Wc, Hc)
    for lname, L in (('Outline', ol), ('Main', main)):
        png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], Wc, Hc)
    prev.append(merge(ol, main))
S = 8
pw = (Wc * S + 8) * len(prev)
img = [[(60, 90, 60, 255)] * pw for _ in range(Hc * S)]
for n, fr in enumerate(prev):
    for y in range(Hc):
        for x in range(Wc):
            if fr[y][x]:
                for a in range(S):
                    for b in range(S): img[y * S + a][n * (Wc * S + 8) + x * S + b] = pal[fr[y][x]] + (255,)
png('termite_charge_preview.png', img, pw, Hc * S)
json.dump(dict(w=Wc, h=Hc, frames=4, dur=[0.3, 0.3, 0.08, 0.08]), open('termite_meta.json', 'w'))
