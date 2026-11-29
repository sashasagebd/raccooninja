"""Canopy parallax background layers (seamless tiles, 16 px = 1 unit).

Run:  python3 Tools/Art/Backgrounds/canopy_background.py [out_dir]
Default out_dir is Assets/_Project/Art/Canopy/Backgrounds (relative to the repo root). Also writes
bg_preview.png (all layers composited, scrolled as the game would) next to this script's output.
Then in Unity: Raccooninja ▸ Build Canopy Background (creates the BiomeBackground asset and assigns it to Floor_1-3).

Layers, back to front (see Docs/GameDesign.md §7, "Layered backgrounds"):
  Sky       480x270  fixed to the screen: warm light from above, deeper teal below
  Far       256x256  parallax 0.1: hazy pale canopy clumps, distant trunks, sky gaps
  Mid       320x320  parallax 0.3: foliage clumps on crossing branches
  Shafts    256x512  parallax 0.45: soft diagonal sunbeams (translucent)
  Near      384x384  parallax 0.6: dark teal branches and hanging vines, mostly open
  Front     512x512  parallax 1.3: sparse near-black leaf silhouettes in front of gameplay
Atmospheric perspective: farther = lighter, hazier, lower contrast. The near layer leans teal so it never matches the
green gameplay walls; no red or bright yellow (reserved for hazards and telegraphs).
"""
import math, os, random, struct, sys, zlib

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))


def png(path, px, w, h):
    raw = b''.join(b'\0' + bytes(c for p in row for c in p) for row in px)
    def ch(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
                           + ch(b'IDAT', zlib.compress(raw, 9)) + ch(b'IEND', b''))


def rgb(h, a=255): return (int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16), a)


BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
def dither(x, y, t): return (BAYER[y % 4][x % 4] + 0.5) / 16 < t


class Tile:
    """A wrapping RGBA canvas: everything drawn off one edge comes back on the other, so the tile is seamless."""
    def __init__(s, w, h):
        s.w, s.h = w, h
        s.px = [[(0, 0, 0, 0)] * w for _ in range(h)]

    def put(s, x, y, c):
        s.px[int(y) % s.h][int(x) % s.w] = c

    def get(s, x, y): return s.px[int(y) % s.h][int(x) % s.w]

    def disc(s, cx, cy, r, tones, light=(-0.55, -0.8)):
        """Filled circle shaded from the light direction: tones = (highlight, body, shadow)."""
        hi, body, sh = tones
        for dy in range(-int(r) - 1, int(r) + 2):
            for dx in range(-int(r) - 1, int(r) + 2):
                d2 = dx * dx + dy * dy
                if d2 > r * r: continue
                k = (dx * light[0] + dy * light[1]) / max(r, 1)   # +1 = facing the light
                c = hi if k > 0.45 else (sh if k < -0.35 else body)
                s.put(cx + dx, cy + dy, c)

    def clump(s, rng, cx, cy, size, tones, n=None):
        """A leafy clump: overlapping shaded discs, big ones first so the scalloped edge reads as leaves."""
        n = n or int(6 + size * 0.9)
        parts = []
        for _ in range(n):
            a = rng.random() * math.tau
            d = rng.random() ** 0.7 * size
            parts.append((cx + math.cos(a) * d, cy + math.sin(a) * d * 0.65, rng.uniform(0.35, 0.6) * size * 0.75 + 2))
        parts.sort(key=lambda p: p[1])           # upper discs first; lower ones overlap them (light from above)
        for x, y, r in parts:
            s.disc(round(x), round(y), r, tones)
        for _ in range(int(size * size * 0.25)):  # leaf texture: little shadow ticks inside the clump
            x, y = cx + rng.uniform(-size, size), cy + rng.uniform(-size, size) * 0.7
            if s.get(x, y) == tones[1] and s.get(x + 1, y + 1) == tones[1]:
                s.put(x, y, tones[2]); s.put(x + 1, y + 1, tones[2])
        for _ in range(int(size * 1.2)):        # leaf glints along the lit side
            a = rng.uniform(math.pi * 1.05, math.pi * 1.95)
            x, y = cx + math.cos(a) * size * rng.uniform(0.3, 0.9), cy + math.sin(a) * size * 0.6 * rng.uniform(0.3, 0.9)
            if s.get(x, y)[3]: s.put(x, y, tones[0]); s.put(x + 1, y, tones[0])

    def branch(s, pts, w0, w1, tones):
        """A tapering limb along a polyline; 1 px lit top edge and shadowed underside."""
        hi, body, sh = tones
        total = sum(math.dist(pts[i], pts[i + 1]) for i in range(len(pts) - 1)) or 1
        done = 0
        for i in range(len(pts) - 1):
            (x0, y0), (x1, y1) = pts[i], pts[i + 1]
            L = math.dist(pts[i], pts[i + 1])
            for j in range(int(L * 2) + 1):
                t = j / max(L * 2, 1)
                x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
                w = w0 + (w1 - w0) * (done + L * t) / total
                hw = w / 2
                for dy in range(-int(hw) - 1, int(hw) + 2):
                    if abs(dy) > hw: continue
                    c = hi if dy < -hw + 1.2 else (sh if dy > hw - max(1.5, w * 0.35) else body)
                    s.put(round(x), round(y + dy), c)
            done += L

    def limb(s, rng, x, y, length, angle, w0, tones, twigs=2):
        """A diagonal limb (never horizontal, so it can't be mistaken for a platform) that tapers to a tip.
        Returns the tip and the points along it."""
        pts = [(x, y)]
        for i in range(1, 5):
            a = angle + rng.uniform(-0.12, 0.12)
            x, y = x + math.cos(a) * length / 4, y + math.sin(a) * length / 4
            pts.append((x, y))
        s.branch(pts, w0, 2, tones)
        for i in range(twigs):
            px_, py_ = pts[1 + i * 2 % 3]
            a = angle + rng.choice((-1, 1)) * rng.uniform(0.5, 0.9)
            s.branch([(px_, py_), (px_ + math.cos(a) * length * 0.25, py_ + math.sin(a) * length * 0.25)], max(2, w0 * 0.4), 1.5, tones)
        return pts

    def vine(s, rng, x, y, length, stem, leaf):
        for i in range(length):
            xx = x + round(math.sin(i * 0.13 + x) * 1.5)
            s.put(xx, y + i, stem)
            if i % 5 == 2:
                side = 1 if (i // 5) % 2 else -1
                s.put(xx + side, y + i, leaf); s.put(xx + side * 2, y + i - 1, leaf); s.put(xx + side, y + i - 1, leaf)

    def save(s, path): png(path, s.px, s.w, s.h)


# ------------------------------------------------------------------ palettes (back to front)
SKY = ['#eef0b8', '#d9e8a6', '#bcd99a', '#9cc48e', '#7fae86', '#65967a', '#51816f']
FAR = (rgb('#c2dca4'), rgb('#a6c996'), rgb('#90b88a'))        # leaves: highlight, body, shadow
FAR_TRUNK = (rgb('#a2bd94'), rgb('#8cab86'), rgb('#7d9c7c'))
MID = (rgb('#8cbc74'), rgb('#679a63'), rgb('#4f8058'))
MID_BARK = (rgb('#8a8a62'), rgb('#6e7150'), rgb('#575c44'))
NEAR = (rgb('#679a88'), rgb('#4f8274'), rgb('#3d6b62'))
NEAR_BARK = (rgb('#6a8278'), rgb('#557068'), rgb('#445c57'))
NEAR_VINE, NEAR_LEAF = rgb('#4a7068'), rgb('#679a88')
FRONT = (rgb('#1a2b20'), rgb('#101c15'), rgb('#0a130e'))
BEAM = '#fff4c2'


def sky():
    w, h = 480, 270
    px = []
    for y in range(h):
        f = (y / (h - 1)) * (len(SKY) - 1)
        i, t = int(f), f - int(f)
        row = []
        for x in range(w):
            c = SKY[min(i + (1 if dither(x, y, t) else 0), len(SKY) - 1)]
            row.append(rgb(c))
        px.append(row)
    # a soft glow of light up top (two dithered rings, brighter toward the middle)
    for y in range(0, 88):
        for x in range(w):
            d = math.hypot((x - w * 0.62) / 1.8, y + 12) / 88
            if d < 1 and dither(x, y, (1 - d) * 0.6): px[y][x] = rgb(SKY[0])
    return px, w, h


def far(rng):
    t = Tile(256, 256)
    for x in (34, 150, 211):                     # distant trunks of other trees: tall hazy columns
        wdt = rng.randint(9, 16)
        for y in range(256):
            wob = round(math.sin(y / 256 * math.tau * 2 + x) * 2)
            for dx in range(wdt):
                c = FAR_TRUNK[0] if dx < 2 else (FAR_TRUNK[2] if dx > wdt - 4 else FAR_TRUNK[1])
                t.put(x + wob + dx, y, c)
    for _ in range(16):                          # canopy masses, leaving sky gaps between
        t.clump(rng, rng.randrange(256), rng.randrange(256), rng.uniform(14, 26), FAR)
    return t


def mid(rng):
    t = Tile(320, 320)
    for k in range(4):                           # diagonal limbs that end in foliage
        side = 1 if k % 2 else -1
        ang = math.pi / 2 + side * rng.uniform(0.6, 1.0)   # 35-55 degrees off vertical, downward
        pts = t.limb(rng, k * 80 + rng.randint(0, 40), rng.randrange(320), rng.uniform(120, 180), ang - math.pi, 7, MID_BARK)
        tx, ty = pts[-1]
        t.clump(rng, tx, ty, rng.uniform(12, 18), MID)
    for _ in range(9):
        t.clump(rng, rng.randrange(320), rng.randrange(320), rng.uniform(10, 18), MID)
    return t


def shafts():
    w, h = 256, 512                              # slope 0.5 * h = w, so beams wrap seamlessly top to bottom
    px = [[(0, 0, 0, 0)] * w for _ in range(h)]
    beams = [(20, 26, 90), (96, 14, 70), (150, 34, 80), (214, 10, 60)]   # (x, width, peak alpha)
    br = rgb(BEAM)[:3]
    for y in range(h):
        fade = 0.55 + 0.45 * math.sin(y / h * math.tau * 2)                  # beams brighten and fade along their length
        for x in range(w):
            u = (x - y * 0.5) % w
            for bx, bw, a in beams:
                d = (u - bx) % w
                if d < bw:
                    edge = min(d, bw - 1 - d) / (bw / 2)                     # 0 at the edges, 1 in the middle
                    alpha = a * fade * min(1, edge * 1.8)
                    if alpha > 4 and dither(x, y, min(1, alpha / a + 0.25)):
                        px[y][x] = br + (int(alpha),)
    return px, w, h


def near(rng):
    t = Tile(384, 384)
    for x0, y0, ang in ((20, 40, -0.75), (230, 230, -2.35)):   # two steep limbs reaching up into the tile
        pts = t.limb(rng, x0, y0 + 160, 230, ang, 12, NEAR_BARK, twigs=3)
        for x, y in pts[1:-1]:
            if rng.random() < 0.7:
                t.vine(rng, x + rng.randint(-6, 6), y + 4, rng.randint(30, 80), NEAR_VINE, NEAR_LEAF)
        tx, ty = pts[-1]
        t.clump(rng, tx, ty, rng.uniform(14, 18), NEAR)
        t.clump(rng, *pts[2], rng.uniform(9, 12), NEAR)
    return t


def front(rng):
    t = Tile(512, 512)                          # sparse: three small clumps per 32x32-unit tile
    t.branch([(-20, 40), (30, 55), (70, 62)], 6, 2, FRONT)   # a twig poking in, ending in a small clump
    t.clump(rng, 72, 62, 10, FRONT)
    t.clump(rng, 330, 380, 9, FRONT)
    t.clump(rng, 420, 200, 7, FRONT)
    # (no hanging vines in front: vertical dark lines read as climbable ropes)
    return t


def composite(layers, out, w=480 * 2, h=270 * 2):
    """Preview: the sky stretched plus each layer tiled, as the game shows it (2x pixels)."""
    W, H = 480, 270
    img = [[(0, 0, 0)] * W for _ in range(H)]
    for name, (px, lw, lh), ox, oy in layers:
        for y in range(H):
            for x in range(W):
                c = px[(y + oy) % lh][(x + ox) % lw]
                a = c[3] / 255
                if a: img[y][x] = tuple(round(img[y][x][i] * (1 - a) + c[i] * a) for i in range(3))
    png(out, [[img[y // 2][x // 2] + (255,) for x in range(w)] for y in range(h)], w, h)


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'Assets/_Project/Art/Canopy/Backgrounds')
    os.makedirs(out, exist_ok=True)
    rng = random.Random(1907)
    built = {
        'Sky': sky(),
        'Far': (lambda t: (t.px, t.w, t.h))(far(rng)),
        'Mid': (lambda t: (t.px, t.w, t.h))(mid(rng)),
        'Shafts': shafts(),
        'Near': (lambda t: (t.px, t.w, t.h))(near(rng)),
        'Front': (lambda t: (t.px, t.w, t.h))(front(rng)),
    }
    for name, (px, w, h) in built.items():
        png(os.path.join(out, f'CanopyBG_{name}.png'), px, w, h)
    order = [('Sky', 0, 0), ('Far', 30, 40), ('Mid', 90, 120), ('Shafts', 0, 30), ('Near', 140, 20), ('Front', 0, 0)]
    composite([(n, built[n], ox, oy) for n, ox, oy in order], os.path.join(sys.argv[2] if len(sys.argv) > 2 else out, 'bg_preview.png'))
    print('ok', out)
