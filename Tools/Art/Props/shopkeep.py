"""Firefly shopkeep (Nov 29): Shopkeep.png (body, lantern dim) and Shopkeep_Glow.png (only the lantern, bright; the game
fades it in: the shopkeep glows brighter as you spend shinies). Front view, ~1.8 x 2 tiles at 16 px/unit.
Run: python3 shopkeep.py <out dir>   (out dir = Assets/_Project/Art/Resources/Props)"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Enemies'))
from enemies import png, hexrgb, outline, merge
PAL = {'k': '#2a2838', 'K': '#46425c', 'r': '#c8492f', 'R': '#ec7a45', 'e': '#f3f0e0', 'p': '#191a22',
       'a': '#ffe37a', 'v': '#d8ecff', 'V': '#a9cbe8', 'h': '#8f9a48', 'H': '#b5c166', 'y': '#b07a3a', 'Y': '#d9a552'}
ALPHA = {'v': 150, 'V': 170}                       # see-through wings
GLOW = {'h': '#f6ff9a', 'H': '#ffffe6'}            # the lit lantern
F = [
"......a..............a......",
".......k............k.......",
"........k..........k........",
".........kkkkkkkkkk.........",
"........kKKkkkkkkKKk........",
".......kKeeekkkkeeeKk.......",
".......kKepekkkkepeKk.......",
".......kkeeekkkkeeekk.......",
"........kkkkkkkkkkkk........",
"......rrrrrrrrrrrrrrrr......",
".....rRRrrrrrkkrrrrrRRr.....",
".....rRrrrrrkkkkrrrrrRr.....",
"vv....rrrrrrrkkrrrrrrr....vv",
"vVv...kKkkkkkkkkkkkkKk...vVv",
"vVVv.kKKkkkkkkkkkkkkKKk.vVVv",
".vVVvkKkkkkkyYYykkkkkKkvVVv.",
"..vVvkKkkkkyYYYYykkkkKkvVv..",
"...vvkKkkkkyYyyYykkkkKkvv...",
".....kKkkkkkyyyykkkkkKk.....",
"......kkkkkkkkkkkkkkkk......",
"......hhhhhhhhhhhhhhhh......",
".....hHHHHHHHHHHHHHHHHh.....",
".....hHHHHHHHHHHHHHHHHh.....",
".....hhhhhhhhhhhhhhhhhh.....",
"......hHHHHHHHHHHHHHHh......",
"......hHHHHHHHHHHHHHHh......",
".......hhhhhhhhhhhhhh.......",
"........hHHHHHHHHHHh........",
".........hhhhhhhhhh.........",
"..........kk....kk..........",
".........k........k.........",
]
assert all(len(r) == len(F[0]) for r in F), [len(r) for r in F]

def build(glow_only=False):
    W, H = len(F[0]) + 2, len(F) + 2
    grid = [[None] * W for _ in range(H)]
    for y, r in enumerate(F):
        for x, c in enumerate(r):
            if c != '.': grid[y + 1][x + 1] = c
    if glow_only:
        return [[hexrgb(GLOW[c]) + (255,) if c in GLOW else (0, 0, 0, 0) for c in row] for row in grid], W, H
    ol = outline([[c if c and c not in 'vV' else None for c in row] for row in grid], W, H)  # no outline around the wings
    m = merge(ol, grid)
    pal = {k: hexrgb(v) for k, v in PAL.items()}; pal['o'] = hexrgb('#191a22')
    return [[pal[c] + (ALPHA.get(c, 255),) if c else (0, 0, 0, 0) for c in row] for row in m], W, H

out = sys.argv[1] if len(sys.argv) > 1 else '.'
px, W, H = build(); png(os.path.join(out, 'Shopkeep.png'), px, W, H)
px, W, H = build(True); png(os.path.join(out, 'Shopkeep_Glow.png'), px, W, H)
print('Shopkeep', W, 'x', H)
