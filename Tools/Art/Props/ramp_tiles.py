"""Solid ramp tiles (Dec 2026): 16x16, cut from the existing wall tiles along the diagonal so they tile with them.
  Room_LeafRampUp / Room_LeafRampDown  from Canopy_LeafWall (light leafy rim)
  Room_BarkRampUp / Room_BarkRampDown  from Canopy_BarkPillar (bark rim)
"Up" rises to the right (filled below the bottom-left -> top-right diagonal); "Down" is its mirror.
Run: python3 ramp_tiles.py <project>/Assets/_Project/Art/Canopy/Tiles   (needs Pillow)"""
import os, sys
from PIL import Image

RIMS = {  # (2-pixel rim, the pixel under it)
    'Leaf': ('Canopy_LeafWall', (140, 197, 90, 255), (79, 138, 60, 255)),
    'Bark': ('Canopy_BarkPillar', (156, 112, 68, 255), (58, 38, 24, 255)),
}


def ramp(src):
    out = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    for x in range(16):
        top = 15 - x                      # first filled row (y down) in this column
        for y in range(top, 16):
            out.putpixel((x, y), src.getpixel((x, y)))
    return out


def rim(img, light, dark):
    for x in range(16):
        top = 15 - x
        img.putpixel((x, top), light)
        if top + 1 < 16: img.putpixel((x, top + 1), light)
        if top + 2 < 16: img.putpixel((x, top + 2), dark)
    return img


if __name__ == '__main__':
    folder = sys.argv[1]
    for name, (src_name, light, dark) in RIMS.items():
        src = Image.open(os.path.join(folder, src_name + '.png')).convert('RGBA')
        up = rim(ramp(src), light, dark)
        up.save(os.path.join(folder, f'Room_{name}RampUp.png'))
        up.transpose(Image.FLIP_LEFT_RIGHT).save(os.path.join(folder, f'Room_{name}RampDown.png'))
    print('ok')
