"""Trunk and Roots parallax background layers (placeholders, seamless tiles, 16 px = 1 unit), same layer set as the
Canopy's (canopy_background.py, whose drawing helpers this reuses).

Run:  python3 Tools/Art/Backgrounds/deep_backgrounds.py [preview_dir]
Writes Assets/_Project/Art/Trunk/Backgrounds/TrunkBG_*.png and Assets/_Project/Art/Roots/Backgrounds/RootsBG_*.png,
plus trunk_preview.png and roots_preview.png (in preview_dir, default: the current folder).
Then in Unity: Raccooninja ▸ Build Trunk + Roots Backgrounds (makes the BiomeBackground assets and sets them on the
Trunk floors, the Termite Queen's floor, the Roots floors and Old Brock's floor).

Layers, back to front (same names and parallax as the Canopy):
  Sky     480x270  fixed to the screen. Trunk: warm amber light falling down the hollow from above, dark wood below.
                   Roots: deep indigo fading to near-black.
  Far     256x256  0.1: Trunk: the hollow's far wall (hazy wood grain, knots, bore holes, a crack of light). Roots: curtains of hazy roots and
                   faint glowing specks.
  Mid     320x320  0.3: Trunk: sinewy wood strands, termite gallery holes, old sap runs. Roots: tangled roots around
                   buried human junk (bottle, tin can, gear, teacup).
  Shafts  256x512  0.45, drifts: Trunk: dust motes in thin light from cracks. Roots: glowing spores (cyan and violet).
  Near    384x384  0.6: Trunk: dark diagonal fibres with glowing bracket fungus. Roots: thick dark roots with glowing caps.
  Front   512x512  1.3: sparse near-black splinters (Trunk) / root tips (Roots) in front of gameplay.
Rules kept from the Canopy: farther = lighter and hazier; no horizontal shapes (read as platforms) or long vertical
dark lines (read as ropes) on the near layers; no red or bright yellow (hazards and telegraphs).
"""
import math, os, random, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from canopy_background import Tile, png, rgb, dither, composite, ROOT


# ------------------------------------------------------------------ shared helpers

def blend(t, x, y, c, a):
    """Alpha-blend colour c (rgb) at alpha a (0-255) onto whatever is there."""
    old = t.get(x, y)
    if old[3] == 0:
        t.put(x, y, c[:3] + (int(a),))
        return
    k = a / 255
    oa = old[3]
    t.put(x, y, tuple(round(old[i] * (1 - k) + c[i] * k) for i in range(3)) + (max(oa, int(a)),))


def glow(t, cx, cy, r, core, halo, strength=1.0):
    """A soft dithered glow: solid core pixel(s), then a halo fading out to radius r."""
    for dy in range(-int(r) - 1, int(r) + 2):
        for dx in range(-int(r) - 1, int(r) + 2):
            d = math.hypot(dx, dy) / max(r, 0.01)
            if d > 1: continue
            if d < 0.3: t.put(cx + dx, cy + dy, core)
            elif dither(int(cx + dx), int(cy + dy), (1 - d) * strength):
                blend(t, cx + dx, cy + dy, halo, 90 + 120 * (1 - d))


def wiggle(rng, x, y, angle, length, amp, steps=10, freq=None):
    """Points along a gently wavy line (roots, fibres)."""
    freq = freq or rng.uniform(1.2, 2.4)
    ph = rng.random() * math.tau
    nx, ny = -math.sin(angle), math.cos(angle)
    pts = []
    for i in range(steps + 1):
        f = i / steps
        w = math.sin(ph + f * math.tau * freq) * amp
        pts.append((x + math.cos(angle) * length * f + nx * w, y + math.sin(angle) * length * f + ny * w))
    return pts


def hole(t, cx, cy, rx, ry, inside, rim_lit, rim_dark):
    """A bore hole / tunnel mouth: dark inside, shadowed upper lip, lit lower rim (light from above)."""
    for dy in range(-int(ry) - 2, int(ry) + 3):
        for dx in range(-int(rx) - 2, int(rx) + 3):
            e = (dx / rx) ** 2 + (dy / ry) ** 2
            e2 = (dx / (rx + 1.5)) ** 2 + (dy / (ry + 1.5)) ** 2
            if e <= 1: t.put(cx + dx, cy + dy, inside)
            elif e2 <= 1: t.put(cx + dx, cy + dy, rim_lit if dy > 0 else rim_dark)


def gradient(stops, glow_at=None, glow_col=None, glow_r=90, glow_amt=0.6):
    w, h = 480, 270
    px = []
    for y in range(h):
        f = (y / (h - 1)) * (len(stops) - 1)
        i, tt = int(f), f - int(f)
        px.append([rgb(stops[min(i + (1 if dither(x, y, tt) else 0), len(stops) - 1)]) for x in range(w)])
    if glow_at:
        gx, gy = glow_at
        for y in range(h):
            for x in range(w):
                d = math.hypot((x - gx) / 1.8, y - gy) / glow_r
                if d < 1 and dither(x, y, (1 - d) * glow_amt): px[y][x] = rgb(glow_col)
    return px, w, h


def motes(rng, colors, n, sizes=(0.6, 1.6)):
    """A transparent 256x512 tile of drifting specks (each with a faint halo)."""
    t = Tile(256, 512)
    for _ in range(n):
        core, halo = rng.choice(colors)
        r = rng.uniform(*sizes)
        x, y = rng.randrange(256), rng.randrange(512)
        if r < 1: t.put(x, y, core)
        else: glow(t, x, y, r * 2, core, halo[:3], 0.8)
    return t


def as_px(t): return (t.px, t.w, t.h)


# ================================================================== TRUNK

T_SKY = ['#d4a05c', '#b47c3f', '#8f5d2d', '#6c4421', '#503118', '#3a2311', '#2a190c']
T_FAR = (rgb('#8e7052'), rgb('#7c6045'), rgb('#6b523b'))
T_FAR_HOLE = rgb('#4a3424')
T_MID = (rgb('#8a5c33'), rgb('#6e4728'), rgb('#55351d'))
T_MID_HOLE, T_SAP = rgb('#2b1a0d'), (rgb('#b9864a'), rgb('#9c6c38'), rgb('#7d5329'))
T_NEAR = (rgb('#55371f'), rgb('#432a17'), rgb('#311e10'))
T_FUNGUS = (rgb('#cfe6b4'), rgb('#9ec88f'), rgb('#6f9c6c'))
T_FRONT = (rgb('#1a100a'), rgb('#110a06'), rgb('#090503'))


def trunk_far(rng):
    """The hollow's far wall: solid wood with wavy vertical grain, knots and bore holes, split by one wavy crack that
    lets the warm light behind show through."""
    t = Tile(256, 256)
    hi, body, sh = T_FAR
    cols = [rng.random() for _ in range(256)]
    for y in range(256):
        crack = 128 + math.sin(y / 256 * math.tau) * 18 + math.sin(y / 256 * math.tau * 3 + 1) * 6
        for x in range(256):
            if abs(x - crack) < 9 + math.sin(y / 256 * math.tau * 2) * 4: continue        # the crack (sky shows through)
            g = cols[int(x + math.sin(y / 256 * math.tau + x * 0.05) * 3) % 256]           # wavy grain
            c = sh if g < 0.18 else hi if g > 0.86 else body
            if abs(x - crack) < 12 + math.sin(y / 256 * math.tau * 2) * 4: c = sh          # shaded crack edge
            t.put(x, y, c)
    for _ in range(4):                                           # knots: rings in the grain
        kx, ky = rng.randrange(256), rng.randrange(256)
        for r in (6, 4, 2):
            for a in range(0, 360, 6):
                t.put(kx + math.cos(math.radians(a)) * r * 0.7, ky + math.sin(math.radians(a)) * r, sh if r != 4 else hi)
    for _ in range(6):                                           # distant bore holes
        hole(t, rng.randrange(256), rng.randrange(256), rng.uniform(4, 8), rng.uniform(5, 9), T_FAR_HOLE, hi, sh)
    return t


def trunk_mid(rng):
    t = Tile(320, 320)
    for k in range(5):                                           # sinewy strands, steep and slightly diagonal
        ang = math.pi / 2 + rng.choice((-1, 1)) * rng.uniform(0.15, 0.4)
        pts = wiggle(rng, k * 64 + rng.randint(0, 30), rng.randrange(320), ang, rng.uniform(160, 240), rng.uniform(4, 9))
        t.branch(pts, rng.uniform(9, 14), 4, T_MID)
    for _ in range(7):                                           # termite galleries: clusters of small holes
        cx, cy = rng.randrange(320), rng.randrange(320)
        for _ in range(rng.randint(2, 4)):
            hole(t, cx + rng.randint(-12, 12), cy + rng.randint(-12, 12), rng.uniform(2.5, 5), rng.uniform(3, 6),
                 T_MID_HOLE, T_MID[0], T_MID[2])
    for _ in range(4):                                           # old dried sap runs (muted, not hazard amber)
        x, y = rng.randrange(320), rng.randrange(320)
        t.disc(x, y, rng.uniform(3, 5), T_SAP)
        for i in range(rng.randint(8, 20)):
            t.put(x + round(math.sin(i * 0.4) * 0.8), y + 4 + i, T_SAP[1])
        t.disc(x, y + 24, 1.8, T_SAP)
    return t


def trunk_near(rng):
    t = Tile(384, 384)
    for x0, y0, ang in ((30, 380, -1.15), (250, 360, -1.95), (150, 120, -1.3)):   # steep diagonal fibres
        pts = wiggle(rng, x0, y0, ang, 260, 6, 12)
        t.branch(pts, 16, 5, T_NEAR)
        for i in (3, 6, 9):                                      # bracket fungus on the fibre
            x, y = pts[i]
            for j in range(rng.randint(2, 3)):
                fx, fy = x + rng.choice((-1, 1)) * rng.randint(5, 9), y + j * 7 - 6
                for dx in range(-5, 6):                          # a flat half-disc shelf (short: not a platform)
                    for dy in range(0, 4):
                        if (dx / 5.5) ** 2 + (dy / 3.5) ** 2 <= 1:
                            t.put(fx + dx, fy + dy, T_FUNGUS[0] if dy == 0 else T_FUNGUS[1] if dy < 2 else T_FUNGUS[2])
                for gx in (-3, 0, 3): glow(t, fx + gx, fy + 1, 4, T_FUNGUS[0], T_FUNGUS[0][:3], 0.5)
    return t


def trunk_front(rng):
    t = Tile(512, 512)
    for (x, y, ang, L) in ((-10, 120, -0.9, 110), (300, 470, -2.2, 90), (420, 60, -1.0, 70)):
        t.branch(wiggle(rng, x, y, ang, L, 3, 6), 9, 2, T_FRONT)  # splinters poking in
    return t


def trunk():
    rng = random.Random(4242)
    return {
        'Sky': gradient(T_SKY, glow_at=(300, -20), glow_col=T_SKY[0], glow_r=110, glow_amt=0.55),
        'Far': as_px(trunk_far(rng)),
        'Mid': as_px(trunk_mid(rng)),
        'Shafts': as_px(motes(rng, [(rgb('#f2d9a8', 230), rgb('#e8c890')), (rgb('#d8c4a0', 200), rgb('#c8b088'))], 70)),
        'Near': as_px(trunk_near(rng)),
        'Front': as_px(trunk_front(rng)),
    }


# ================================================================== ROOTS

R_SKY = ['#3b3668', '#302b57', '#252146', '#1c1937', '#15132a', '#0f0d1f', '#0a0916']
R_FAR = (rgb('#4f4a86'), rgb('#433e75'), rgb('#38345f'))
R_MID = (rgb('#5a4872'), rgb('#46385c'), rgb('#342a47'))
R_NEAR = (rgb('#2f2442'), rgb('#241c34'), rgb('#191326'))
R_FRONT = (rgb('#0d0a14'), rgb('#08060d'), rgb('#040307'))
R_GLOW = [(rgb('#9eeaff'), rgb('#6fc8f0')), (rgb('#d2b0ff'), rgb('#a884e8'))]
R_CAP = (rgb('#a6f4f4'), rgb('#62d4dc'), rgb('#3a9cae'))
R_STEM = rgb('#9fa6c8')
JUNK = dict(glass=(rgb('#6aa0a0'), rgb('#4b7c80'), rgb('#3a6066')), tin=(rgb('#8a90a8'), rgb('#6a7088'), rgb('#50556b')),
            rust=(rgb('#8a6a5a'), rgb('#6c5246'), rgb('#523e36')), china=(rgb('#c8c4d8'), rgb('#a4a0b8'), rgb('#7e7a94')))


def roots_far(rng):
    t = Tile(256, 256)
    for k in range(9):                                           # curtains of hazy roots hanging from above
        x0 = k * 28 + rng.randint(0, 10)
        t.branch(wiggle(rng, x0, -20, math.pi / 2 + rng.uniform(-0.25, 0.25), 296, rng.uniform(4, 10), 14),
                 rng.uniform(6, 11), rng.uniform(3, 6), R_FAR)
    for _ in range(26):                                          # faint bioluminescent specks
        core, halo = rng.choice(R_GLOW)
        glow(t, rng.randrange(256), rng.randrange(256), rng.uniform(1.5, 3), core, halo[:3], 0.5)
    return t


def junk(t, rng, kind, x, y):
    """Buried human junk, tilted half into the dirt: simple shaded shapes."""
    if kind == 'bottle':
        lit, body, sh = JUNK['glass']
        for dy in range(-10, 11):
            for dx in range(-4, 5):
                if abs(dx) <= 4 - (1 if abs(dy) == 10 else 0): t.put(x + dx + dy * 0.35, y + dy, lit if dx < -2 else sh if dx > 2 else body)
        for dy in range(-16, -10):                              # neck
            for dx in (-1, 0, 1): t.put(x + dx + dy * 0.35, y + dy, lit if dx < 0 else body)
    elif kind == 'can':
        lit, body, sh = JUNK['tin']
        for dy in range(-7, 8):
            for dx in range(-6, 7):
                c = lit if dx < -3 else sh if dx > 3 else body
                if dy in (-7, -5, 5, 7): c = sh
                t.put(x + dx + dy * 0.5, y + dy, c)
    elif kind == 'gear':
        t.disc(x, y, 7, JUNK['rust'])
        for i in range(8):
            a = i / 8 * math.tau
            t.disc(x + math.cos(a) * 8, y + math.sin(a) * 8, 1.6, JUNK['rust'])
        t.disc(x, y, 2.2, (R_MID[2], R_MID[2], R_MID[2]))
    elif kind == 'cup':
        lit, body, sh = JUNK['china']
        for dy in range(0, 8):
            for dx in range(-6 + dy // 3, 7 - dy // 3): t.put(x + dx, y + dy, lit if dx < -3 else sh if dx > 3 else body)
        for a in range(0, 360, 20):                              # handle
            r_ = math.radians(a)
            if math.cos(r_) > -0.2: t.put(x + 7 + math.cos(r_) * 3, y + 3 + math.sin(r_) * 2.5, body)


def roots_mid(rng):
    t = Tile(320, 320)
    spots = [(60, 70), (230, 110), (120, 220), (280, 270)]
    for (x, y), kind in zip(spots, ('bottle', 'can', 'gear', 'cup')):
        junk(t, rng, kind, x, y)
    for k in range(7):                                           # tangled roots wrapping round the junk
        ang = math.pi / 2 + rng.choice((-1, 1)) * rng.uniform(0.3, 0.8)
        pts = wiggle(rng, rng.randrange(320), rng.randrange(320), ang, rng.uniform(150, 230), rng.uniform(6, 14), 14)
        t.branch(pts, rng.uniform(7, 11), 2, R_MID)
        for i in (4, 9):                                         # rootlets
            x, y = pts[i]
            a = ang + rng.choice((-1, 1)) * rng.uniform(0.6, 1.1)
            t.branch(wiggle(rng, x, y, a, rng.uniform(25, 45), 3, 5), 3, 1, R_MID)
    for _ in range(14):
        core, halo = rng.choice(R_GLOW)
        glow(t, rng.randrange(320), rng.randrange(320), rng.uniform(2, 3.5), core, halo[:3], 0.6)
    return t


def roots_near(rng):
    t = Tile(384, 384)
    for x0, y0, ang in ((20, 390, -1.1), (260, 380, -2.0), (170, 140, -1.4)):    # thick dark roots, steep diagonals
        pts = wiggle(rng, x0, y0, ang, 280, 10, 14)
        t.branch(pts, 18, 4, R_NEAR)
        for i in (4, 8, 11):                                     # glowing caps on the roots
            x, y = pts[i]
            for j in range(rng.randint(2, 3)):
                mx, my = x + rng.randint(-8, 8), y + rng.randint(-6, 4)
                for dy in range(0, 4): t.put(mx, my + dy, R_STEM)
                for dx in range(-3, 4):
                    for dy in range(-2, 1):
                        if (dx / 3.5) ** 2 + (dy / 2.5) ** 2 <= 1: t.put(mx + dx, my + dy, R_CAP[0] if dy == -2 else R_CAP[1])
                glow(t, mx, my - 1, 6, R_CAP[0], R_CAP[1][:3], 0.45)
    return t


def roots_front(rng):
    t = Tile(512, 512)
    for (x, y, ang, L) in ((-20, 80, 0.7, 150), (330, -20, 1.9, 140), (460, 380, 2.4, 100)):
        pts = wiggle(rng, x, y, ang, L, 6, 8)
        t.branch(pts, 12, 2, R_FRONT)                            # root tips curling into view
    return t


def roots():
    rng = random.Random(777)
    return {
        'Sky': gradient(R_SKY, glow_at=(140, -30), glow_col=R_SKY[0], glow_r=90, glow_amt=0.4),
        'Far': as_px(roots_far(rng)),
        'Mid': as_px(roots_mid(rng)),
        'Shafts': as_px(motes(rng, [(rgb('#c4f6ff'), rgb('#7fd8f4')), (rgb('#e6d2ff'), rgb('#b490f0'))], 55, (0.6, 2.0))),
        'Near': as_px(roots_near(rng)),
        'Front': as_px(roots_front(rng)),
    }


if __name__ == '__main__':
    preview_dir = sys.argv[1] if len(sys.argv) > 1 else '.'
    order = [('Sky', 0, 0), ('Far', 30, 40), ('Mid', 90, 120), ('Shafts', 0, 30), ('Near', 140, 20), ('Front', 0, 0)]
    for biome, build in (('Trunk', trunk), ('Roots', roots)):
        out = os.path.join(ROOT, f'Assets/_Project/Art/{biome}/Backgrounds')
        os.makedirs(out, exist_ok=True)
        built = build()
        for name, (px, w, h) in built.items():
            png(os.path.join(out, f'{biome}BG_{name}.png'), px, w, h)
        composite([(n, built[n], ox, oy) for n, ox, oy in order], os.path.join(preview_dir, f'{biome.lower()}_preview.png'))
        print('ok', out)
