import sys
import os; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Enemies'))
from enemies import png, hexrgb, outline, merge
PAL = {'L':'#4e8a35','l':'#7cc254','w':'#8a5a32','W':'#6b4426','d':'#4a2d17','m':'#2a1a10','e':'#ffd25a','E':'#fff3b0',
       'r':'#b4b9c9','R':'#6d7285','s':'#6f7380','S':'#4f535f','o':'#191a22'}
T = [
"......l....l......",
".....lLl..lLl.....",
"...lLLlLllLlLLl...",
"..lLLLLLLLLLLLLl..",
"...WW........WW...",
"..WwwW......WwwW..",
"..WwwwWWWWWWwwwW..",
"..WwwwwwwwwwwwwW..",
".Wwwwwwwwwwwwwwww.",
".WwmmmmwwwwmmmmwW.",
".WmmEemmwwmmeEmmW.",
".WmmeemmwwmmeemmW.",
".WwmmmmwwwwmmmmwW.",
".WwwwwwwddwwwwwwW.",
"..WwwwwwddwwwwwW..",
"..WwwwwwwwwwwwwW..",
"...WwwddddddwwW...",
"....WwwwwwwwwW....",
"....WRRRRRRRRW....",
"....WrrrrrrrrW....",
"....WwwwwwwwwW....",
"....WwwdwwdwwW....",
"....WRRRRRRRRW....",
"....WrrrrrrrrW....",
"....WwwwwwwwwW....",
"....WwdwwwwdwW....",
"....WRRRRRRRRW....",
"....WrrrrrrrrW....",
"....WwwwwwwwwW....",
"....WwwwdwwwwW....",
"...SSSSSSSSSSSS...",
"..SssssssssssssS..",
".SssssssssssssssS.",
]
def build(rows, dim=False):
    W, H = 20, 36
    grid = [[None]*W for _ in range(H)]
    y0 = H - 1 - len(rows); x0 = (W - len(rows[0])) // 2
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != '.': grid[y0+y][x0+x] = c
    ol = outline(grid, W, H)
    m = merge(ol, grid)
    pal = {k: hexrgb(v) for k, v in PAL.items()}
    if dim:  # spent: eyes go dark
        pal['e'] = hexrgb('#3a2a1a'); pal['E'] = hexrgb('#4a3a2a')
    return [[pal[c] + (255,) if c else (0,0,0,0) for c in row] for row in m], W, H
out = sys.argv[1]
px, W, H = build(T); png(out + '/ItemTotem.png', px, W, H)
px, W, H = build(T, dim=True); png(out + '/ItemTotem_Spent.png', px, W, H)
# preview
S = 8; big = [[(60,90,60,255)]*(W*S*2+16) for _ in range(H*S)]
for k, d in enumerate((False, True)):
    px, _, _ = build(T, d)
    for y in range(H):
        for x in range(W):
            if px[y][x][3]:
                for a in range(S):
                    for b in range(S): big[y*S+a][k*(W*S+16)+x*S+b] = px[y][x]
png('preview.png', big, W*S*2+16, H*S)
