"""Duelists (Dec 2026, "the enemy by itself is a fight"), placeholder art drawn with shapes. All face right; the bottom
row is the collider's bottom.
  ShrikeDuelist      24x24: idle (2), crouch, slash, air, kick, stunned
  WoodpeckerSentinel 22x26: idle (2, flying), cling, hammer, drill, stunned   (cling: back to a wall on its left)
  AssassinBug        28x16: idle (2), windup, stab, stunned
  StagGladiator      40x30: idle (2), sweep, grab, stomp, stunned
  MoleCricket        32x20: idle (2, drumming), burrow, lunge, dazed
Run from a scratch folder: python3 <path>/duelists.py  -> layer PNGs, du_meta.json, du_preview.png
Then build each .aseprite with make_enemy_tags.lua (see Tools/README.md)."""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from enemies import png, hexrgb, outline, merge, OUTLINE
from big_enemies import Canvas
from canopy_jobs import fill


def stars(cv, x, y):
    for dx in (0, 5): cv.put(x + dx, y, 'y'); cv.put(x + dx + 1, y - 1, 'y')


# ---------------------------------------------------------------- Shrike Duelist
# g rust back (not grey: reads apart from the raccoon), G light, w white belly, k black mask, b beak, t tail, l legs, s blade (thorn sword), y stars
SH = dict(g='#8a4a30', G='#b8704a', w='#e8e6e0', k='#1c1c22', b='#3a3a40', t='#2e2e36', l='#40363a', s='#d8d0b8', y='#f4e04c')


def shrike(pose='idle', phase=0):
    W, H, G = 24, 24, 23
    cv = Canvas(W, H)
    air = pose in ('air', 'kick')
    crouch = pose == 'crouch'
    cx, cy = 11, G - 8 + (2 if crouch else 0) - (3 if air else 0) + (phase if pose == 'idle' else 0)
    # tail, body, head
    cv.line(cx - 4, cy + 1, cx - 9, cy + 4 - (3 if air else 0), 't', 2)
    cv.ellipse(cx, cy, 5, 4, 'g')
    cv.ellipse(cx + 1, cy + 2, 3.5, 2.2, 'w')
    hx, hy = cx + 4, cy - 4
    cv.ellipse(hx, hy, 3, 2.8, 'G')
    cv.rect(int(hx - 2), int(hy - 1), int(hx + 2), int(hy), 'k')           # the bandit mask
    cv.put(hx + 3, hy, 'b'); cv.put(hx + 4, hy + 1, 'b')                     # hooked beak
    if pose == 'stunned': stars(cv, cx - 3, cy - 9)
    # wings: tucked, or spread in the air
    if air: cv.line(cx - 2, cy - 2, cx - 7, cy - 8, 'G', 2)
    else: cv.line(cx - 3, cy - 1, cx + 2, cy, 'G')
    # legs
    if pose == 'kick':
        cv.line(cx + 1, cy + 3, cx + 5, cy + 7, 'l'); cv.line(cx - 1, cy + 3, cx + 3, cy + 7, 'l')
    elif not air:
        for lx in (cx - 1, cx + 2): cv.line(lx, cy + 3, lx, G, 'l')
    # thorn blade
    if pose == 'slash': cv.line(cx + 4, cy, cx + 11, cy - 4, 's'); cv.line(cx + 4, cy + 1, cx + 11, cy + 2, 's')
    elif pose == 'crouch': cv.line(cx + 2, cy + 1, cx - 4, cy - 3, 's')
    else: cv.line(cx + 3, cy + 1, cx + 6, cy + 5, 's')
    return cv.g, W, H


# ---------------------------------------------------------------- Woodpecker Sentinel
# k black, w white bars, r red crest, b beak, t tail feathers, y stars
WP = dict(k='#1e1e24', w='#e8e8e8', r='#d8302a', b='#b0a070', t='#2a2a30', y='#f4e04c')


def woodpecker(pose='idle', phase=0):
    W, H = 22, 26
    cv = Canvas(W, H)
    upright = pose in ('cling', 'hammer')
    if pose == 'drill':
        # straight down, beak first
        cx, cy = 11, 9
        cv.ellipse(cx, cy, 3.5, 6, 'k')
        for y in (6, 9, 12): cv.put(cx - 1, y, 'w'); cv.put(cx + 1, y, 'w')
        cv.ellipse(cx, cy + 6, 2.5, 2.5, 'k'); cv.put(cx, cy + 4, 'r')
        cv.line(cx, cy + 8, cx, cy + 14, 'b', 2)
        cv.line(cx - 3, cy - 6, cx - 5, cy - 9, 't'); cv.line(cx + 3, cy - 6, cx + 5, cy - 9, 't')
        return cv.g, W, H
    if upright:
        # clinging: body vertical, tail braced against the wall (left), facing right
        cx, cy = 7, 14
        lean = 2 if pose == 'hammer' and phase else 0
        cv.line(cx - 2, cy + 4, cx - 3, cy + 11, 't', 2)
        cv.ellipse(cx, cy, 3.5, 6, 'k')
        for y in (cy - 2, cy + 1, cy + 4): cv.put(cx - 1, y, 'w'); cv.put(cx + 1, y, 'w')
        hx, hy = cx + 2 + lean, cy - 7
        cv.ellipse(hx, hy, 2.8, 2.6, 'k'); cv.put(hx - 1, hy - 2, 'r'); cv.put(hx, hy - 2, 'r'); cv.put(hx + 1, hy - 1, 'w')
        cv.line(hx + 2, hy, hx + 7, hy + 1, 'b')
    else:
        cx, cy = 10, 13 + phase
        cv.line(cx - 5, cy + 1, cx - 10, cy + 2, 't', 2)
        cv.ellipse(cx, cy, 6, 3.5, 'k')
        wing = -4 if phase else 3
        cv.line(cx - 2, cy - 1, cx - 4, cy + wing, 'w', 2)
        hx, hy = cx + 6, cy - 2
        cv.ellipse(hx, hy, 2.8, 2.6, 'k'); cv.put(hx - 1, hy - 2, 'r'); cv.put(hx, hy - 2, 'r'); cv.put(hx + 1, hy - 1, 'w')
        cv.line(hx + 2, hy, hx + 6, hy, 'b')
    if pose == 'stunned': stars(cv, cx - 3, cy - 10)
    return cv.g, W, H


# ---------------------------------------------------------------- Assassin Bug
# b body, B light, r red bands, p proboscis, l legs, e eye, y stars
AB = dict(b='#4a2a22', B='#6e4232', r='#b03a2a', p='#d8c090', l='#2e1c16', e='#f0d040', y='#f4e04c')


def assassin(pose='idle', phase=0):
    W, H, G = 28, 16, 15
    cv = Canvas(W, H)
    back = -2 if pose == 'windup' else (2 if pose == 'stab' else 0)
    cx, cy = 11 + back, G - 5
    for i, lx in enumerate((cx - 5, cx - 1, cx + 3)):                    # long thin legs
        off = (i + phase) % 2 if pose == 'idle' else 0
        cv.line(lx, cy + 1, lx - 2 + off * 2, G, 'l')
    cv.ellipse(cx - 2, cy, 7, 2.8, 'b')
    for x in (cx - 6, cx - 3, cx): cv.put(x, cy + 2, 'r')                  # red bands on the abdomen
    cv.ellipse(cx - 3, cy - 1, 4, 1.2, 'B')
    hx, hy = cx + 5, cy - 1
    cv.ellipse(hx, hy, 2.5, 1.8, 'b'); cv.put(hx + 1, hy - 1, 'e')
    reach = {'stab': 11, 'windup': 3}.get(pose, 5)
    cv.line(hx + 2, hy + 1, hx + 2 + reach, hy + 1, 'p')                  # the proboscis
    if pose == 'stunned': stars(cv, cx - 4, cy - 5)
    return cv.g, W, H


# ---------------------------------------------------------------- Stag Gladiator
# b shell, B shell light, h horns, H horn light, l legs, e eye, y stars
SG = dict(b='#3a2418', B='#5c3a26', h='#7a4a2a', H='#a8703e', l='#24160e', e='#e0c060', y='#f4e04c')


def stag(pose='idle', phase=0):
    W, H, G = 40, 30, 29
    cv = Canvas(W, H)
    hop = pose == 'stomp'
    cx, cy = 16, G - 8 - (3 if hop else 0) + (phase if pose == 'idle' else 0)
    for lx in (cx - 8, cx - 3, cx + 2, cx + 6):                           # legs
        cv.line(lx, cy + 4, lx - 1, G - (3 if hop else 0), 'l', 2)
    cv.ellipse(cx, cy, 11, 7, 'b')
    cv.line(cx - 10, cy, cx + 9, cy, 'l')                                 # wing seam
    cv.ellipse(cx - 2, cy - 3, 7, 2.5, 'B')
    hx, hy = cx + 11, cy - 1
    cv.ellipse(hx, hy, 4, 3.5, 'b'); cv.put(hx + 1, hy - 1, 'e')
    # the horns: open (grab), swept forward (sweep), or crossed (idle guard)
    if pose == 'grab':
        cv.line(hx + 2, hy - 2, hx + 10, hy - 8, 'h', 2); cv.line(hx + 2, hy + 1, hx + 10, hy + 5, 'h', 2)
        cv.put(hx + 10, hy - 9, 'H'); cv.put(hx + 10, hy + 6, 'H')
    elif pose == 'sweep':
        cv.line(hx + 2, hy - 1, hx + 12, hy - 3, 'h', 2); cv.line(hx + 2, hy + 1, hx + 12, hy, 'h', 2)
        cv.put(hx + 12, hy - 4, 'H')
    else:
        cv.line(hx + 2, hy - 2, hx + 8, hy - 7, 'h', 2); cv.line(hx + 8, hy - 7, hx + 10, hy - 3, 'h', 2)
        cv.line(hx + 2, hy + 1, hx + 8, hy - 2, 'H')
    if pose == 'stunned': stars(cv, cx - 3, cy - 10)
    return cv.g, W, H


# ---------------------------------------------------------------- Mole Cricket Drummer
# b body, B light, c claws, d dirt, D dirt dark, e eye, w wing, y stars
MC = dict(b='#6a4a2e', B='#8e6a44', c='#3e2a1a', d='#7a5a3a', D='#4e3a26', e='#e8d080', w='#a89070', y='#f4e04c')


def mole_cricket(pose='idle', phase=0):
    W, H, G = 32, 20, 19
    cv = Canvas(W, H)
    if pose == 'burrow':
        cv.ellipse(16, G, 9, 3.5, 'd')                                     # just a mound of dirt
        cv.ellipse(16, G - 1, 6, 1.5, 'D')
        cv.put(10, G - 4, 'd'); cv.put(22, G - 3, 'd')
        return cv.g, W, H
    up = pose == 'lunge'
    cx, cy = 14, G - 5 - (3 if up else 0)
    cv.ellipse(cx - 2, cy, 9, 4, 'b')
    cv.ellipse(cx - 4, cy - 2, 6, 1.6, 'w')
    for x in range(int(cx - 9), int(cx + 5), 3): cv.put(x, cy + 3, 'B')
    hx, hy = cx + 7, cy - 1
    cv.ellipse(hx, hy, 3.5, 3, 'b'); cv.put(hx + 1, hy - 1, 'e')
    # digging claws: raised to drum (alternating), up for the lunge
    if up:
        cv.line(hx + 2, hy, hx + 7, hy - 6, 'c', 2); cv.line(hx, hy, hx + 4, hy - 7, 'c', 2)
    else:
        raise_l = phase == 0 and pose == 'idle'
        cv.line(hx + 1, hy + 2, hx + 6, hy + (-3 if raise_l else 4), 'c', 2)
        cv.line(hx - 1, hy + 2, hx + 3, hy + (4 if raise_l else -3), 'c', 2)
    for lx in (cx - 6, cx - 1):
        cv.line(lx, cy + 3, lx - 2, G, 'c')
    if pose == 'dazed': stars(cv, cx - 3, cy - 6)
    return cv.g, W, H


SPRITES = {
    'ShrikeDuelist': (SH, shrike,
                      [('idle', 0), ('idle', 1), ('crouch', 0), ('slash', 0), ('air', 0), ('kick', 0), ('stunned', 0)],
                      [0.4, 0.4, 0.2, 0.2, 0.2, 0.2, 0.2],
                      [('idle', 1, 2), ('crouch', 3, 3), ('slash', 4, 4), ('air', 5, 5), ('kick', 6, 6), ('stunned', 7, 7)]),
    'WoodpeckerSentinel': (WP, woodpecker,
                           [('idle', 0), ('idle', 1), ('cling', 0), ('hammer', 0), ('hammer', 1), ('drill', 0), ('stunned', 0)],
                           [0.12, 0.12, 0.3, 0.06, 0.06, 0.2, 0.2],
                           [('idle', 1, 2), ('cling', 3, 3), ('hammer', 4, 5), ('drill', 6, 6), ('stunned', 7, 7)]),
    'AssassinBug': (AB, assassin,
                    [('idle', 0), ('idle', 1), ('windup', 0), ('stab', 0), ('stunned', 0)],
                    [0.3, 0.3, 0.2, 0.2, 0.2],
                    [('idle', 1, 2), ('windup', 3, 3), ('stab', 4, 4), ('stunned', 5, 5)]),
    'StagGladiator': (SG, stag,
                      [('idle', 0), ('idle', 1), ('sweep', 0), ('grab', 0), ('stomp', 0), ('stunned', 0)],
                      [0.5, 0.5, 0.2, 0.2, 0.2, 0.2],
                      [('idle', 1, 2), ('sweep', 3, 3), ('grab', 4, 4), ('stomp', 5, 5), ('stunned', 6, 6)]),
    'MoleCricket': (MC, mole_cricket,
                    [('idle', 0), ('idle', 1), ('burrow', 0), ('lunge', 0), ('dazed', 0)],
                    [0.3, 0.3, 0.2, 0.2, 0.2],
                    [('idle', 1, 2), ('burrow', 3, 3), ('lunge', 4, 4), ('dazed', 5, 5)]),
}

if __name__ == '__main__':
    meta, previews = {}, []
    for name, (PAL, fn, poses, dur, tags) in SPRITES.items():
        pal = {k: hexrgb(v) for k, v in PAL.items()}; pal['o'] = hexrgb(OUTLINE)
        merged = []
        for i, (pose, ph) in enumerate(poses):
            main, W, H = fn(pose, ph)
            ol = outline(main, W, H)
            for lname, L in (('Outline', ol), ('Main', main)):
                png(f'{name}_{lname}_{i}.png', [[pal[c] + (255,) if c else (0, 0, 0, 0) for c in row] for row in L], W, H)
            merged.append(merge(ol, main))
        meta[name] = dict(w=W, h=H, frames=len(merged), dur=','.join(map(str, dur)),
                          tags=','.join(f'{t}:{a}-{b}' for t, a, b in tags), pal=','.join([OUTLINE] + list(PAL.values())))
        previews.append((merged, pal, W, H))
    json.dump(meta, open('du_meta.json', 'w'), indent=1)
    S, pad = 6, 6
    PW = max(len(m) * (w * S + pad) for m, _, w, _ in previews)
    PH = sum(h * S + pad for *_, h in previews)
    img = [[(60, 90, 60, 255)] * PW for _ in range(PH)]
    oy = 0
    for merged, pal, W, H in previews:
        for n, fr in enumerate(merged):
            for y in range(H):
                for x in range(W):
                    if fr[y][x]:
                        for a in range(S):
                            for b in range(S): img[oy + y * S + a][n * (W * S + pad) + x * S + b] = pal[fr[y][x]] + (255,)
        oy += H * S + pad
    png('du_preview.png', img, PW, PH)
    print('ok', ', '.join(SPRITES))
