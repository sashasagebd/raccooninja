"""Hot-spring bath prop: Bath.png (steaming) and Bath_Spent.png (cooled, darker water)."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Enemies'))
from enemies import png, hexrgb, outline, merge
PAL = {'s': '#8a8f9c', 'S': '#5d616d', 'k': '#3d404a', 'w': '#5fb8d8', 'W': '#3f8fb5', 'h': '#bfeaf5', 'm': '#4e8a35', 'M': '#7cc254'}
B = [
"..M.....................................m.....",
".mMm..................................mMMm....",
"SSsssS..............................SSsssSS...",
"SsssssSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSsssssssS..",
"SssssshhwwwwwhhwwwwwwwwwhhwwwwwwwhhwwwsssssS..",
"SsssssWwwwwwwwwwwwwhhwwwwwwwwwwwwwwwwWsssssS..",
"SSsssSWWwwwwwwwwwwwwwwwwwwwwhhwwwwwwWWSsssSS..",
".SSSSSSWWWWwwwwwwwwwwwwwwwwwwwwwWWWWWSSSSSS...",
"..SkkSSSSWWWWWWWWWWWWWWWWWWWWWWWWSSSSSkkS.....",
"...SkkkkSSSSSSSSSSSSSSSSSSSSSSSSSSSkkkkS......",
"....SSSkkkkkkkkkkkkkkkkkkkkkkkkkkkkkSSS.......",
]
def build(spent):
    W, H = 48, 14
    g = [[None] * W for _ in range(H)]
    y0 = H - 1 - len(B)
    for y, r in enumerate(B):
        for x, c in enumerate(r):
            if c != '.': g[y0 + y][x + 1] = c
    m = merge(outline(g, W, H), g)
    pal = {k: hexrgb(v) for k, v in PAL.items()}; pal['o'] = hexrgb('#191a22')
    if spent: pal['w'] = hexrgb('#3d6f82'); pal['W'] = hexrgb('#2d5466'); pal['h'] = hexrgb('#5f8f9c')
    return [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in m], W, H
out = sys.argv[1]
for name, spent in (('Bath', False), ('Bath_Spent', True)):
    px, W, H = build(spent); png(os.path.join(out, name + '.png'), px, W, H)
if len(sys.argv) > 2:
    S = 8; big = [[(60, 90, 60, 255)] * (W * S) for _ in range(2 * H * S + 8)]
    for k, spent in enumerate((False, True)):
        px, _, _ = build(spent)
        for y in range(H):
            for x in range(W):
                if px[y][x][3]:
                    for a in range(S):
                        for b in range(S): big[k * (H * S + 8) + y * S + a][x * S + b] = px[y][x]
    png(sys.argv[2], big, W * S, 2 * H * S + 8)
