import sys
from anim import *
names = sys.argv[1].split(',')
S = 7; pad = 8
sel = [(n, fr) for n, fr, _ in ANIMS if n in names]
cols = max(len(fr) for _, fr in sel)
# crop rows 14..47, cols 0..47
y0 = 12
pw = cols * (W * S + pad); ph = len(sel) * ((H - y0) * S + pad)
img = [[(60, 90, 60, 255)] * pw for _ in range(ph)]
for r, (n, fr) in enumerate(sel):
    for c, (L, _) in enumerate(fr):
        m = merged(L)
        for y in range(y0, H):
            for x in range(W):
                ch = m[y][x]
                if not ch: continue
                for a in range(S):
                    for b in range(S): img[r * ((H - y0) * S + pad) + (y - y0) * S + a][c * (W * S + pad) + x * S + b] = PAL[ch] + (255,)
png('zoom.png', img, pw, ph)
