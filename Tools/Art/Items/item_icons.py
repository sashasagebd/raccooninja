"""Placeholder item icons (Nov 29): one 16x16 PNG per item, named after the item's file id (Upgrade_<id> → <id>.png).
Each icon is a 12x12 drawing (centered, outlined) in a shared palette. Build Upgrade Items puts them on the items
(Upgrade.icon); the item cards, pickups and totem pop-ups show them.
Run: python3 item_icons.py <out dir> [preview.png]   (out dir = Assets/_Project/Art/Items)"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Enemies'))
from enemies import png, hexrgb, outline, merge

PAL = {'k': '#2a2838', 'K': '#4a4660', 'w': '#f3f0e0', 's': '#c4c9d6', 'S': '#7d8295', 'b': '#9a6838', 'B': '#5e3c1f',
       'y': '#ffd25a', 'Y': '#fff3b0', 'r': '#d0472f', 'R': '#f08a4a', 'g': '#5fa040', 'G': '#a6d86a', 'c': '#5fb8d8',
       'C': '#c8f0fa', 'p': '#8a5ab8', 'P': '#c9a0ee', 'n': '#e98aa6', 'e': '#8a8f9c', 'E': '#5a5e6a', 'm': '#e6e4ff',
       'a': '#e0a040', 'A': '#a86a20', 'o': '#191a22'}

PAW = ["..KK....KK..", "..KK....KK..", "KK..KKKK..KK", "KK..KKKK..KK", "....KnnK....", "...KnnnnK...",
       "..KnnnnnnK..", "..KnnnnnnK..", "...KnnnnK...", "....KKKK...."]

ICONS = {
 'SharpClaws': [".......s....", "......sS..s.", "..s..sS..sS.", ".sS..sS.sS..", ".sS.sS..sS..", "sS..sS.sS...",
                "sS..sS.sS...", "sS..sS.sS...", "bb..bb.bb...", "BbbbBbbBb...", ".BBBBBBBB...", "............"],
 'LongClaws': ["...........s", "..........sS", ".........sS.", "....s...sS..", "...sS..sS...", "..sS..sS....",
               "..sS.sS.....", ".sS..sS.....", ".sS.sS......", "bbbbbb......", "BBBBB.......", "............"],
 'BottleShard': [".....G......", "....GgG.....", "....GgC.....", "...GggCG....", "...GggCg....", "..GggCggG...",
                 "..GgCggg....", ".GggCgggG...", ".Gggggggg...", "..Gggggg....", "...GgggG....", "............"],
 'QuickPaws': ["......KK..KK", "......KK..KK", "w...KK.KK.KK", ".w..KK.KKKK.", "ww....KnnK..", "....KnnnnK..",
               "ww.KnnnnnnK.", "...KnnnnnnK.", ".w..KnnnnK..", "....KKKKK...", "............", "............"],
 'CoffeeBean': ["....BBBB....", "...BbbbbB...", "..BbbBbbbB..", "..BbbbBbbB..", ".BbbbbBbbbB.", ".BbbbbBbbbB.",
                ".BbbbBbbbbB.", ".BbbbBbbbbB.", "..BbbBbbbB..", "..BbbbBbbB..", "...BbbbbB...", "....BBBB...."],
 'HeavyPaws': PAW[:8] + ["...SSSSSS...", "..SssssssS..", ".SsssssssSS.", ".SSSSSSSSSS."],
 'TrashLidArmor': ["............", "....SSSS....", "....S..S....", "..ssssssss..", ".sSsssssSss.", "sSsSsSsSsSss",
                   "ssssssssssss", "sSsSsSsSsSss", ".SSSSSSSSSS.", "............", "............", "............"],
 'RipePersimmon': [".....g......", "...gGgGg....", "..gGgggGg...", "...RRRRR....", "..RRrrrRR...", ".RRrrrrrRR..",
                   ".RrrRrrrrR..", ".RrRrrrrrR..", ".RrrrrrrrR..", "..RrrrrrR...", "...RRRRR....", "............"],
 'Whetstone': ["..........Y.", ".........YyY", "..........Y.", "...s........", "..eeeeeeee..", ".eEEEEEEEEe.",
               "eEeeeeeeeeEe", "eEEEEEEEEEEe", ".eeeeeeeeee.", "............", "............", "............"],
 'ThickFur': ["....e..e....", "...ee.ee..e.", "..eEe.eE.ee.", "..eEeeeEeEe.", ".eEEEeEEEEe.", ".eEEEEEEEEe.",
              "eEEwEEEwEEEe", "eEEEEEEEEEEe", ".eEEEEEEEEe.", "..eeeeeeee..", "............", "............"],
 'ShadowDash': ["............", "........KK..", ".......KkkK.", "pp.....KkkK.", ".ppP..KkkK..", "..pPPKkkkK..",
                ".ppP..KkK...", "pp...Kk.Kk..", ".....K...K..", "............", "............", "............"],
 'FleetFeet': ["........KK.K", ".......K..K.", "w.......KnK.", ".w.....KnnK.", "ww...KK.KK..", "....K..K....",
               "ww...KnK....", "....KnnK....", ".w..........", "............", "............", "............"],
 'SmokeTrail': ["......ee....", "....eeEEe...", "...eEEeeEe..", "..eEeeeeEe..", "...eeEEe....", "w.....ee....",
                ".w..ee......", "ww.eEEe.....", "...eEeEe....", "....eee.....", "............", "............"],
 'PhantomStep': ["....mmmm....", "...mmmmmm...", "..mmkmmkmm..", "..mmkmmkmm..", "..mmmmmmmm..", "..mmmKKmmm..",
                 "..mmmmmmmm..", "..mmmmmmmm..", "..mmmmmmmm..", "..m.mm.mm.m.", "............", "............"],
 'CloudStep': ["....CCC.....", "..CCcccCC...", ".CcccccccC..", "CcccccccccC.", ".CCCCCCCCC..", "............",
               "....KK......", "...KnnK.....", "...KnnK.....", "....KK......", "...w..w.....", "..w....w...."],
 'Shockwave': ["............", "...cccccc...", "..c......c..", ".c..CCCC..c.", "c..C....C..c", "c.C..KK..C.c",
               "c.C..KK..C.c", "c..C....C..c", ".c..CCCC..c.", "..c......c..", "...cccccc...", "............"],
 'SpringyTail': ["..S.........", ".SsS........", ".SsS........", "..SSS.......", ".SsssS......", "..SSS.......",
                 ".SsssS......", "..SSS.KKeeKK", ".SsssSKeeKKe", "..SSS.KKeeKK", "............", "............"],
 'HeelDrop': ["....KKK.....", "....KKK.....", "....KKK.....", "....KKK.....", "....KKKK....", "....KKKKKKK.",
              "....KnnnnnK.", "...........", "..y..y..y...", "...yyyyy....", "..y..y..y...", "............"],
 'WhirlwindGuard': ["....cccc....", "..cc....c...", ".c...CC..c..", "c...C..C..c.", "c..C..c.C.c.", "c..C.c..C..c",
                    ".c.C..cC...c", ".c..CC....c.", "..c......c..", "...cccccc...", "............", "............"],
 'MirrorShell': ["...cccccc...", "..cCCCCCCc..", ".cCwwCCCCCc.", ".cCwCCCcCCc.", "cCCCCCcCCCCc", "cCCCCcCCCCCc",
                 "cCCCcCCCCCCc", ".cCCCCCCCCc.", "..cccccccc..", ".SS.SSSS.SS.", "............", "............"],
 'CounterStance': ["......s.....", ".....sS.....", "..c..sS..c..", ".c...sS...c.", "c....sS....c", "c....sS....c",
                   "c....sS....c", ".c..ySSy..c.", "..c..bb..c..", ".....bb.....", ".....BB.....", "............"],
 'DuelistRibbon': ["............", "rr........rr", "rRr..rr..rRr", "rRRrrRRrrRRr", ".rRRRrrRRRr.", "..rrRRRRrr..",
                   "....rRRr....", "...rr..rr...", "..rr....rr..", ".rr......rr.", "............", "............"],
 'MeteorDive': ["Y...........", ".Y...Y......", "..R...Y.....", "...R...R....", "....RYRR....", ".....RYYRR..",
                "......RYYYR.", "......RYYYR.", ".......RYYR.", "........RR..", "............", "............"],
 'BouncyBones': ["......c.c...", ".....c...c..", "....c.....c.", "............", ".ww......ww.", "wwww....wwww",
                 ".wwwwwwwwww.", ".wwwwwwwwww.", "wwww....wwww", ".ww......ww.", "............", "............"],
 'AcornStash': ["....y.......", "...y........", "...B........", "..BbBbB.....", ".BbBbBbB....", ".BBBBBBB....",
                "..aaaaa..BbB", "..aAaaa.BBBB", "..aaaaa..aa.", "...aaa...aa.", "....a.......", "............"],
 'GliderLeaf': ["........gG..", "......ggGG..", "....ggGGGg..", "...gGGGgGg..", "..gGGGgGGg..", ".gGGgGGGg...",
                ".gGgGGGg....", "gGgGGGg.....", "ggGGgg......", "g.gg........", "g...........", "............"],
 'GrapplingTail': ["......ssss..", ".....s....s.", "..........sS", "......KK..s.", ".....KeeKs..", "....KeeKK...",
                   "...KKeeK....", "..KeeKK.....", ".KeeKK......", "KKeK........", "eK..........", "............"],
 'WallClingClaws': ["bbbbB.......", "BBBBB.......", "bbBbbs......", "BBBBBsS.....", "bbbbbsSs....", "BBBBBsSsS...",
                    "bbBbbsSsS...", "BBBBB.KKK...", "bbbbB.KnK...", "BBBBB..K....", "bbBbb.......", "BBBBB......."],
 'MomentumSandals': ["............", "........ww..", "......wwww..", "w.....www...", ".w..........", "ww...bbbbb..",
                     "...bbbbbbbb.", ".w.bBBBBBBBb", "...bbbbbbbbb", "............", "............", "............"],
 'FireflyJar': ["...bbbbbb...", "...BBBBBB...", "..CC....CC..", ".CC......CC.", ".C...Y....C.", ".C..YyY...C.",
                ".C...Y....C.", ".C.......wC.", ".CC.....wCC.", "..CCCCCCCC..", "............", "............"],
 'MagpieEye': ["....kkkk....", "..kkkkkkkk..", ".kkwwwwkkkk.", "kkwwkkwwkkkS", "kkwkkYkwkkSS", "kkwwkkwwkkkS",
               ".kkwwwwkkkk.", "..kkkkkkkk..", "....kkkk....", "........y...", ".......yYy..", "........y..."],
 'GamblersDice': ["............", "..wwwwwwww..", ".wwwwwwwwwwe", ".wkwwwwwwkwe", ".wwwwwwwwwwe", ".wwwwkkwwwwe",
                  ".wwwwkkwwwwe", ".wwwwwwwwwwe", ".wkwwwwwwkwe", ".wwwwwwwwwwe", "..eeeeeeeee.", "............"],
 'ScoutsMap': ["............", ".aYYYYYYYYa.", ".aYYYYYYYYa.", ".aYbYYYYYYa.", ".aYYbYYrYrYa", ".aYYYbYYrYa.",
               ".aYYYYbrYrYa", ".aYYYYYYYYa.", ".aYYYYYYYYa.", ".aaaaaaaaaa.", "............", "............"],
 'KeenEyes': ["............", "............", "...KKKKKK...", ".KKwwwwwwKK.", "KwwwccccwwwK", "KwwcckkccwwK",
              "KwwcckkccwwK", "KwwwccccwwwK", ".KKwwwwwwKK.", "...KKKKKK...", "............", "............"],
 'InnerKi': ["....cccc....", "..ccCCCCcc..", ".cCCwwCCCCc.", ".cCwwCCCCCc.", "cCCwCCCCcCCc", "cCCCCCCcCCCc",
             "cCCCCCcCCCCc", "cCCCCcCCCCCc", ".cCCCCCCCCc.", ".cCCCCCCCCc.", "..ccCCCCcc..", "....cccc...."],
 'CounterSlash': ["...........s", "..........sS", "s........sS.", "Ss......sS..", ".Ss....sS...", "..Ss..sS....",
                  "...SssS.....", "....SS......", "...sSSs.....", "..bb..bb....", ".bb....bb...", "............"],
 'ExploitWeakness': ["....ssss....", "..ssSSSSss..", ".sSSSrSSSSs.", ".sSSSSrSSSs.", ".sSSSrSSSSs.", ".sSSrrSSSSs.",
                     "..sSSSrSSs..", "..sSSrSSSs..", "...sSSrSs...", "....sSSs....", ".....ss.....", "............"],
 'Scavenger': ["....b..b....", ".....bb.....", "....bBBb....", "...bbbbbb...", "..bbbbbbbb..", ".bbbbccbbbb.",
               ".bbbcCCcbbb.", ".bbbbccbbbb.", ".bbbbbbbbbb.", "..bbbbbbbb..", "...BBBBBB...", "............"],
 'ThornMantle': ["..g.....g...", "...g...g....", "....ggg.....", "g..gGGGg..g.", ".gggGGGggg..", "..gGGGGGg...",
                 ".gggGGGggg..", "g..gGGGg..g.", "....ggg.....", "...g...g....", "..g.....g...", "............"],
 'WallSlam': ["bbbbB.......", "BBBBB.......", "bbBbb..y....", "BBBBB.yYy...", "bbbbB..y..K.", "BBBBB....KKK",
              "bbBbb...KKnK", "BBBBB...KKK.", "bbbbB.......", "BBBBB.......", "............", "............"],
 'StaticWhiskers': ["......yy....", ".....yy.....", "....yy......", "...yyyyyy...", ".......yy...", "......yy....",
                    ".....yy.....", "w...yy....w.", ".ww.y...ww..", "...www.w....", "............", "............"],
 'EmberClaws': ["....r.......", "...rR..r....", "..rRR.rR....", "..rRYrRR....", "..rRYYRr....", "...rRRr.....",
                ".sS.sS.sS...", "sS.sS.sS....", "sS.sS.sS....", "bb.bb.bb....", "BBBBBBBB....", "............"],
 'SapClaws': [".....aa.....", "....aAAa....", "....aAAa....", ".....aa.....", "............", ".sS.sS.sS...",
              "sS.sS.sS....", "sS.sS.sS....", "aa.aa.aa....", "bbbbbbbb....", "BBBBBBBB....", "............"],
 'ClawWave': ["......cc....", "........cc..", "..........c.", "...........c", "...........c", "..sS.......c",
              ".sS.sS....c.", "sS.sS....c..", "sS.sS..cc...", "bb.bb.......", "BBBBB.......", "............"],
 'TempleBell': [".....bb.....", ".....bb.....", "....yyyy....", "...yYyyyy...", "...yYyyyy...", "..yYyyyyyy..",
                "..yYyyyyyy..", ".yYyyyyyyyy.", ".yyyyyyyyyy.", "AAAAAAAAAAAA", ".....AA.....", "............"],
 'Rummage': ["....y.......", "...yYy..s...", "....y..sS...", "..eeeeeeee..", ".eEEEEEEEEe.", "..eeeeeeee..",
             "..eEeEeEee..", "..eEeEeEee..", "..eEeEeEee..", "..eEeEeEee..", "..eeeeeeee..", "............"],
 'LanternMoth': ["............", ".PP......PP.", "PpPP....PPpP", "PpppP..PpppP", ".PpppPkPpppP", "..PPPPkPPPP.",
                 "...PppkppP..", "..PppPYPppP.", "..PPP.Y.PPP.", "......Y.....", "............", "............"],
 'KiBurst': [".....c......", ".....c......", "..c..C..c...", "...cCCCc....", "ccCCwwwCCcc.", "...cCwCc....",
             "..c.cCc.c...", "....cCc.....", ".....c......", ".....c......", "............", "............"],
 'WallRunnerWraps': ["..ww........", ".wwww.......", ".wSwww......", "..wwSww.....", "...wwwSw....", "....wwwwS...",
                     ".....wSwww..", "......wwwwS.", ".......wwww.", "........ww..", "............", "............"],
 'TailWhip': ["...cccc.....", "..c....c....", ".c..KKeeKK..", "c..KeeKKeeK.", "c..KK....eK.", ".c.......Ke.",
              "..c......eK.", "........KK..", ".......Ke...", "......KK....", "....eKe.....", "............"],
 'SmokeBombPouch': ["......y.....", ".....y......", ".....b......", "...kkKkk....", "..kKkkkkk...", ".kKkkkkkkk..",
                    ".kkkkkkkkk..", ".kkkkkkkkk..", "..kkkkkkk.ee", "...kkkkk.eEe", ".......eEee.", "........ee.."],
 'ThousandClaws': ["y....y....y.", ".y...y...y..", "..y..y..y...", "...yy.yy....", "yyy.....yyy.", "...yy.yy....",
                   "..y..y..y...", ".y...y...y..", "y....y....y.", "............", "............", "............"],
 'BambooSpear': ["...........s", "..........sS", ".........sSs", "........gS..", ".......gG...", "......gG....",
                 ".....Gg.....", "....gG......", "...gG.......", "..Gg........", ".gG.........", "gG.........."],
 'MoonMirror': ["...yyyyyy...", "..y......y..", ".y..mmmm..y.", "y..mmm.....y", "y.mmm......y", "y.mmm......y",
                "y.mmm......y", "y..mmm.....y", ".y..mmmm..y.", "..y......y..", "...yyyyyy...", "............"],
 'NineTails': ["P....P....P.", ".P...P...P..", "..P..P..P...", "pp.P.P.P.pp.", "..ppPPPpp...", "....ppp.....",
               "....pKp.....", "....KKK.....", "............", "............", "............", "............"],
 'CursedMask': ["..KKKKKKKK..", ".KKpKKKKpKK.", "KKKKKKKKKKKK", "KrrrKKKKrrrK", "KKrYKKKKYrKK", "KKKKKpKKKKKK",
                ".KKKKpKKKKK.", ".KKwKwKwKwK.", "..KwKwKwKK..", "...KKKKKK...", "....p..p....", "............"],
 'RippleCharm': ["......c.....", ".....cCc....", ".....cCc....", "......c.....", "............", "..cccccccc..",
                 ".c........c.", "c..cccccc..c", ".c........c.", "..cccccccc..", "............", "............"],
 # ---- Dec 2 batch
 'FirecrackerPelt': ["........Y...", ".......YyY..", "........b...", ".......b....", "....rrrr....", "...rRRRRr...",
                     "...rrrrrr...", "...ryyyyr...", "...rrrrrr...", "...rRRRRr...", "...rrrrrr...", "....rrrr...."],
 'DominoTile': ["...wwwwww...", "...wkwwkw...", "...wwwwww...", "...wkwwkw...", "...wwwwww...", "...KKKKKK...",
                "...wwwwww...", "...wkwwkw...", "...wwkkww...", "...wkwwkw...", "...wwwwww...", "............"],
 'RubberBand': ["............", "..RRRRRRRR..", ".R........R.", "R..........R", ".R........R.", "..RRRRRRRR..",
                "............", "c.....c.....", ".c...c.c....", "..c.c...c.c.", "...c.....c..", "............"],
 'SpiritJar': ["..G....C....", ".GmG..CmC...", "..G....C....", "...bbbbbb...", "....KKKK....", "...CmmmmC...",
               "..CmGmmGmC..", "..CmmmmmmC..", "..CmmGmmmC..", "..CmmmmmmC..", "...CCCCCC...", "............"],
 'TrophyFangs': ["b..........b", ".b........b.", "..bbbbbbbb..", "..w..ww..w..", "..w.wwww.w..", "..w.wwww.w..",
                 "...w.ww.w...", ".....ww.....", "......w.....", "............", "............", "............"],
 'TaikoDrum': ["y.........y.", ".y.......y..", "..y.....y...", "..wwwwwwww..", ".rwwwwwwwwr.", ".rrrrrrrrrr.",
               ".rRrRrRrRrr.", ".rrrrrrrrrr.", ".rRrRrRrRrr.", ".rrrrrrrrrr.", "..wwwwwwww..", "............"],
 'StampedeHorns': ["s..........s", "s..........s", "ws........sw", "ws........sw", ".wb......bw.", ".wwb....bww.",
                   "..wwbbbbww..", "...bBBBBb...", "...bBBBBb...", "....bbbb....", "............", "............"],
 'AmberCoffin': ["............", ".aaaaaaaaaa.", ".aYaaaaaaaa.", ".aYaaAAaaaa.", ".aaaAkkAaaa.", ".aaAkkkkAaa.",
                 ".aaAkkkkAaa.", ".aaaAkkAaaa.", ".aaakaakaaa.", ".aaaaaaaaaA.", ".AaaaaaaaaA.", ".AAAAAAAAAA."],
}

def build(rows):
    W = H = 16
    grid = [[None] * W for _ in range(H)]
    rows = [r.ljust(12, '.') for r in rows] + ['.' * 12] * (12 - len(rows))
    assert len(rows) == 12 and all(len(r) == 12 for r in rows), rows
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != '.': grid[y + 2][x + 2] = c
    m = merge(outline(grid, W, H), grid)
    return [[hexrgb(PAL[c]) + (255,) if c else (0, 0, 0, 0) for c in row] for row in m]

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    os.makedirs(out, exist_ok=True)
    for name, rows in ICONS.items():
        png(os.path.join(out, name + '.png'), build(rows), 16, 16)
    print(len(ICONS), 'icons written to', out)
    if len(sys.argv) > 2:  # contact sheet, 8 per row, 6x
        S, cols = 6, 8
        names = list(ICONS)
        rowsN = (len(names) + cols - 1) // cols
        Wp, Hp = cols * (16 * S + 6), rowsN * (16 * S + 6)
        sheet = [[(52, 50, 62, 255)] * Wp for _ in range(Hp)]
        for i, nm in enumerate(names):
            px = build(ICONS[nm]); ox, oy = (i % cols) * (16 * S + 6), (i // cols) * (16 * S + 6)
            for y in range(16):
                for x in range(16):
                    if px[y][x][3]:
                        for a in range(S):
                            for b in range(S): sheet[oy + y * S + a][ox + x * S + b] = px[y][x]
        png(sys.argv[2], sheet, Wp, Hp)
