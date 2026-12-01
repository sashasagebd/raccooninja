"""Check WAVs for a DC offset (clicks, lost headroom). Usage: python3 Tools/Sfx/check_dc.py [folder]
Prints each file's mean (−1..1) and fails (exit 1) if any |DC| > 0.02."""
import os, struct, sys, wave

LIMIT = 0.02
folder = sys.argv[1] if len(sys.argv) > 1 else 'Assets/_Project/Resources/Sfx'
bad = []
files = sorted(f for f in os.listdir(folder) if f.endswith('.wav'))
for f in files:
    with wave.open(os.path.join(folder, f)) as w:
        assert w.getsampwidth() == 2, f
        n = w.getnframes() * w.getnchannels()
        data = struct.unpack(f'<{n}h', w.readframes(w.getnframes()))
    dc = sum(data) / max(1, n) / 32768
    if abs(dc) > LIMIT: bad.append((f, dc))
for f, dc in bad: print(f'  DC {dc:+.3f}  {f}')
print(f'{len(files)} files, {len(bad)} with |DC| > {LIMIT}')
sys.exit(1 if bad else 0)
