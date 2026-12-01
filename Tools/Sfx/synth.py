"""Tiny sfxr-style synth: square/triangle/sine/noise voices with pitch slides, envelopes, filters. Writes 16-bit WAVs."""
import math, random, struct, wave, sys, os
SR = 22050

def env(n, attack, decay_shape=1.0, sustain=0.0):
    """attack in samples; then decays to 0 by the end (power curve)."""
    out = []
    for i in range(n):
        if i < attack: out.append(i / max(1, attack))
        else:
            t = (i - attack) / max(1, n - attack)
            out.append(sustain + (1 - sustain) * (1 - t) ** decay_shape if t < 1 else 0)
    return out

def voice(kind, dur, f0, f1=None, vol=0.5, attack=0.005, decay=1.5, duty=0.5, vib=0.0, vibf=0.0, slide='exp', seed=1):
    n = int(dur * SR); f1 = f0 if f1 is None else f1
    rnd = random.Random(seed); ph = 0.0; out = []; e = env(n, int(attack * SR), decay)
    hold = 0.0; holdph = 1.0
    for i in range(n):
        t = i / n
        f = f0 * (f1 / f0) ** t if slide == 'exp' else f0 + (f1 - f0) * t
        if vib: f *= 1 + vib * math.sin(2 * math.pi * vibf * i / SR)
        ph += f / SR
        p = ph % 1.0
        if kind == 'square': s = 1.0 if p < duty else -1.0
        elif kind == 'tri': s = 4 * abs(p - 0.5) - 1
        elif kind == 'saw': s = 2 * p - 1
        elif kind == 'sine': s = math.sin(2 * math.pi * p)
        elif kind == 'noise':
            # sample-and-hold noise: pitch controls the grain
            if ph - holdph >= 0: hold = rnd.uniform(-1, 1); holdph = ph + 1.0 / 1  # new value each cycle
            s = hold
        out.append(s * e[i] * vol)
    return out

def lowpass(x, cutoff):
    rc = 1 / (2 * math.pi * cutoff); a = (1 / SR) / (rc + 1 / SR); y = 0; out = []
    for s in x: y += a * (s - y); out.append(y)
    return out

def highpass(x, cutoff):
    rc = 1 / (2 * math.pi * cutoff); a = rc / (rc + 1 / SR); out = []; py = 0; px = 0
    for s in x: py = a * (py + s - px); px = s; out.append(py)
    return out

def mix(*tracks, offsets=None):
    offsets = offsets or [0] * len(tracks)
    n = max(len(t) + int(o * SR) for t, o in zip(tracks, offsets)); out = [0.0] * n
    for t, o in zip(tracks, offsets):
        k = int(o * SR)
        for i, s in enumerate(t): out[k + i] += s
    return out

def seq(*parts, gap=0.0):
    out = []
    for p in parts: out += p + [0.0] * int(gap * SR)
    return out

def write(name, x, gain=1.0):
    # Remove DC (narrow-duty squares sit off-centre: clicks and lost headroom): a gentle high-pass, then the mean.
    x = highpass(x, 20)
    mean = sum(x) / max(1, len(x))
    x = [s - mean for s in x]
    # short fades in and out so the first/last sample starts and ends at 0 (no clicks)
    fade = min(len(x) // 2, int(0.004 * SR))
    for i in range(fade):
        x[i] *= i / fade
        x[-1 - i] *= i / fade
    peak = max(1e-6, max(abs(s) for s in x))
    scale = 0.9 / peak * gain
    with wave.open(name + '.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s * scale)) * 32767)) for s in x))

S = {}
# ---------------- player movement
S['jump'] = (voice('square', 0.14, 260, 560, 0.35, duty=0.25, decay=1.2), 0.4)
S['air_jump'] = (mix(voice('square', 0.16, 420, 900, 0.3, duty=0.125, decay=1.3), voice('sine', 0.2, 840, 1500, 0.2)), 0.55)
S['land'] = (lowpass(voice('noise', 0.09, 900, 300, 0.8, decay=2.5), 1200), 0.6)
S['dash'] = (highpass(lowpass(voice('noise', 0.2, 6000, 1500, 0.9, attack=0.01, decay=1.6), 5000), 400), 0.6)
# ---------------- combat
S['slash'] = (mix(highpass(voice('noise', 0.13, 8000, 2500, 0.9, attack=0.012, decay=2.0), 1500), voice('saw', 0.1, 900, 300, 0.12, attack=0.01, decay=2)), 0.85)
S['hit'] = (mix(lowpass(voice('noise', 0.1, 2500, 600, 1.0, decay=2.2), 3000), voice('square', 0.08, 180, 70, 0.5, duty=0.5, decay=2)), 0.8)
S['kill'] = (mix(lowpass(voice('noise', 0.22, 1800, 200, 1.0, decay=1.8), 2500), voice('square', 0.2, 300, 60, 0.4, decay=1.5), voice('tri', 0.25, 900, 1800, 0.25)), 0.85)
S['pogo'] = (mix(voice('square', 0.12, 500, 1100, 0.35, duty=0.25), lowpass(voice('noise', 0.06, 2000, 800, 0.6), 2500)), 0.6)
S['parry_start'] = (highpass(voice('noise', 0.08, 9000, 6000, 0.5, decay=2.5), 3000), 0.6)
S['parry_success'] = (mix(voice('square', 0.5, 1568, 1560, 0.3, duty=0.5, decay=2.2), voice('square', 0.5, 2093, 2090, 0.22, decay=2.4),
                         voice('sine', 0.6, 3136, 3130, 0.25, decay=1.6, vib=0.004, vibf=30), highpass(voice('noise', 0.05, 9000, 9000, 0.8), 4000)), 0.75)
S['hurt'] = (mix(voice('square', 0.22, 400, 120, 0.45, duty=0.5, decay=1.2), lowpass(voice('noise', 0.15, 1500, 400, 0.6), 2000)), 0.8)
S['death'] = (seq(voice('square', 0.18, 330, 300, 0.4), voice('square', 0.18, 262, 240, 0.4), voice('square', 0.5, 196, 98, 0.45, decay=1.0)), 0.6)
S['focus'] = (voice('sine', 0.85, 300, 900, 0.35, attack=0.3, decay=0.6, vib=0.03, vibf=7), 0.5)
S['heal'] = (seq(voice('tri', 0.08, 784, None, 0.4), voice('tri', 0.08, 988, None, 0.4), voice('tri', 0.22, 1319, None, 0.45, decay=1.2)), 0.6)
# ---------------- pickups / rooms
S['pickup'] = (seq(voice('square', 0.06, 523, None, 0.3, duty=0.25), voice('square', 0.06, 659, None, 0.3, duty=0.25),
                   voice('square', 0.06, 784, None, 0.3, duty=0.25), voice('square', 0.25, 1047, None, 0.35, duty=0.25, decay=1.2)), 0.6)
S['buy'] = (seq(voice('square', 0.05, 1319, None, 0.3, duty=0.25), voice('square', 0.18, 1760, None, 0.3, duty=0.25, decay=1.5)), 0.55)
S['deny'] = (voice('square', 0.18, 160, 140, 0.35, duty=0.5, decay=0.8), 0.5)
S['door_lock'] = (mix(lowpass(voice('noise', 0.35, 400, 100, 1.0, decay=1.4), 600), voice('square', 0.3, 90, 55, 0.4, decay=1.2)), 0.85)
S['door_unlock'] = (seq(voice('tri', 0.1, 523, None, 0.4), voice('tri', 0.1, 659, None, 0.4), voice('tri', 0.3, 784, None, 0.45, decay=1.2)), 0.6)
S['floor_exit'] = (mix(voice('sine', 0.7, 900, 120, 0.4, decay=0.9), lowpass(voice('noise', 0.7, 3000, 300, 0.4, attack=0.1, decay=1.0), 2000)), 0.6)
# ---------------- enemies
S['telegraph'] = (voice('square', 0.12, 700, 1100, 0.25, duty=0.125, decay=1.0), 0.45)
S['telegraph_heavy'] = (mix(voice('square', 0.25, 180, 260, 0.35, duty=0.5, decay=0.8), voice('square', 0.25, 360, 520, 0.15, duty=0.25, decay=0.8)), 0.55)
S['enemy_attack'] = (highpass(voice('noise', 0.15, 5000, 1500, 0.9, decay=1.8), 800), 0.5)
S['shoot'] = (voice('square', 0.12, 1200, 300, 0.3, duty=0.25, decay=1.5), 0.45)
S['bomb_drop'] = (voice('sine', 0.35, 1400, 500, 0.3, decay=0.6), 0.4)
S['explode'] = (lowpass(voice('noise', 0.45, 1200, 80, 1.0, decay=1.2), 1500), 0.85)
S['spore'] = (lowpass(voice('noise', 0.25, 600, 300, 0.7, attack=0.05, decay=1.0), 900), 0.45)
S['projectile_pop'] = (mix(highpass(voice('noise', 0.06, 6000, 3000, 0.6), 2000), voice('square', 0.06, 900, 1500, 0.2, duty=0.25)), 0.45)
S['bonk'] = (mix(voice('square', 0.2, 140, 60, 0.5, decay=1.5), lowpass(voice('noise', 0.15, 900, 200, 0.8), 1200)), 0.8)
S['charge'] = (lowpass(voice('noise', 0.5, 300, 500, 0.8, attack=0.05, decay=0.7), 700), 0.55)
S['boss_screech'] = (mix(highpass(voice('saw', 0.7, 1500, 700, 0.4, attack=0.03, decay=0.9, vib=0.05, vibf=24), 500),
                        highpass(voice('noise', 0.6, 7000, 3000, 0.35, attack=0.05, decay=1.1), 2500)), 0.8)
S['boss_slam'] = (mix(lowpass(voice('noise', 0.6, 700, 60, 1.0, decay=1.0), 900), voice('square', 0.5, 70, 35, 0.5, decay=1.1)), 0.95)
S['enemy_death'] = (mix(voice('square', 0.25, 600, 90, 0.35, duty=0.5, decay=1.3), lowpass(voice('noise', 0.25, 2500, 300, 0.7, decay=1.6), 2500)), 0.7)
# ---------------- item effects
S['zap'] = (mix(highpass(voice('noise', 0.14, 12000, 6000, 0.7, decay=1.5), 2500), voice('saw', 0.12, 1800, 900, 0.25, vib=0.15, vibf=60)), 0.6)
S['ignite'] = (mix(lowpass(voice('noise', 0.22, 2500, 900, 0.8, attack=0.02, decay=1.2), 3000), voice('tri', 0.15, 300, 500, 0.2)), 0.5)
S['ki_orb'] = (seq(voice('sine', 0.05, 1200, 1400, 0.4), voice('sine', 0.12, 1800, 2100, 0.4, decay=1.4)), 0.5)
S['thorns'] = (mix(highpass(voice('noise', 0.18, 7000, 2000, 0.8, decay=1.8), 1200), voice('square', 0.15, 220, 110, 0.3, duty=0.25)), 0.7)
# ---------------- cards / totems
S['card_flip'] = (highpass(voice('noise', 0.07, 9000, 4000, 0.7, attack=0.005, decay=2.2), 2500), 0.55)
S['card_pick'] = (seq(voice('square', 0.05, 660, None, 0.3, duty=0.25), voice('square', 0.05, 880, None, 0.3, duty=0.25),
                      voice('square', 0.2, 1320, None, 0.32, duty=0.25, decay=1.2)), 0.6)
S['totem_open'] = (mix(voice('tri', 0.5, 220, 440, 0.35, attack=0.05, decay=0.9), voice('sine', 0.5, 660, 990, 0.2, attack=0.1, decay=0.8, vib=0.01, vibf=6)), 0.6)
S['totem_rise'] = (mix(lowpass(voice('noise', 0.5, 300, 600, 0.9, attack=0.05, decay=0.8), 800), voice('square', 0.45, 70, 110, 0.25, decay=0.9)), 0.75)
S['bath'] = (mix(lowpass(voice('noise', 0.5, 1500, 300, 0.7, attack=0.02, decay=1.0), 1800),
                 seq(voice('sine', 0.15, 523, None, 0.3), voice('sine', 0.15, 659, None, 0.3), voice('sine', 0.4, 784, None, 0.35, decay=1.0)),
                 offsets=[0, 0.15]), 0.65)
S['wave'] = (highpass(voice('noise', 0.12, 10000, 4000, 0.7, attack=0.01, decay=1.6), 2000), 0.45)
S['bell'] = (mix(voice('sine', 1.0, 880, 878, 0.4, decay=1.4), voice('sine', 1.0, 1320, 1318, 0.25, decay=1.8),
                 voice('sine', 0.9, 2214, 2210, 0.15, decay=2.2), voice('tri', 0.08, 440, 300, 0.4)), 0.7)
S['spawn'] = (lowpass(voice('noise', 0.45, 600, 1800, 0.6, attack=0.3, decay=0.6), 2200), 0.4)
S['wave_horn'] = (mix(voice('saw', 0.7, 110, 104, 0.35, attack=0.08, decay=0.8), voice('saw', 0.7, 165, 156, 0.25, attack=0.08, decay=0.8)), 0.7)
S['shiny'] = (seq(voice('square', 0.04, 1568, None, 0.25, duty=0.25), voice('square', 0.1, 2093, None, 0.25, duty=0.25, decay=1.5)), 0.45)
S['break'] = (mix(lowpass(voice('noise', 0.5, 900, 120, 1.0, decay=1.1), 1400), voice('square', 0.3, 120, 50, 0.4, decay=1.2)), 0.9)
# ---------------- UI
S['ui_open'] = (seq(voice('tri', 0.05, 660, None, 0.4), voice('tri', 0.1, 990, None, 0.4)), 0.5)
S['ui_close'] = (seq(voice('tri', 0.05, 990, None, 0.4), voice('tri', 0.1, 660, None, 0.4)), 0.5)
S['ui_move'] = (voice('square', 0.04, 1200, None, 0.25, duty=0.25), 0.35)

if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, (x, g) in S.items(): write(os.path.join(out, name), x, g)
    print(len(S), 'sounds')
