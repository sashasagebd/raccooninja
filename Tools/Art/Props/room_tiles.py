"""Extra 16x16 paint tiles for hand-made rooms: Room_Sap.png (amber puddle) and Room_Mushroom.png (bounce cap)."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Enemies'))
from enemies import png, hexrgb
SAP = [
"................", "................", "................", "................",
"................", "................", "................", "................",
"................", "................", "...hh......h....", ".aaaaaaaaaaaaaa.",
"aaAaaaaaaAaaaaaa", "aaaaaAaaaaaaaAaa", "AaaaaaaaaaaaaaaA", ".AAAAAAAAAAAAAA.",
]
MUSH = [
"................", ".....cccccc.....", "...ccwccccwcc...", "..ccccccccccccc.", ".cccwccccccwcccc", ".cccccccccccccc.",
"CCCCCCCCCCCCCCCC", "................", "......ssss......", "......ssss......", "......sSss......", "......ssss......",
".....ssssss.....", "....ssssssss....", "...ssssssssss...", "..SSSSSSSSSSSS..",
]
PAL = {'a': ('#c98a2c', 200), 'A': ('#8f5a1a', 220), 'h': ('#f5d27a', 230),
       'c': ('#3fd0c8', 255), 'C': ('#2a8f8a', 255), 'w': ('#c8fff8', 255), 's': ('#e9dcc8', 255), 'S': ('#b8a88f', 255)}
def build(rows):
    return [[hexrgb(PAL[c][0]) + (PAL[c][1],) if c in PAL else (0, 0, 0, 0) for c in r] for r in rows]
out = sys.argv[1]
png(os.path.join(out, 'Room_Sap.png'), build(SAP), 16, 16)
png(os.path.join(out, 'Room_Mushroom.png'), build(MUSH), 16, 16)

# Lock spikes: full-height steel spikes with red tips on a dark base (only there while a room is locked)
LOCK = [
"..r....r....r...", "..r....r....r..r", ".rkr..rkr..rkr.r", ".kkk..kkk..kkk.k", ".kKk..kKk..kKk.k", "kkKkkkkKkkkkKkkk",
"kKKkkkKKkkkKKkkK", "kKKkkkKKkkkKKkkK", "KKKKkKKKKkKKKKkK", "KKKKKKKKKKKKKKKK", "dddddddddddddddd", "dDddddDddddDdddd",
"dddddddddddddddd", "DdddDddddDddddDd", "dddddddddddddddd", "DDDDDDDDDDDDDDDD",
]
PAL.update({'r': ('#e04848', 255), 'k': ('#d8dde8', 255), 'K': ('#8f96a8', 255), 'd': ('#4a2d17', 255), 'D': ('#2e1b0e', 255)})
png(os.path.join(out, 'Room_LockSpikes.png'), build(LOCK), 16, 16)

# Pogo orb: a glowing blue bubble (down-slash it to bounce)
ORB = [
"................", "......oooo......", "....ooccccoo....", "...occwwccccoo..", "..occwwcccccco..", "..occwcccccccco.",
".occcccccccccco.", ".occcccccccccco.", ".occcccccccccco.", ".occcccccccccCo.", "..occcccccccCco.", "..occcccccCCco..",
"...oocccCCCcoo..", "....ooccccoo....", "......oooo......", "................",
]
PAL.update({'o': ('#2a4f8f', 255), 'c': ('#66b8ff', 235), 'C': ('#3f86d8', 235), 'w': ('#e6f6ff', 255)})
png(os.path.join(out, 'Room_PogoOrb.png'), build(ORB), 16, 16)

# Rope: a twisted vine rope down the middle of the tile, seamless top to bottom
ROPE = [
"......rRr.......", "......rrR.......", ".......rrR......", ".......rRr......", "......rRr.......", "......rrR.......",
".......rrR......", ".......rRr......", "......rRr.......", "......rrR.......", ".......rrR......", ".......rRr......",
"......rRr.......", "......rrR.......", ".......rrR......", ".......rRr......",
]
# Jump-through plank: a light wooden board (top half of the tile), clearly not a leafy solid platform
PLANK = [
"bbbbbbbbbbbbbbbb", "BbhbbbbbbBbhbbbb", "bbbbbbBbbbbbbbbB", "BBBBBBBBBBBBBBBB",
".k..........k...", ".k..........k...", "................", "................",
"................", "................", "................", "................",
"................", "................", "................", "................",
]
# Dark outline on both sides so the rope reads against the light parallax backgrounds (and isn't mistaken for a
# background vine): o r R r o, the twist kept.
def outlined(row):
    i, j = row.index('r'), len(row.rstrip('.')) - 1      # first and last rope pixel
    return row[:i - 1] + 'o' + row[i:j + 1] + 'o' + row[j + 2:]
ROPE = [outlined(r) for r in ROPE]
PAL.update({'o': ('#2a1a0e', 255), 'r': ('#d4a868', 255), 'R': ('#8a6234', 255), 'b': ('#d9b47a', 255), 'B': ('#a07a46', 255), 'h': ('#f3dca8', 255), 'k': ('#6b4a28', 255)})
png(os.path.join(out, 'Room_Rope.png'), build(ROPE), 16, 16)
png(os.path.join(out, 'Room_Plank.png'), build(PLANK), 16, 16)

# Plain wood block: the Floor tile's wood with no grass on top (horizontal grain, tiles seamlessly)
WOOD = [  # the Floor tile's own wood grain (rows below its grass), extended to 16 rows
"mmmmmmmDDDDDmmmm", "mmmmmmmmmmmmmmmm", "mmmmmmmDDDDDDDDm", "mmmmDDDDDDDDmmmm", "mmmmmmLLmmmmmmmm", "mDDDmmmmmmmmmmmm",
"mmmmmmmmmmmmmmmm", "mmmmLLmmmmmmmmmm", "mmmmDDDDDDDDmmmm", "mmmmmmmmmmmmLLmm", "mmmmmmmmmmmmLLmm", "DDDDLLmmDDDDDDDD",
"mmmmmmmmmmmmmmmm", "mmDDDDDDmmmmmmmm", "mmmmmmmmmmLLmmmm", "mmmmmmmmDDDDDmmm",
]
PAL.update({'m': ('#5c3d24', 255), 'D': ('#3a2618', 255), 'L': ('#7d5634', 255)})  # the Floor tile's wood colors
png(os.path.join(out, 'Room_Wood.png'), build(WOOD), 16, 16)

# Log end: a log seen end-on (facing the player): bark corners, bark ring, alternating growth rings, pith and a crack
import math
LOG = []
for y in range(16):
    row = ''
    for x in range(16):
        r = math.hypot(x - 7.5, y - 7.5)
        if r > 7.6: ch = 'D'                       # bark filling the corners (keeps the block solid)
        elif r > 6.4: ch = 'B'                     # bark ring
        elif r < 1.2: ch = 'm'                     # pith
        else: ch = 'h' if int(r * 1.15) % 2 == 0 else 'L'
        if x == y + 1 and 2 <= x <= 7: ch = 'm'    # a radial crack
        row += ch
    LOG.append(row)
PAL.update({'B': ('#4a3020', 255), 'h': ('#a8794a', 255)})
png(os.path.join(out, 'Room_LogEnd.png'), build(LOG), 16, 16)

# Wind: faint air with two chevrons pointing UP (the tiles rotate it for down/left/right)
WIND = [
"aaaaaaaaaaaaaaaa", "aaaaaaawwaaaaaaa", "aaaaaawwwwaaaaaa", "aaaaawwaawwaaaaa", "aaaawwaaaawwaaaa", "aaaaaaaaaaaaaaaa",
"aaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaa", "aaaaaaawwaaaaaaa", "aaaaaawwwwaaaaaa", "aaaaawwaawwaaaaa",
"aaaawwaaaawwaaaa", "aaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaa",
]
PAL.update({'a': ('#bfe6ff', 40), 'w': ('#f0fbff', 170)})
png(os.path.join(out, 'Room_Wind.png'), build(WIND), 16, 16)

# Spike trap base: the wood block with an iron plate on top, slotted where the spikes come out
TRAP = [
"KKKKKKKKKKKKKKKK", "KsKKsKKsKKsKKsKK", "KKKKKKKKKKKKKKKK", "DDDDDDDDDDDDDDDD",
"mmmmmmmDDDDDmmmm", "mmmmmmmmmmmmmmmm", "mmmmmmmDDDDDDDDm", "mmmmDDDDDDDDmmmm", "mmmmmmLLmmmmmmmm", "mDDDmmmmmmmmmmmm",
"mmmmmmmmmmmmmmmm", "mmmmLLmmmmmmmmmm", "mmmmDDDDDDDDmmmm", "mmmmmmmmmmmmLLmm", "mmmmmmmmmmmmLLmm", "DDDDLLmmDDDDDDDD",
]
# Trap spikes (the part that shoots up): tall steel spikes, one full tile high, transparent between them
TRAPSPIKES = [  # sits on the trap's surface: empty space on top, spike bases at the bottom edge
"................", "................", "................", "................",
".r...r...r...r..", ".k...k...k...k..", ".k...k...k...k..", "kkk.kkk.kkk.kkk.", "kKk.kKk.kKk.kKk.", "kKk.kKk.kKk.kKk.",
"kKk.kKk.kKk.kKk.", "KKKkKKKkKKKkKKKk", "KKKkKKKkKKKkKKKk", "KKKKKKKKKKKKKKKK", "KKKKKKKKKKKKKKKK", "KKKKKKKKKKKKKKKK",
]
PAL.update({'K': ('#6f7480', 255), 's': ('#23252f', 255), 'k': ('#d8dde8', 255), 'r': ('#e04848', 255),
            'm': ('#5c3d24', 255), 'D': ('#3a2618', 255), 'L': ('#7d5634', 255)})
png(os.path.join(out, 'Room_SpikeTrap.png'), build(TRAP), 16, 16)
png(os.path.join(out, 'Room_TrapSpikes.png'), build(TRAPSPIKES), 16, 16)
