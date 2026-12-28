"""Draws the small ground details that GroundScatter.cs spreads over each stage.

    python Tools/PixelFX/make_ground_details.py [--sheet preview.png]

Output: Resources/CombatFX/GroundDetails.png, 8 details of 16x16 per row, one row per stage.
Colours stay close to the ground: nothing here may look like a gem (blue), a warning (orange) or a pickup.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Resources/CombatFX/GroundDetails.png"
sheet = Image.new('RGBA', (128, 64), (0, 0, 0, 0))
hexa = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def cell(row, col):
    img = Image.new('RGBA', (16, 16), (0, 0, 0, 0)); return img, ImageDraw.Draw(img), lambda: sheet.paste(img, (col * 16, row * 16))


def blades(row, col, dark, mid, light, stems):
    """Tuft: each stem is (foot x, tip x, height)."""
    img, d, done = cell(row, col)
    for foot, tip, h in stems: d.line([foot + 1, 14, tip + 1, 14 - h], fill=hexa(dark))
    for foot, tip, h in stems: d.line([foot, 14, tip, 14 - h], fill=hexa(mid)); img.putpixel((tip, 14 - h), hexa(light))
    done()


def pebbles(row, col, dark, mid, light, stones):
    img, d, done = cell(row, col)
    for x, y, w, h in stones:
        d.rounded_rectangle([x, y, x + w, y + h], 2 if min(w, h) > 3 else 1, fill=hexa(mid), outline=hexa(dark))
        d.line([x + 1, y + 1, x + w - 2, y + 1], fill=hexa(light))
    done()


def flowers(row, col, stem, petal, heart, spots):
    img, d, done = cell(row, col)
    for x, y, foot in spots:
        d.line([x, y, x, foot], fill=hexa(stem)); img.putpixel((x + 1, foot - 1), hexa(stem))
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)): img.putpixel((x + dx, y + dy), hexa(petal))
        img.putpixel((x, y), hexa(heart))
    done()


def pixels(row, col, colours, art):
    img, d, done = cell(row, col); top = 15 - len(art)
    for y, line in enumerate(art):
        for x, c in enumerate(line):
            if c != '.': img.putpixel((x + (16 - len(line)) // 2, top + y), hexa(colours[c]))
    done()


TUFT = ((5, 2, 5), (7, 6, 8), (9, 11, 6), (10, 13, 3)); LOW = ((4, 2, 3), (7, 7, 5), (10, 13, 3)); REED = ((5, 4, 10), (8, 9, 12), (10, 12, 8))
MUSHROOM = ("..kkkk..", ".krrhrk.", "krhrrrrk", "kkkkkkkk", "..kwwk..", "..kwwk..", "...kk...")
TWIG = ("k.......k..", ".bk....b...", "..bbkkb..k.", "....bbbbbb.", "......k....")
CRACK = ("k..........", ".kk.....k..", "...kkk.k...", "......kk...", ".......kkk.", "..........k")
BONE = ("ww......ww.", "wwwwwwwwwwk", ".kkkkkkkkww", "........ww.")
SHARD = ("..k...", ".klk..", ".klmk.", "klmmk.", "klmdk.", ".kkkk.")
LEAF = ("..kkk.", ".kllmk", "klmmmk", ".kkkk.")

# 0 Mire Fen: olive grass and brown earth
blades(0, 0, '4B5528', '6F7A35', 'A3A650', TUFT); blades(0, 1, '4B5528', '7C8639', 'B0A94F', LOW); blades(0, 2, '474A24', '6A6B2E', '8C6A35', REED)
pebbles(0, 3, '4C4A42', '7B776A', '9F9B88', ((3, 9, 6, 5), (10, 11, 4, 3))); pebbles(0, 4, '4C4A42', '86806F', 'A9A491', ((5, 10, 5, 4),))
flowers(0, 5, '56612C', 'E6E0C4', 'C9A94E', ((5, 7, 13), (10, 9, 14))); flowers(0, 6, '56612C', 'B79CC0', 'E6E0C4', ((4, 9, 14), (8, 6, 13), (12, 10, 14)))
pixels(0, 7, {'k': '3B2B22', 'r': '9A6A48', 'h': 'C49B6C', 'w': 'CDBD98'}, MUSHROOM)
# 1 Venom Hollow: deep green and dark soil
blades(1, 0, '1C3A24', '34633A', '5B8F4D', TUFT); blades(1, 1, '1C3A24', '3B6E40', '6B9C55', LOW); blades(1, 2, '1C3A24', '2F5B3B', '7A9A4C', REED)
pebbles(1, 3, '26302A', '4C5A50', '6C7C6B', ((3, 9, 6, 5), (10, 11, 4, 3))); pixels(1, 4, {'k': '241C16', 'b': '4E3B2B'}, TWIG)
flowers(1, 5, '2B5233', '8E79A8', 'CDBFD8', ((5, 7, 13), (10, 9, 14))); pixels(1, 6, {'k': '1B1A20', 'r': '5F4A72', 'h': '9479A6', 'w': 'A9A08D'}, MUSHROOM)
pixels(1, 7, {'k': '1C3A24', 'l': '6B9C55', 'm': '3B6E40'}, LEAF)
# 2 Frozen Bastion: snow, grey stone, dry stalks
pebbles(2, 0, '8FA5BF', 'C3D3E6', 'EDF4FB', ((2, 9, 9, 5),)); pebbles(2, 1, '8FA5BF', 'CBD9EA', 'F3F8FD', ((3, 10, 5, 4), (9, 11, 5, 3)))
pebbles(2, 2, '4D5B6E', '7E8DA0', 'A9B7C6', ((3, 9, 6, 5), (10, 11, 4, 3))); pebbles(2, 3, '4D5B6E', '8896A8', 'B5C2D0', ((5, 10, 5, 4),))
blades(2, 4, '6B6A62', '8F8770', 'C9BE9B', LOW); pixels(2, 5, {'k': '4A3B34', 'b': '6E5A4C'}, TWIG); blades(2, 6, '5E6A66', '7C8A80', 'DCE7F0', TUFT)
pixels(2, 7, {'k': '9DB2CB'}, CRACK)
# 3 Eclipse Sanctum: indigo stone
pixels(3, 0, {'k': '191B30'}, CRACK); pixels(3, 1, {'k': '1D1F36'}, CRACK[::-1]); pebbles(3, 2, '1B1D33', '3F4467', '5E648C', ((3, 9, 6, 5), (10, 11, 4, 3)))
pebbles(3, 3, '1B1D33', '484D73', '6A709A', ((5, 10, 5, 4),)); pixels(3, 4, {'k': '4A465C', 'w': '8D889C'}, BONE)
pixels(3, 5, {'k': '1B1530', 'l': '7F6AA8', 'm': '57447D', 'd': '3C2E5B'}, SHARD); blades(3, 6, '1F2138', '3C4060', '6B6890', LOW)
pebbles(3, 7, '1B1D33', '3A3F60', '575D84', ((2, 11, 3, 3), (7, 9, 4, 3), (11, 12, 3, 2)))
sheet.save(OUT)
if '--sheet' in sys.argv:
    prev = Image.new('RGBA', (128, 64))
    for r, c in enumerate(('80844A', '2B5A38', 'B4CCE6', '2A2D4C')): prev.paste(hexa(c), (0, r * 16, 128, r * 16 + 16))
    prev.alpha_composite(sheet); prev.resize((1024, 512), Image.NEAREST).save(sys.argv[sys.argv.index('--sheet') + 1])
print('drew 32')
