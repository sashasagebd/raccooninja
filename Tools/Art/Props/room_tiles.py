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
PAL.update({'r': ('#b08850', 255), 'R': ('#7a5a30', 255), 'b': ('#d9b47a', 255), 'B': ('#a07a46', 255), 'h': ('#f3dca8', 255), 'k': ('#6b4a28', 255)})
png(os.path.join(out, 'Room_Rope.png'), build(ROPE), 16, 16)
png(os.path.join(out, 'Room_Plank.png'), build(PLANK), 16, 16)
