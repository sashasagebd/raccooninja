"""Live block tiles (Dec 2026), 16 px, built from the existing tiles so they sit with them:
  Room_CrumbleBark      Canopy_BarkPillar with pale cracks and a chipped edge (falls away when stood on)
  Room_FlipLeaf         16x8, the leaf platform recoloured golden with a central vein (flips when slashed)
  Room_ConveyorLeft/Right  Canopy_BranchFloor's wood under a strip of amber sap with chevrons
  Room_ThornBud         a red thorny bud (pogo off it 3 times)
Run: python3 block_tiles.py <project>/Assets/_Project/Art/Canopy/Tiles   (needs Pillow)"""
import os, sys
from PIL import Image


def crumble(bark):
    img = bark.copy()
    crack, chip = (205, 170, 120, 255), (0, 0, 0, 0)
    for (x, y) in [(3, 2), (4, 3), (4, 4), (5, 5), (5, 6), (6, 7), (10, 1), (10, 2), (11, 3), (11, 4), (12, 5),
                   (8, 9), (9, 10), (9, 11), (10, 12), (3, 11), (4, 12), (4, 13), (13, 10), (12, 11)]:
        img.putpixel((x, y), crack)
    for (x, y) in [(15, 15), (14, 15), (15, 14), (0, 15), (0, 14), (7, 15)]:   # chipped corners
        img.putpixel((x, y), chip)
    return img


def flip_leaf(leaf):
    img = Image.new('RGBA', leaf.size, (0, 0, 0, 0))
    for y in range(leaf.height):
        for x in range(leaf.width):
            r, g, b, a = leaf.getpixel((x, y))
            if a == 0: continue
            lum = (r * 0.3 + g * 0.59 + b * 0.11) / 255
            img.putpixel((x, y), (int(120 + 135 * lum), int(85 + 130 * lum), int(20 + 40 * lum), a))   # golden
    for x in range(1, 15):
        if img.getpixel((x, 2))[3]: img.putpixel((x, 2), (150, 100, 30, 255))                           # vein
    for x in (4, 8, 12):
        if img.getpixel((x, 1))[3]: img.putpixel((x, 1), (150, 100, 30, 255))
    return img


def conveyor(floor, direction):
    img = floor.copy()
    sap, light, dark = (226, 150, 40, 255), (255, 205, 100, 255), (160, 95, 20, 255)
    for y in range(0, 5):
        for x in range(16):
            img.putpixel((x, y), sap if y < 4 else dark)
    for cx in (3, 11):                                         # bold chevrons pointing the way it carries you
        for row, off in ((0, 0), (1, 1), (2, 1), (3, 0)):
            for t in (0, -1):
                x = cx + (off + t) * direction
                img.putpixel((x, row), dark)
    return img


def thorn_bud():
    img = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    out, red, pink, dark, thorn, stem = (40, 20, 25, 255), (200, 50, 70, 255), (240, 120, 140, 255), (130, 25, 45, 255), \
                                        (235, 225, 190, 255), (70, 120, 50, 255)
    for y in range(16):
        for x in range(16):
            dx, dy = x - 7.5, y - 8
            d = (dx / 4.6) ** 2 + (dy / 5.2) ** 2
            if d <= 1: img.putpixel((x, y), pink if dx < -1 and dy < -1 else red if d < 0.7 else dark)
    for (x, y) in [(7, 3), (8, 3), (7, 4), (8, 4)]: img.putpixel((x, y), pink)            # tip
    for x0, y0, dx, dy in [(3, 6, -1, -1), (12, 6, 1, -1), (2, 10, -1, 0), (13, 10, 1, 0), (5, 13, -1, 1), (10, 13, 1, 1),
                           (7, 2, 0, -1), (8, 2, 0, -1)]:                                    # thorns
        for k in range(2):
            x, y = x0 + dx * k, y0 + dy * k
            if 0 <= x < 16 and 0 <= y < 16: img.putpixel((x, y), thorn)
    for x in (6, 7, 8, 9): img.putpixel((x, 13), stem)                                      # sepals
    # outline
    src = img.copy()
    for y in range(16):
        for x in range(16):
            if src.getpixel((x, y))[3]: continue
            if any(0 <= x + a < 16 and 0 <= y + b < 16 and src.getpixel((x + a, y + b))[3] and src.getpixel((x + a, y + b)) != thorn
                   for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                img.putpixel((x, y), out)
    return img


if __name__ == '__main__':
    folder = sys.argv[1]
    L = lambda n: Image.open(os.path.join(folder, n + '.png')).convert('RGBA')
    crumble(L('Canopy_BarkPillar')).save(os.path.join(folder, 'Room_CrumbleBark.png'))
    flip_leaf(L('Canopy_LeafPlatform')).save(os.path.join(folder, 'Room_FlipLeaf.png'))
    conveyor(L('Canopy_BranchFloor'), -1).save(os.path.join(folder, 'Room_ConveyorLeft.png'))
    conveyor(L('Canopy_BranchFloor'), 1).save(os.path.join(folder, 'Room_ConveyorRight.png'))
    thorn_bud().save(os.path.join(folder, 'Room_ThornBud.png'))
    print('ok')
