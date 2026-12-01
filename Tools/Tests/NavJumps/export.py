#!/usr/bin/env python3
"""Export every room's tile grid for the jump audit (mock-ups from Tools/Rooms/rooms*.json, hand rooms from their
prefab YAML via hand_rooms.py). Writes `ROOM name W H` then H rows (top row first). Usage: python3 export.py > rooms.txt"""
import glob, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOMS = os.path.join(HERE, '..', '..', 'Rooms')
sys.path.insert(0, ROOMS)
from hand_rooms import HandRoom

out = []
# hand rooms: Finished and its subfolders (Dec 2026: Side, Unused)
hand = sorted(glob.glob(os.path.join(HERE, '..', '..', '..', 'Assets/_Project/Prefabs/Rooms/*/Finished/**/*.prefab'), recursive=True) +
              glob.glob(os.path.join(HERE, '..', '..', '..', 'Assets/_Project/Prefabs/RoomsV2/Hand/*.prefab')))
moved = {os.path.splitext(os.path.basename(p))[0] for p in hand}   # mock-ups moved to Finished: use the painted version
for f in ('rooms.json', 'rooms2.json'):
    for r in json.load(open(os.path.join(ROOMS, f))):
        if r.get('shelved') or r['name'] in moved: continue
        out.append((r['name'], r['rows']))
for p in hand:
    h = HandRoom(p)
    out.append((h.name, h.rows()))
for name, rows in out:
    print(f'ROOM {name} {len(rows[0])} {len(rows)}')
    for row in rows: print(row)
