"""Feel capture analyzer (pairs with Assets/_Project/Scripts/Dev/FeelRecorder.cs: press F9 in play mode).

Usage:  python3 Tools/Feel/analyze.py <FeelCaptures/<time> folder>   (no folder = the newest capture)
Prints: frame timing spikes, hit-stops, every airborne span (jump / walk-off / pogo: airtime, apex, how long Jump was
held, coyote and buffered jumps), dashes, run acceleration and stopping, input latency per button press (and presses
that did nothing), and the event list. Writes plot.png in the capture folder:
  panels top to bottom: height (y), horizontal speed (vx), vertical speed (vy); grey background = grounded,
  blue band = hit-stop, vertical grid lines every 0.5 s (thicker every 1 s);
  bottom lanes: held buttons (jump, dash, attack, parry, focus) with a bright tick on each press, then the
  attack / parry active windows, i-frames, and events (white = hit, red = hurt, yellow = parry, green = pogo).
Pure Python (no numpy/matplotlib needed).
"""
import csv, glob, math, os, struct, sys, zlib

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))


def load(folder):
    with open(os.path.join(folder, 'data.csv')) as f:
        rows = list(csv.DictReader(f))
    num = {'frame', 'tu', 't', 'dtu', 'timescale', 'x', 'y', 'vx', 'vy', 'mx', 'my', 'ki', 'cam_x', 'cam_y', 'shake',
           'nearest_dist', 'hp', 'facing'}
    for r in rows:
        for k in list(r):
            if k in num: r[k] = float(r[k] or 0)
            elif k in ('grounded', 'wall', 'dashing', 'sprinting', 'climbing', 'gliding', 'paused', 'jump', 'dash', 'attack',
                       'parry', 'focus', 'p_jump', 'p_dash', 'p_attack', 'p_parry', 'p_focus', 'attacking', 'recovering',
                       'parrying', 'parry_recovering', 'focusing', 'iframes'):
                r[k] = r[k] == '1'
        r['ev'] = r['events'].split() if r.get('events') else []
        r['stop'] = r['timescale'] == 0 and not r['paused']
    return rows


def ms(s): return f'{s * 1000:.0f} ms'


def spans(rows, key):
    """(start index, end index exclusive) runs where key(row) is true."""
    out, start = [], None
    for i, r in enumerate(rows):
        if key(r) and start is None: start = i
        elif not key(r) and start is not None: out.append((start, i)); start = None
    if start is not None: out.append((start, len(rows)))
    return out


def report(rows):
    out = []
    p = out.append
    T = rows[-1]['tu'] - rows[0]['tu']
    live = [r for r in rows if not r['stop'] and not r['paused']]
    dts = sorted(r['dtu'] for r in live) or [0]
    med = dts[len(dts) // 2]
    p(f'== {len(rows)} frames over {T:.2f} s; median frame {med * 1000:.1f} ms ({1 / med if med else 0:.0f} fps)')
    spikes = [r for r in live if r['dtu'] > max(med * 1.8, 0.025)]
    if spikes:
        p(f'   frame spikes (> {max(med * 1.8, 0.025) * 1000:.0f} ms): ' +
          ', '.join(f"t={r['tu']:.2f} {r['dtu'] * 1000:.0f}ms" for r in spikes[:12]) + (' ...' if len(spikes) > 12 else ''))
    else:
        p('   no frame spikes')

    hs = spans(rows, lambda r: r['stop'])
    p(f'\n== Hit-stops: {len(hs)}')
    for a, b in hs:
        dur = rows[min(b, len(rows) - 1)]['tu'] - rows[a]['tu']
        near = [e for r in rows[max(0, a - 2):a + 1] for e in r['ev']]
        p(f"   t={rows[a]['tu']:.2f}  {ms(dur)}  {' '.join(near)}")

    # ---------------- airborne spans
    air = spans(rows, lambda r: not r['grounded'] and not r['climbing'] and not r['wall'])
    p(f'\n== Airborne spans: {len(air)}')
    for a, b in air:
        if b >= len(rows): continue                       # still in the air at the end
        r0 = rows[a]
        prev = rows[a - 1] if a > 0 else r0
        seg = rows[a:b]
        evs = [e for r in seg for e in r['ev']]
        kind = 'jump' if r0['vy'] > 1 else 'walk-off'
        if any(e == 'pogo' for e in evs): kind += '+pogo'
        if any(r['dashing'] for r in seg): kind += '+dash'
        apex = max(r['y'] for r in seg)
        held = 0.0
        if kind.startswith('jump'):
            for r in seg:
                if not r['jump']: break
                held = r['tu'] - r0['tu']
        coyote = ''
        if kind.startswith('walk-off'):                   # a jump pressed shortly after walking off (coyote time)
            for r in seg[:40]:
                if r['p_jump']:
                    coyote = f", jump pressed {ms(r['tu'] - r0['tu'])} after leaving the ledge"
                    break
        buffered = ''
        for r in reversed(rows[max(0, a - 30):a]):        # jump pressed in the air before landing (buffer)
            if r['p_jump'] and not r['grounded']:
                buffered = f', buffered: Jump pressed {ms(r0["tu"] - r["tu"])} before takeoff'
                break
        land = rows[b]
        p(f"   t={r0['tu']:.2f} {kind:16s} air {ms(land['tu'] - r0['tu']):>7}  rise {apex - prev['y']:+.2f}  "
          f"land {land['y'] - prev['y']:+.2f}  dx {land['x'] - prev['x']:+.2f}  vy0 {r0['vy']:+.1f}  "
          f"min vy {min(r['vy'] for r in seg):+.1f}" + (f'  jump held {ms(held)}' if kind.startswith('jump') else '') + coyote + buffered)

    # ---------------- dashes
    ds = spans(rows, lambda r: r['dashing'])
    p(f'\n== Dashes: {len(ds)}')
    for a, b in ds:
        e = min(b, len(rows) - 1)
        p(f"   t={rows[a]['tu']:.2f}  {ms(rows[e]['tu'] - rows[a]['tu'])}  dist {rows[e]['x'] - rows[a]['x']:+.2f}  "
          f"speed {max(abs(r['vx']) for r in rows[a:e + 1]):.1f}  exit vx {rows[e]['vx']:+.1f}"
          + ('  (air)' if not rows[a]['grounded'] else ''))

    # ---------------- run acceleration and stopping (grounded, not dashing)
    # top run speed = the most common grounded speed while holding a direction (so dash exits don't count)
    counts = {}
    for r in rows:
        if r['grounded'] and not r['dashing'] and not r['sprinting'] and abs(r['mx']) > 0.5 and abs(r['vx']) > 0.5:
            k = round(abs(r['vx']), 1)
            counts[k] = counts.get(k, 0) + 1
    vmax = max(counts, key=lambda k: (counts[k], k)) if counts else 0
    p(f'\n== Running: top ground speed (no sprint) {vmax:.2f}')
    if vmax > 1:
        for i in range(1, len(rows)):
            r, q = rows[i], rows[i - 1]
            if not r['grounded'] or r['dashing']: continue
            if abs(r['mx']) > 0.5 and abs(q['mx']) <= 0.5 and abs(q['vx']) < 0.3 * vmax:   # start running
                for j in range(i, min(i + 60, len(rows))):
                    if abs(rows[j]['vx']) >= 0.9 * vmax:
                        p(f"   t={r['tu']:.2f} start: 90% speed after {ms(rows[j]['tu'] - r['tu'])}"); break
            if abs(r['mx']) <= 0.5 and abs(q['mx']) > 0.5 and abs(q['vx']) > 0.7 * vmax:    # let go
                for j in range(i, min(i + 60, len(rows))):
                    if abs(rows[j]['vx']) < 0.1:
                        p(f"   t={r['tu']:.2f} stop: standstill after {ms(rows[j]['tu'] - r['tu'])}, "
                          f"slid {rows[j]['x'] - r['x']:+.2f}"); break

    # ---------------- input latency
    resp = {
        'jump': lambda r, s: r['vy'] > s['vy'] + 2 or (s['grounded'] and not r['grounded'] and r['vy'] > 0.5),
        'dash': lambda r, s: r['dashing'],
        'attack': lambda r, s: r['attacking'],
        'parry': lambda r, s: r['parrying'],
        'focus': lambda r, s: r['focusing'],
    }
    p('\n== Input latency (press -> response; "no response" = the press did nothing within 0.4 s)')
    for name, ok in resp.items():
        lat, none = [], []
        for i, r in enumerate(rows):
            if not r['p_' + name]: continue
            found = None
            before = rows[i - 1] if i > 0 else r       # compare with the frame before the press (same-frame responses count)
            for j in range(i, len(rows)):
                if rows[j]['tu'] - r['tu'] > 0.4: break
                if ok(rows[j], before): found = j; break
            if found is None: none.append(r)
            else: lat.append((rows[found]['tu'] - r['tu'], found - i))
        if not lat and not none: continue
        line = f'   {name:6s} presses {len(lat) + len(none):2d}'
        if lat:
            lat.sort()
            line += f'  latency median {ms(lat[len(lat) // 2][0])} ({lat[len(lat) // 2][1]} frames), worst {ms(lat[-1][0])}'
        if none:
            why = []
            for r in none[:6]:
                ctx = [k for k in ('attacking', 'recovering', 'parrying', 'parry_recovering', 'focusing', 'dashing') if r[k]]
                why.append(f"t={r['tu']:.2f}" + (f"({'/'.join(ctx)}, {r['state']})" if ctx else f"({r['state']})"))
            line += f"  NO RESPONSE x{len(none)}: {' '.join(why)}"
        p(line)

    # ---------------- events
    evs = [(r['tu'], e) for r in rows for e in r['ev']]
    p(f'\n== Events ({len(evs)})')
    for t, e in evs[:80]:
        p(f'   t={t:.2f} {e}')
    return '\n'.join(out)


# ====================================================================== plot

def png(path, px, w, h):
    raw = b''.join(b'\0' + bytes(c for p in row for c in p) for row in px)
    def ch(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
                           + ch(b'IDAT', zlib.compress(raw, 6)) + ch(b'IEND', b''))


def plot(rows, path):
    W, PH, LANE = 1600, 170, 12
    lanes = ['jump', 'dash', 'attack', 'parry', 'focus', 'attacking', 'parrying', 'iframes', 'events']
    H = PH * 3 + 8 + LANE * len(lanes) + 10
    img = [[(18, 18, 26)] * W for _ in range(H)]
    t0, t1 = rows[0]['tu'], rows[-1]['tu']
    X = lambda t: int((t - t0) / max(t1 - t0, 1e-6) * (W - 1))

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H: img[y][x] = c

    def vline(x, y0, y1, c):
        for y in range(y0, y1): put(x, y, c)

    def line(x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1): put(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)

    # backgrounds: grounded (grey), hit-stop (blue)
    for i, r in enumerate(rows[:-1]):
        xa, xb = X(r['tu']), X(rows[i + 1]['tu'])
        col = (40, 60, 110) if r['stop'] else (36, 36, 44) if r['grounded'] else None
        if col:
            for x in range(xa, max(xb, xa + 1)): vline(x, 0, PH * 3, col)
    # time grid
    t = 0.0
    while t0 + t <= t1:
        vline(X(t0 + t), 0, H, (60, 60, 72) if abs(t - round(t)) < 1e-6 else (34, 34, 42))
        t += 0.5
    # panels
    for k, (key, col) in enumerate((('y', (120, 220, 255)), ('vx', (255, 190, 90)), ('vy', (140, 255, 150)))):
        vals = [r[key] for r in rows]
        lo, hi = min(vals), max(vals)
        if key != 'y': lo, hi = min(lo, -1), max(hi, 1)
        span = max(hi - lo, 1e-3)
        Y = lambda v: k * PH + 6 + int((1 - (v - lo) / span) * (PH - 12))
        if lo < 0 < hi:
            for x in range(W): put(x, Y(0), (80, 80, 90))
        for i in range(1, len(rows)):
            line(X(rows[i - 1]['tu']), Y(rows[i - 1][key]), X(rows[i]['tu']), Y(rows[i][key]), col)
        for x in range(W): put(x, (k + 1) * PH - 1, (70, 70, 80))
    # lanes
    base = PH * 3 + 8
    colors = {'jump': (120, 220, 255), 'dash': (200, 140, 255), 'attack': (255, 255, 255), 'parry': (255, 230, 90),
              'focus': (140, 255, 150), 'attacking': (255, 150, 150), 'parrying': (255, 230, 90), 'iframes': (150, 150, 255)}
    ev_col = lambda e: (255, 80, 80) if e.startswith('hurt') else (255, 230, 90) if e.startswith('parry_ok') else \
        (120, 255, 120) if e == 'pogo' else (255, 255, 255) if e.startswith('hit') else (180, 180, 180)
    for li, name in enumerate(lanes):
        y0 = base + li * LANE
        for i, r in enumerate(rows[:-1]):
            xa, xb = X(r['tu']), max(X(rows[i + 1]['tu']), X(r['tu']) + 1)
            if name == 'events':
                for e in r['ev']: vline(xa, y0, y0 + LANE - 2, ev_col(e)); vline(xa + 1, y0, y0 + LANE - 2, ev_col(e))
                continue
            if r.get(name):
                dim = tuple(c // 3 for c in colors[name])
                for x in range(xa, xb): vline(x, y0 + 2, y0 + LANE - 3, dim)
            if r.get('p_' + name): vline(xa, y0, y0 + LANE - 1, colors[name])
    png(path, img, W, H)


if __name__ == '__main__':
    if len(sys.argv) > 1: folder = sys.argv[1]
    else:
        caps = sorted(glob.glob(os.path.join(ROOT, 'FeelCaptures', '*')))
        if not caps: sys.exit('No captures in FeelCaptures/ yet (press F9 in play mode).')
        folder = caps[-1]
    rows = load(folder)
    if len(rows) < 2: sys.exit('Capture is empty.')
    text = report(rows)
    print(f'Capture: {folder}\n' + text)
    open(os.path.join(folder, 'report.txt'), 'w').write(text + '\n')
    plot(rows, os.path.join(folder, 'plot.png'))
    print(f'\nplot: {os.path.join(folder, "plot.png")}  (see the top of analyze.py for how to read it)')
