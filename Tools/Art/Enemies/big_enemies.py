"""Quill Brute (porcupine tank, 2x the raccoon's height) and Weaver Spider (raccoon height, 2x as long).
Drawn with shapes instead of text rows because they're bigger than the 32x32 enemies.
Run from a scratch folder: python3 <path>/big_enemies.py  -> layer PNGs, big_meta.json, big_preview.png
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE


class Canvas:
    def __init__(s, w, h): s.w, s.h, s.g = w, h, [[None] * w for _ in range(h)]
    def put(s, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < s.w and 0 <= y < s.h: s.g[y][x] = c
    def ellipse(s, cx, cy, rx, ry, c):
        for y in range(s.h):
            for x in range(s.w):
                if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1: s.g[y][x] = c
    def rect(s, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.put(x, y, c)
    def line(s, x0, y0, x1, y1, c, w=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
        for i in range(n + 1):
            t = i / n; x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            s.put(x, y, c)
            if w > 1: s.put(x + 1, y, c); s.put(x, y + 1, c)
    def poly(s, pts, c, w=1):
        for a, b in zip(pts, pts[1:]): s.line(*a, *b, c, w)
    def flip_v(s, bottom):
        """Upside down (on its back), keeping the lowest pixel on row `bottom`."""
        rows = [r for r in s.g if any(r)]
        top = bottom - len(rows) + 1
        s.g = [[None] * s.w for _ in range(s.h)]
        for i, r in enumerate(reversed(rows)): s.g[top + i] = list(r)


# ====================================================================== QUILL BRUTE (48x48, faces right)
QB = dict(b='#3e2c22', f='#5e4331', F='#7a5a42', q='#d8c9a8', Q='#9c8a6c', t='#241a14',
          m='#8c6c52', n='#160f0c', w='#f3f3f3', k='#121214', c='#e8dcc0')

def brute(pose='idle', phase=0):
    cv = Canvas(48, 48)
    G = 46                                   # ground row (outline goes on 47)
    head_dy = {'idle': 0, 'windup': 4, 'charge': 5, 'bristle': -1}[pose]
    lean = {'idle': 0, 'windup': -2, 'charge': 2, 'bristle': 0}[pose]
    bob = phase if pose == 'idle' else 0
    cx, cy = 21 + lean, 29 + bob             # body center
    # ---- quills behind the body (radiating from the back, longer when bristling)
    qlen = 15 if pose == 'bristle' else 9
    for i in range(15):
        a = math.radians(95 + i * 9.5 + (3 if phase else 0))          # up-left fan over the back
        r0x, r0y = 13, 11
        x0, y0 = cx + math.cos(a) * r0x * 0.8, cy - math.sin(a) * r0y * 0.8
        L = qlen + (2 if i % 2 else 0)
        x1, y1 = cx + math.cos(a) * (r0x + L), cy - math.sin(a) * (r0y + L)
        cv.line(x0, y0, x1, y1, 'Q' if i % 3 == 0 else 'q')
        cv.put(x1, y1, 't')
    # ---- legs (behind the body), stride for the charge
    stride = (3 if phase else -3) if pose == 'charge' else 0
    for lx, s in ((cx - 7, -stride), (cx + 6, stride)):
        cv.rect(lx + s - 2, G - 6, lx + s + 2, G, 'b')
        cv.rect(lx + s - 2, G, lx + s + 3, G, 'c')           # claws
    if pose == 'windup':                                       # front paw raised, scraping
        cv.rect(cx + 8, G - 8, cx + 11, G - 3, 'b'); cv.rect(cx + 10, G - 3, cx + 12, G - 3, 'c')
    # ---- body: big hunched oval with a lighter belly
    cv.ellipse(cx, cy, 15, 13.5, 'f')
    cv.ellipse(cx + 3, cy + 4, 10, 8, 'F')
    cv.ellipse(cx - 4, cy - 5, 8, 5, 'b')                      # darker back where the quills root
    for i in range(6):                                         # short quills over the top of the body
        a = math.radians(70 + i * 20)
        x0, y0 = cx + math.cos(a) * 9, cy - math.sin(a) * 9
        cv.line(x0, y0, cx + math.cos(a) * 14, cy - math.sin(a) * 13, 'q')
    # ---- head: low, in front, with a blunt snout
    hx, hy = cx + 14, cy + 2 + head_dy
    cv.ellipse(hx, hy, 6.5, 5.5, 'm')
    cv.ellipse(hx + 5, hy + 2, 3, 2.5, 'm')                    # snout
    cv.rect(hx + 7, hy + 1, hx + 8, hy + 2, 'n')               # nose
    cv.rect(hx + 1, hy - 2, hx + 2, hy - 1, 'w'); cv.put(hx + 2, hy - 1, 'k')
    if pose in ('windup', 'charge'): cv.line(hx - 1, hy - 4, hx + 3, hy - 3, 'n')   # angry brow
    cv.line(hx - 3, hy - 5, hx - 1, hy - 7, 'b')               # ear
    return cv.g


# ====================================================================== WEAVER SPIDER (48x32, faces right)
WS = dict(a='#3b3346', A='#2a2433', l='#4f4560', m='#a58fc0', e='#e84a4a', w='#f3f3f3', j='#1c1822', s='#d8d2e6')

def spider(pose='idle', phase=0):
    cv = Canvas(48, 32)
    G = 30
    low = {'idle': 0, 'windup': 4, 'leap': -2, 'shoot': 1, 'stunned': 0}[pose]
    by = 19 + low + (phase if pose == 'idle' else 0)            # body center row
    ax, cx = 16, 30                                            # abdomen / head centers
    # ---- legs: 4 per side, hip -> knee (arched above the body) -> foot. Far side first (darker, behind).
    hips = [cx - 4, cx - 2, cx, cx + 2]
    for side in (1, 0):
        col = 'j' if side else 'A'
        for i, hx in enumerate(hips):
            front = i >= 2
            spread = [-20, -11, 9, 17][i] + (2 if side else 0) * (1 if front else -1) - (3 if side else 0)
            if pose == 'leap':                                 # front legs reach forward, back legs trail
                knee = (hx + spread * 0.45, by - 5 + (0 if front else 2))
                foot = (hx + spread * 0.9 + (7 if front else -5), by - (3 if front else -4))
            else:
                kneeup = 6 + low // 2 + ((i + phase + side) % 2)
                knee = (hx + spread * 0.45, by - kneeup)
                foot = (hx + spread, G)
            cv.poly([(hx, by), knee, foot], col)
    # ---- abdomen (big, at the back) and head/thorax (front)
    tilt = -3 if pose == 'shoot' else 0
    cv.ellipse(ax, by - 1 + tilt, 9, 5.5, 'a')
    cv.ellipse(ax - 1, by - 3 + tilt, 6, 2, 'l')
    for i in range(2):                                         # chevron markings
        mx = ax - 4 + i * 5
        cv.line(mx, by - 2 + tilt, mx + 2, by + tilt, 'm'); cv.line(mx + 2, by + tilt, mx + 4, by - 2 + tilt, 'm')
    if pose == 'shoot': cv.line(ax - 9, by - 4 + tilt, ax - 12, by - 7 + tilt, 's')     # web thread
    cv.ellipse(cx, by, 5, 3.5, 'a')
    cv.ellipse(cx, by - 2, 3, 1.2, 'l')
    for ex, ey, c in ((cx + 3, by - 2, 'e'), (cx + 1, by - 3, 'e'), (cx + 4, by - 1, 'e'), (cx + 2, by - 2, 'w')):
        cv.put(ex, ey, c)
    cv.put(cx + 5, by + 2, 'w'); cv.put(cx + 4, by + 3, 'w')   # fangs
    if pose == 'stunned': cv.flip_v(G)
    return cv.g


BUILD = {
    'QuillBrute': dict(size=(48, 48), pal=QB, frames=[
        brute('idle', 0), brute('idle', 1), brute('windup'), brute('charge', 0), brute('charge', 1), brute('bristle')],
        dur=[0.45, 0.45, 0.2, 0.09, 0.09, 0.2], tags=[('idle', 1, 2), ('windup', 3, 3), ('charge', 4, 5), ('bristle', 6, 6)]),
    'WeaverSpider': dict(size=(48, 32), pal=WS, frames=[
        spider('idle', 0), spider('idle', 1), spider('windup'), spider('leap'), spider('shoot'), spider('stunned')],
        dur=[0.25, 0.25, 0.2, 0.2, 0.2, 0.2], tags=[('idle', 1, 2), ('windup', 3, 3), ('leap', 4, 4), ('shoot', 5, 5), ('stunned', 6, 6)]),
}

if __name__ == '__main__':
    meta, prev = {}, []
    for name, e in BUILD.items():
        W, H = e['size']
        pal = {k: hexrgb(v) for k, v in e['pal'].items()}; pal['o'] = hexrgb(OUTLINE)
        merged = []
        for i, main in enumerate(e['frames']):
            ol = outline(main, W, H)
            for lname, L in (('Outline', ol), ('Main', main)):
                png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], W, H)
            merged.append(merge(ol, main))
        meta[name] = dict(w=W, h=H, frames=len(merged), dur=','.join(map(str, e['dur'])),
                          tags=','.join(f'{t}:{a}-{b}' for t, a, b in e['tags']),
                          pal=','.join([OUTLINE] + list(e['pal'].values())))
        prev.append((merged, pal, W, H))
    json.dump(meta, open('big_meta.json', 'w'), indent=1)
    S, pad = 6, 8
    pw = max(len(f) * (W * S + pad) for f, _, W, _ in prev); ph = sum(H * S + pad for *_, H in prev)
    img = [[(60, 90, 60, 255)] * pw for _ in range(ph)]
    oy = 0
    for frames, pal, W, H in prev:
        for n, fr in enumerate(frames):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[oy + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
        oy += H * S + pad
    png('big_preview.png', img, pw, ph)
    print('ok', list(meta))
