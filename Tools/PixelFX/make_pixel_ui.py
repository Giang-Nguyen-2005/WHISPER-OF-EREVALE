"""Draws the UI frames, buttons and bars in one style: dark navy, antique gold trim, stepped shading, no gradients.

    python Tools/PixelFX/make_pixel_ui.py [--sheet contact.png]

Output: Art/UI/PixelHud. Borders for slicing are in BORDERS here and in PixelArtImporter.cs, which imports
the files and points the GothicUIKit asset at them. One pixel is 4/3 UI units, two screen pixels at 1080p.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Art/UI/PixelHud"
hexa = lambda h, a=255: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (a,)
INK, NAVY = hexa("#0B0E14"), [hexa(c) for c in ("#2C4152", "#1E2E3C", "#17232F", "#111A24")]
GOLD = [hexa(c) for c in ("#FFE9A8", "#E3B45C", "#A97836", "#6B4726")]
MADE = []


def box(w, h, fill, light, dark, name=None, cut=2):
    """Ink outline with cut corners, one-pixel trim lit from above, flat fill."""
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w - 1, h - 1], fill=INK)
    d.rectangle([1, 1, w - 2, h - 2], fill=dark)
    d.line([1, 1, w - 2, 1], fill=light); d.line([1, 1, 1, h - 2], fill=light)
    d.rectangle([2, 2, w - 3, h - 3], fill=INK)
    d.rectangle([3, 3, w - 4, h - 4], fill=fill)
    for x, y in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)): img.putpixel((x, y), (0, 0, 0, 0))
    if cut > 1:  # a notched corner: trim steps in by one pixel
        for sx, sy in ((0, 0), (1, 0), (0, 1), (1, 1)):
            at = lambda x, y: (w - 1 - x if sx else x, h - 1 - y if sy else y)
            for p in ((1, 0), (0, 1)): img.putpixel(at(*p), (0, 0, 0, 0))
            img.putpixel(at(1, 1), INK); img.putpixel(at(2, 2), dark if sx or sy else light)
    return img


def save(name, img): OUT.mkdir(parents=True, exist_ok=True); img.save(OUT / (name + '.png')); MADE.append((name, img))


def panel():
    img = box(40, 40, NAVY[2], GOLD[1], GOLD[2]); d = ImageDraw.Draw(img)
    d.rectangle([5, 5, 34, 34], outline=NAVY[1]); d.line([6, 3, 33, 3], fill=NAVY[1])
    for x, y in ((5, 5), (33, 5), (5, 33), (33, 33)):  # studs
        d.rectangle([x - 1, y - 1, x + 2, y + 2], fill=INK); d.rectangle([x, y, x + 1, y + 1], fill=GOLD[1]); img.putpixel((x, y), GOLD[0])
    save('Panel', img)


def button(name, top, fill, low, light, dark, sunk=False):
    img = box(20, 20, fill, light, dark); d = ImageDraw.Draw(img)
    if sunk: d.line([3, 3, 16, 3], fill=low); d.line([3, 4, 16, 4], fill=low)
    else: d.line([3, 3, 16, 3], fill=top); d.rectangle([3, 15, 16, 16], fill=low)
    save(name, img)


def bar():
    img = box(14, 14, hexa("#10151D"), GOLD[1], GOLD[3], cut=2); d = ImageDraw.Draw(img); d.line([3, 3, 10, 3], fill=INK); save('BarFrame', img)
    fill = Image.new('RGBA', (4, 8))  # greyscale steps, tinted by the bar's colour
    for y, v in enumerate((255, 255, 214, 214, 214, 168, 168, 128)):
        for x in range(4): fill.putpixel((x, y), (v, v, v, 255))
    save('BarFill', fill)


def rest():
    pill = box(20, 20, NAVY[3], GOLD[2], GOLD[3]); save('Pill', pill)
    key = box(14, 14, NAVY[1], GOLD[1], GOLD[2], cut=1); d = ImageDraw.Draw(key); d.line([3, 3, 10, 3], fill=NAVY[0]); d.rectangle([1, 11, 12, 12], fill=GOLD[3]); save('Keycap', key)
    slot = box(40, 40, NAVY[3], GOLD[1], GOLD[2]); d = ImageDraw.Draw(slot); d.rectangle([3, 3, 36, 4], fill=INK); d.rectangle([3, 35, 36, 36], fill=NAVY[2]); save('Slot', slot)
    glow = Image.new('RGBA', (44, 44), (0, 0, 0, 0)); d = ImageDraw.Draw(glow)
    d.rectangle([1, 1, 42, 42], outline=(255, 255, 255, 255)); d.rectangle([0, 0, 43, 43], outline=(255, 255, 255, 110))
    for x in (0, 43):
        for y in (0, 43): glow.putpixel((x, y), (0, 0, 0, 0))
    save('SlotGlow', glow)
    div = Image.new('RGBA', (161, 9), (0, 0, 0, 0)); d = ImageDraw.Draw(div)
    for x in range(161):
        far = abs(x - 80)
        if far > 60 and (x % 2 or far > 74 and x % 4): continue
        div.putpixel((x, 4), GOLD[1] if far < 40 else GOLD[2])
    d.polygon([(80, 0), (84, 4), (80, 8), (76, 4)], fill=GOLD[1], outline=GOLD[2]); d.rectangle([79, 3, 81, 5], fill=GOLD[0])
    for x in (62, 98): d.polygon([(x, 2), (x + 2, 4), (x, 6), (x - 2, 4)], fill=GOLD[1])
    save('Divider', div)
    crest = Image.new('RGBA', (300, 48), (0, 0, 0, 0)); d = ImageDraw.Draw(crest)
    d.polygon([(8, 23), (24, 4), (275, 4), (291, 23), (275, 43), (24, 43)], fill=NAVY[3])
    for y, a, b in ((4, 24, 275), (43, 24, 275)): d.line([a, y, b, y], fill=GOLD[1]); d.line([a + 8, y + (3 if y < 20 else -3), b - 8, y + (3 if y < 20 else -3)], fill=GOLD[3])
    for s in (0, 1):
        m = lambda x: 299 - x if s else x
        d.line([m(24), 4, m(8), 23], fill=GOLD[1]); d.line([m(8), 23, m(24), 43], fill=GOLD[2])
        d.polygon([(m(8), 19), (m(12), 23), (m(8), 27), (m(4), 23)], fill=GOLD[1], outline=INK)
    d.polygon([(150, 0), (154, 4), (150, 8), (146, 4)], fill=GOLD[0], outline=GOLD[2])
    save('Crest', crest)


if __name__ == '__main__':
    panel()
    button('Button', NAVY[0], NAVY[1], NAVY[2], GOLD[1], GOLD[2])
    button('ButtonHover', hexa("#4C6C82"), hexa("#2F4B5E"), NAVY[1], GOLD[0], GOLD[1])
    button('ButtonPressed', NAVY[1], NAVY[2], NAVY[3], GOLD[2], GOLD[3], True)
    button('ButtonDisabled', hexa("#262B32"), hexa("#20252C"), hexa("#1A1F25"), hexa("#565A5E"), hexa("#3B3F44"))
    button('Primary', GOLD[0], hexa("#DBA84C"), hexa("#B57F35"), GOLD[0], GOLD[2])
    button('PrimaryHover', hexa("#FFF6D2"), hexa("#F3C868"), hexa("#D29B45"), hexa("#FFF6D2"), GOLD[1])
    button('PrimaryPressed', GOLD[1], hexa("#B57F35"), hexa("#8C5F2A"), GOLD[1], GOLD[3], True)
    bar(); rest()
    if '--sheet' in sys.argv:
        s = Image.new('RGBA', (1300, 700), (70, 80, 60, 255)); x = y = 10; r = 0
        for _, i in MADE:
            b = i.resize((i.width * 4, i.height * 4), Image.NEAREST)
            if x + b.width > 1290: x, y, r = 10, y + r + 10, 0
            s.alpha_composite(b, (x, y)); x += b.width + 10; r = max(r, b.height)
        s.crop((0, 0, 1300, y + r + 10)).save(sys.argv[sys.argv.index('--sheet') + 1])
    print('drew', len(MADE))
