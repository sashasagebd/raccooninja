"""Telegraph / attack poses for Ronin Rat, Bark Beetle and Crow Bomber (adds frames + tags to their idle)."""
import json
from enemies import *

def grid(rows, pad_top=0, width=None):
    width = width or max(len(r) for r in rows)
    g = [['.'] * width for _ in range(pad_top)] + [list(r.ljust(width, '.')) for r in rows]
    return g
def rows_of(g): return [''.join(r) for r in g]
def put(g, pts, ch, pad_top=0):
    for x, y in pts:
        Y = y + pad_top
        if 0 <= Y < len(g) and 0 <= x < len(g[0]): g[Y][x] = ch

# ---------------------------------------------------------------- Ronin Rat
RAT_W = 28  # wider canvas row so the lunge sword fits; frames use the same width + dx so the body doesn't shift
def rat_nosword(rows):
    out = []
    for y, r in enumerate(rows):
        r = list(r)
        for x in range(9):
            if r[x] in 'hs': r[x] = '.'
        out.append(''.join(r))
    return out
def rat_idle(rows):
    return rows_of(grid(rows, 5, RAT_W))
def rat_windup():
    # leans back, sword raised straight up behind the head
    g = grid(rat_nosword(RAT), 5, RAT_W)
    put(g, [(7, y) for y in range(-5, 2)], 's', 5)
    put(g, [(7, 2), (7, 3)], 'h', 5)
    put(g, [(8, 4)], 'f', 5)
    return rows_of(g)
def rat_lunge(stretch):
    # body leans forward 1px, sword thrust level in front
    base = rat_nosword(RAT)
    g = grid([''] * 0 + ['.' + r for r in base], 5, RAT_W)  # shift right by 1
    put(g, [(18, 7), (19, 7)], 'h', 5)
    put(g, [(x, 7) for x in range(20, 20 + stretch)], 's', 5)
    put(g, [(20 + stretch - 1, 6)], 'e', 5)  # glint
    return rows_of(g)
rat = ENEMIES['RoninRat']
rat_pal = dict(rat['pal'])
RAT_FRAMES = [rat_idle(f) for f in rat['frames']] + [rat_windup(), rat_lunge(8), rat_lunge(7)]
RAT_TAGS = [('idle', 1, 2), ('windup', 3, 3), ('attack', 4, 5)]
RAT_DUR = rat['dur'] + [0.2, 0.08, 0.12]

# ---------------------------------------------------------------- Bark Beetle
def tilt(rows, pivot, per):
    """Rotate-ish: shift each column by -(x - pivot) / per rows (front rises). Pads 3 rows on top."""
    W_ = max(len(r) for r in rows); pad = 3
    src = grid(rows, pad, W_); out = [['.'] * W_ for _ in range(len(src))]
    for y in range(len(src)):
        for x in range(W_):
            c = src[y][x]
            if c == '.': continue
            Y = y - (max(0, x - pivot) // per)
            if 0 <= Y < len(out): out[Y][x] = c
    return rows_of(out)

def shift_cols(rows, x_from, dy):
    """Move every pixel in columns >= x_from by dy rows (negative = up). Pads 3 rows on top."""
    W_ = max(len(r) for r in rows); pad = 3
    src = grid(rows, pad, W_); out = [['.'] * W_ for _ in range(len(src))]
    for y in range(len(src)):
        for x in range(W_):
            c = src[y][x]
            if c == '.': continue
            Y = y + (dy if x >= x_from else 0)
            if 0 <= Y < len(out): out[Y][x] = c
    return rows_of(out)
bee = ENEMIES['BarkBeetle']
BEE_IDLE = [rows_of(grid(f, 3)) for f in bee['frames']]
BEE_REAR = tilt(BEETLE, 4, 4)                # whole body tilts back, head and horn up
BEE_CHARGE = [shift_cols(f, 15, 1) for f in bee['frames']]  # head down, legs scrambling
BEE_FRAMES = BEE_IDLE + [BEE_REAR] + BEE_CHARGE
BEE_TAGS = [('idle', 1, 2), ('windup', 3, 3), ('charge', 4, 5)]
BEE_DUR = bee['dur'] + [0.2, 0.07, 0.07]

# ---------------------------------------------------------------- Crow Bomber
crow = ENEMIES['CrowBomber']
crow_pal = dict(crow['pal']); crow_pal['a'] = '#8a5a2b'; crow_pal['A'] = '#5a3a1a'
CROW_DROP = list(CROW_UP)
CROW_DROP[7] = "......cCcccC......"
CROW_DROP[8] = "......C.aa.C......"
CROW_DROP += ["........aa........", "........AA........"]
CROW_IDLE = [list(f) + ["." * 18, "." * 18] for f in crow['frames']]
CROW_FRAMES = CROW_IDLE + [CROW_DROP]
CROW_TAGS = [('idle', 1, 2), ('drop', 3, 3)]
CROW_DUR = crow['dur'] + [0.2]

BUILD = {
    'RoninRat': (RAT_FRAMES, RAT_DUR, RAT_TAGS, rat_pal),
    'BarkBeetle': (BEE_FRAMES, BEE_DUR, BEE_TAGS, dict(bee['pal'])),
    'CrowBomber': (CROW_FRAMES, CROW_DUR, CROW_TAGS, crow_pal),
}

if __name__ == '__main__':
    meta = {}; prev = []
    for name, (frames, dur, tags, palmap) in BUILD.items():
        W_, H_ = 32, 32
        pal = {k: hexrgb(v) for k, v in palmap.items()}; pal['o'] = hexrgb(OUTLINE)
        width0 = max(len(r) for r in ENEMIES[name]['frames'][0])
        merged_frames = []
        for i, rows in enumerate(frames):
            width = max(len(r) for r in rows)
            # keep the body where idle had it: place() centers by row width, so compensate
            dx = (width - width0) // 2 if width != width0 else 0
            if name == 'RoninRat': dx = (width // 2) - (width0 // 2)
            main = place(W_, H_, rows, dx=dx)
            ol = outline(main, W_, H_)
            for lname, L in (('Outline', ol), ('Main', main)):
                png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], W_, H_)
            merged_frames.append(merge(ol, main))
        meta[name] = dict(frames=len(frames), dur=dur, tags=','.join(f'{t}:{a}-{b}' for t, a, b in tags),
                          pal=','.join([OUTLINE] + list(palmap.values())))
        prev.append((name, merged_frames, pal))
    json.dump(meta, open('anim_meta.json', 'w'))
    S = 7
    pw = max(len(f) for _, f, _ in prev) * (32 * S + 8); ph = len(prev) * (32 * S + 8)
    img = [[(60, 90, 60, 255)] * pw for _ in range(ph)]
    for r, (name, fr, pal) in enumerate(prev):
        for c, m in enumerate(fr):
            for y in range(32):
                for x in range(32):
                    ch = m[y][x]
                    if not ch: continue
                    for a in range(S):
                        for b in range(S): img[r * (32 * S + 8) + y * S + a][c * (32 * S + 8) + x * S + b] = pal[ch] + (255,)
    png('enemy_anim_preview.png', img, pw, ph)
    print('ok', {k: v['tags'] for k, v in meta.items()})
