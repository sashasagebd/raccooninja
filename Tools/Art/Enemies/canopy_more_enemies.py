"""Sniper Crow, Bat Roost + Bat, Tongue Frog, Flying Squirrel (Nov 29). 32x32 each, faces right, bottom-anchored.
Run from a scratch folder: python3 <path>/canopy_more_enemies.py -> layer PNGs, cm_meta.json, cm_preview.png.
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md). Tags match what the code plays."""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas

# ====================================================================== SNIPER CROW
SC = dict(c='#2a2f3d', C='#1b1e28', g='#4a5368', b='#e09a3a', y='#c9a44a', Y='#fff0a0', w='#f3f3f3')

def sniper(pose='idle', phase=0):
    cv = Canvas(32, 32)
    aim = pose == 'aim'
    by = 26 if aim else 25 + phase
    cv.poly([(10, by), (5, by - 1), (5, by + 2), (10, by + 1)], 'C')            # tail
    cv.ellipse(14, by, 5, 3, 'c')                                              # body
    hx, hy = (21, by - 2) if aim else (20, by - 3)                             # head (lowered and forward when aiming)
    cv.ellipse(hx, hy, 2.6, 2.4, 'c')
    cv.poly([(hx + 2, hy), (hx + 6 if aim else hx + 5, hy + 1), (hx + 2, hy + 2)], 'b')   # beak
    cv.put(hx, hy - 1, 'y'); cv.put(hx + 1, hy - 1, 'y'); cv.put(hx + 1, hy - 2, 'y')   # brass eye-scope
    cv.put(hx + 1, hy, 'Y' if aim else 'w')
    if aim:
        cv.ellipse(13, by - 1, 4, 1.6, 'g')                                    # wings folded
        cv.line(14, by + 3, 14, by + 5, 'b'); cv.line(17, by + 3, 17, by + 5, 'b')  # feet on the perch
    elif phase == 0:
        cv.poly([(12, by - 1), (8, by - 7), (16, by - 2)], 'g')               # wing up
    else:
        cv.poly([(12, by), (7, by + 4), (16, by + 1)], 'g')                   # wing down
    return cv.g

# ====================================================================== BAT ROOST (sleeping cluster) + BAT
BR = dict(d='#3a3248', D='#261f30', p='#6a5a80', e='#e8d860', k='#121214')

def roost(pose='idle', phase=0):
    cv = Canvas(32, 32)
    sway = phase if pose == 'idle' else 0
    for i, (x, y) in enumerate([(10, 25), (16, 27), (22, 25)]):              # three hanging bats, upside down
        x += sway if i != 1 else -sway
        cv.line(x, 18, x, y - 3, 'D')                                          # toes gripping the ceiling
        cv.ellipse(x, y, 2.4, 3.3, 'd')
        cv.put(x - 2, y - 2, 'p'); cv.put(x + 2, y - 2, 'p')                   # folded wing edges
        cv.put(x - 1, y + 3, 'D'); cv.put(x + 1, y + 3, 'D')                   # ears (pointing down)
        if pose == 'wake':
            cv.put(x - 1, y + 1, 'e'); cv.put(x + 1, y + 1, 'e')
            cv.put(x - 3, y, 'p'); cv.put(x + 3, y, 'p')                       # wings twitching open
    return cv.g

def bat(pose='idle', phase=0):
    cv = Canvas(32, 32)
    cx, cy = 16, 27
    cv.ellipse(cx, cy, 2, 1.6, 'd')
    cv.put(cx + 1, cy - 2, 'D'); cv.put(cx + 2, cy - 2, 'D')                  # ears
    cv.put(cx + 1, cy - 1, 'e' if pose != 'swoop' else 'k')
    if pose == 'swoop':
        cv.poly([(cx - 1, cy), (cx - 7, cy - 2), (cx - 5, cy + 1)], 'p')      # wings swept back
    elif phase == 0:
        cv.poly([(cx - 1, cy - 1), (cx - 6, cy - 5), (cx - 4, cy)], 'p'); cv.poly([(cx + 1, cy - 1), (cx + 5, cy - 5), (cx + 3, cy)], 'p')
    else:
        cv.poly([(cx - 1, cy), (cx - 6, cy + 3), (cx - 3, cy + 1)], 'p'); cv.poly([(cx + 1, cy), (cx + 5, cy + 3), (cx + 2, cy + 1)], 'p')
    return cv.g

# ====================================================================== TONGUE FROG
TF = dict(g='#4f9a45', G='#2f6a2a', l='#c8d88a', e='#f0d040', k='#121214', r='#e05050', n='#e88a9a')

def frog(pose='idle', phase=0):
    cv = Canvas(32, 32)
    lift = -3 if pose == 'hop' else 0
    breathe = phase if pose == 'idle' else 0
    by = 26 + lift
    cv.ellipse(10, by + 2, 3, 1.8, 'G')                                       # back leg
    cv.ellipse(15, by, 6, 3.4 + breathe * 0.3, 'g')                           # body
    cv.ellipse(16, by + 2, 4, 1.5, 'l')                                       # belly
    cv.ellipse(19, by - 4, 1.8, 1.8, 'g')                                     # eye bump
    cv.put(19, by - 4, 'e'); cv.put(20, by - 4, 'k')
    if pose == 'windup':
        cv.ellipse(20, by + 1, 2.6, 2.2, 'r')                                 # throat swells red
    if pose == 'lash':
        cv.poly([(19, by - 1), (24, by - 2), (24, by + 1), (19, by)], 'k')    # mouth wide open
        cv.line(20, by, 24, by, 'n')
    else:
        cv.line(17, by, 21, by, 'G')                                          # mouth line
    if pose == 'hop':
        cv.line(9, by + 3, 6, by + 6, 'G'); cv.line(20, by + 3, 21, by + 6, 'G')   # legs stretched
    else:
        cv.line(19, by + 3, 20, by + 4, 'G')                                  # front leg
    return cv.g

# ====================================================================== FLYING SQUIRREL
FS = dict(b='#8a6a50', B='#5e4634', l='#e8d8c0', L='#b89878', k='#121214', w='#f3f3f3', p='#c0a080')

def squirrel(pose='idle', phase=0):
    cv = Canvas(32, 32)
    if pose in ('climb', 'cling', 'windup'):
        # upright on a wall (the wall is on the right; code faces it toward the wall)
        sh = phase if pose == 'climb' else (1 if pose == 'windup' else 0)
        cv.ellipse(12, 23 + sh, 2.6, 4.2, 'B')                                # tail (fluffy, below/behind)
        cv.ellipse(17, 22 + sh, 2.8, 4.4, 'b')                                # body, vertical
        cv.ellipse(18, 23 + sh, 1.4, 3, 'l')                                  # belly
        cv.ellipse(18, 16 + sh, 2.3, 2.1, 'b')                                # head on top
        cv.put(17, 14 + sh, 'B'); cv.put(19, 14 + sh, 'B')                     # ears
        cv.put(19, 16 + sh, 'k'); cv.put(19, 15 + sh, 'w')
        cv.line(20, 19 + sh, 21, 18 + sh, 'B'); cv.line(20, 25 + sh, 21, 26 + sh, 'B')   # claws on the wall
        return cv.g
    if pose == 'glide':
        cv.ellipse(15, 26, 9, 2, 'p')                                         # membrane spread wide
        cv.ellipse(15, 26, 4, 2.2, 'b')                                       # body
        cv.ellipse(20, 25, 2.2, 2, 'b')
        cv.put(21, 25, 'k'); cv.put(21, 24, 'w')
        cv.put(6, 27, 'B'); cv.put(24, 27, 'B'); cv.put(6, 25, 'B'); cv.put(24, 25, 'B')   # little paws at the corners
        cv.ellipse(5, 27, 2.5, 1.4, 'B')                                      # tail trailing
        return cv.g
    run = pose == 'run'
    cv.ellipse(9, 23, 3, 4, 'B')                                              # big fluffy tail
    cv.ellipse(15, 27, 4.5, 2.6, 'b')
    cv.ellipse(16, 28, 3, 1.3, 'l')
    cv.ellipse(20, 25 - (phase if run else 0), 2.3, 2.1, 'b')
    cv.put(20, 22 - (phase if run else 0), 'B')
    cv.put(21, 25 - (phase if run else 0), 'k'); cv.put(21, 24 - (phase if run else 0), 'w')
    if run:
        cv.line(12, 29, 11 - phase, 30, 'B'); cv.line(18, 29, 19 + phase, 30, 'B')
    else:
        cv.line(13, 29, 13, 30, 'B'); cv.line(18, 29, 18, 30, 'B')
    return cv.g

BUILD = {
    'SniperCrow': dict(pal=SC, frames=[sniper('idle', 0), sniper('idle', 1), sniper('aim')], dur=[0.15, 0.15, 0.2],
                       tags=[('idle', 1, 2), ('aim', 3, 3)]),
    'BatRoost': dict(pal=BR, frames=[roost('idle', 0), roost('idle', 1), roost('wake')], dur=[0.7, 0.7, 0.2],
                     tags=[('idle', 1, 2), ('wake', 3, 3)]),
    'Bat': dict(pal=BR, frames=[bat('idle', 0), bat('idle', 1), bat('swoop')], dur=[0.08, 0.08, 0.2],
                tags=[('idle', 1, 2), ('swoop', 3, 3)]),
    'TongueFrog': dict(pal=TF, frames=[frog('idle', 0), frog('idle', 1), frog('windup'), frog('lash'), frog('hop')],
                       dur=[0.5, 0.5, 0.2, 0.2, 0.2], tags=[('idle', 1, 2), ('windup', 3, 3), ('lash', 4, 4), ('hop', 5, 5)]),
    'FlyingSquirrel': dict(pal=FS, frames=[squirrel('idle'), squirrel('run', 0), squirrel('run', 1), squirrel('climb', 0),
                                           squirrel('climb', 1), squirrel('cling'), squirrel('windup'), squirrel('glide')],
                           dur=[0.4, 0.1, 0.1, 0.12, 0.12, 0.4, 0.2, 0.2],
                           tags=[('idle', 1, 1), ('run', 2, 3), ('climb', 4, 5), ('cling', 6, 6), ('windup', 7, 7), ('glide', 8, 8)]),
}

if __name__ == '__main__':
    meta, prev = {}, []
    W = H = 32
    for name, e in BUILD.items():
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
        prev.append((merged, pal))
    json.dump(meta, open('cm_meta.json', 'w'), indent=1)
    S, pad = 7, 8
    pw = max(len(f) for f, _ in prev) * (W * S + pad); ph = len(prev) * (H * S + pad)
    img = [[(60, 90, 60, 255)] * pw for _ in range(ph)]
    for r, (frames, pal) in enumerate(prev):
        for n, fr in enumerate(frames):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[r * (H * S + pad) + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
    png('cm_preview.png', img, pw, ph)
    print('ok', list(meta))
