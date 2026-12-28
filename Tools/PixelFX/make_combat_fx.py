"""Draws the combat effect sheets and the upgrade/skill icons, all by code so they can be regenerated.

    python Tools/PixelFX/make_combat_fx.py [--sheet contact.png]

Effects go to Resources/CombatFX as one row of square frames at 32 pixels per unit; icons are 32x32 and go to
Art/UI/Icons. Then run the Unity menu  Erevale/Art/Import Pixel Art  (or -executeMethod PixelArtImporter.Run).
Colours: red-orange danger, cyan Echo and dash, gold reward, green healing.
"""
import json, math, random, sys
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
FX, ICONS = ROOT / "Assets/_Game/Resources/CombatFX", ROOT / "Assets/_Game/Art/UI/Icons"
INK = (18, 13, 20, 255)
RAMPS = {  # light to dark
    'steel': ["#FFFDF2", "#D9DCE0", "#98A3B3", "#566176", "#2F374B"], 'gold': ["#FFF6CF", "#FFD66B", "#DF9A37", "#96591F", "#55301A"],
    'fire': ["#FFF4C2", "#FFC04D", "#F27B2C", "#B5381F", "#5E1B1D"], 'cyan': ["#F1FFFF", "#97F2F5", "#3FC2D3", "#1F7690", "#173F5B"],
    'ice': ["#FFFFFF", "#CFEBFF", "#86BEEC", "#4776B4", "#29406F"], 'storm': ["#FFFFFF", "#DAD7FF", "#9C95F2", "#5C50BE", "#312A70"],
    'violet': ["#F6E2FF", "#CE9BFA", "#9156D8", "#562A94", "#2C1750"], 'red': ["#FFE1D2", "#FF8F78", "#E0463F", "#96222F", "#4D1424"],
    'leather': ["#F2CF9C", "#C58C52", "#8F5B34", "#5B3522", "#351E1A"], 'dust': ["#EFE3C8", "#C9B796", "#978470", "#665851", "#3E3639"]}
RAMPS = {k: [tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for h in v] for k, v in RAMPS.items()}


def canvas(size): return Image.new('RGBA', (size, size), (0, 0, 0, 0))


def outline(img, color=INK):
    src, out = img.load(), img.copy()
    dst, (w, h) = out.load(), img.size
    for y in range(h):
        for x in range(w):
            if src[x, y][3] == 0 and any(0 <= x + a < w and 0 <= y + b < h and src[x + a, y + b][3] > 0 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                dst[x, y] = color
    return out


def save_row(name, frames):
    size = frames[0].size[0]
    sheet = Image.new('RGBA', (size * len(frames), size), (0, 0, 0, 0))
    for i, f in enumerate(frames): sheet.paste(f, (i * size, 0))
    FX.mkdir(parents=True, exist_ok=True); sheet.save(FX / (name + '.png')); return name, sheet


# ---- Effects
DIGITS = {'0': ".###. #...# #..## #.#.# ##..# #...# .###.", '1': "..#.. .##.. ..#.. ..#.. ..#.. ..#.. .###.", '2': ".###. #...# ....# ..##. .#... #.... #####",
          '3': "####. ....# ....# .###. ....# ....# ####.", '4': "#..#. #..#. #..#. ##### ...#. ...#. ...#.", '5': "##### #.... ####. ....# ....# #...# .###.",
          '6': ".###. #.... ####. #...# #...# #...# .###.", '7': "##### ....# ...#. ...#. ..#.. ..#.. ..#..", '8': ".###. #...# #...# .###. #...# #...# .###.",
          '9': ".###. #...# #...# .#### ....# ....# .###.", '+': "..... ..#.. ..#.. ##### ..#.. ..#.. .....", '-': "..... ..... ..... ##### ..... ..... .....",
          '!': "..#.. ..#.. ..#.. ..#.. ..#.. ..... ..#.."}


def digits():
    frames = []
    for rows in DIGITS.values():
        img = canvas(9)
        for y, row in enumerate(rows.split()):
            for x, c in enumerate(row):
                if c == '#': img.putpixel((x + 2, y + 1), (255, 255, 255, 255) if y < 4 else (214, 206, 206, 255))
        frames.append(outline(img))
    return save_row('Digits', frames)


def spark(name, ramp, seed, rays=6, size=20, reach=8, count=5):
    rng, c, frames = random.Random(seed), size // 2, []
    angles = [math.tau * i / rays + rng.uniform(-.35, .35) for i in range(rays)]
    lengths = [rng.uniform(.65, 1) * reach for _ in angles]
    for f in range(count):
        t, img = (f + 1) / count, canvas(size)
        d = ImageDraw.Draw(img)
        for a, length in zip(angles, lengths):
            r1, r0 = length * min(1, t * 1.5), length * max(0, t * 1.7 - .7)
            steps = int(max(1, r1 - r0))
            for s in range(steps + 1):
                r = r0 + (r1 - r0) * s / max(1, steps)
                shade = min(3, int((1 - s / max(1, steps)) * 2 + t * 2.2))
                x, y = int(c + math.cos(a) * r), int(c + math.sin(a) * r)
                if 0 <= x < size and 0 <= y < size and f < count - 1 or s % 2 == 0 and 0 <= x < size and 0 <= y < size: img.putpixel((x, y), ramp[shade])
        if f < 2:
            w = 3 - f
            d.rectangle([c - w, c - 1, c + w - 1, c], fill=ramp[1]); d.rectangle([c - 1, c - w, c, c + w - 1], fill=ramp[1]); d.rectangle([c - 1, c - 1, c, c], fill=ramp[0])
        frames.append(img)
    return save_row(name, frames)


def puff():
    rng, size, frames, ramp = random.Random(4), 28, [], RAMPS['dust']
    blobs = [(math.tau * i / 7 + rng.uniform(-.3, .3), rng.uniform(.7, 1.1), rng.uniform(2.6, 4)) for i in range(7)]
    for f in range(6):
        t, img = f / 5, canvas(size)
        d = ImageDraw.Draw(img)
        for shade, dx, dy, grow in ((3, 0, 1, 0), (1, 0, 0, -1), (0, -1, -1, -2.2)):
            for a, far, r in blobs:
                r = r * (1 - t * .75) + grow
                if r <= .4: continue
                x, y = 14 + math.cos(a) * (3 + 8 * t ** .6) * far + dx, 15 + math.sin(a) * (2 + 6 * t ** .6) * far - 4 * t + dy
                d.ellipse([round(x - r), round(y - r), round(x + r), round(y + r)], fill=ramp[min(4, shade + (1 if t > .5 else 0))])
        if f >= 4:  # breaks up in a checker pattern instead of fading smoothly
            for y in range(size):
                for x in range(size):
                    if (x + y) % 2 == 0 or f == 5 and x % 2: img.putpixel((x, y), (0, 0, 0, 0))
        frames.append(img)
    return save_row('DeathPuff', frames)


def glint(name, ramp):
    frames, size = [], 15
    for arm, core in ((1, 0), (3, 1), (6, 1), (4, 0), (2, 0)):
        img, c = canvas(size), 7
        for i in range(-arm, arm + 1):
            shade = 0 if abs(i) <= core else 1 if abs(i) < arm - 1 else 2
            img.putpixel((c + i, c), ramp[shade]); img.putpixel((c, c + i), ramp[shade])
        if core:
            for a, b in ((1, 1), (-1, 1), (1, -1), (-1, -1)): img.putpixel((c + a, c + b), ramp[1])
        frames.append(img)
    return save_row(name, frames)


def alert():
    img = canvas(14); d = ImageDraw.Draw(img); r = RAMPS['fire']
    d.rectangle([6, 1, 7, 8], fill=r[1]); d.rectangle([5, 1, 8, 5], fill=r[1]); d.rectangle([5, 1, 6, 4], fill=r[0]); d.rectangle([6, 6, 7, 8], fill=r[2]); d.rectangle([6, 11, 7, 12], fill=r[1])
    return save_row('Alert', [outline(img)])


# ---- Icons: 32x32, light from the upper left, one dark outline, three to five tones each.
def shaded(mask_draw, ramp, light=(-1, -1)):
    """Fills a shape with a mid tone, a lit rim on the light side and a shaded rim opposite."""
    mask = Image.new('L', (32, 32), 0); mask_draw(ImageDraw.Draw(mask)); m, img = mask.load(), canvas(32)
    inside = lambda x, y: 0 <= x < 32 and 0 <= y < 32 and m[x, y] > 0
    for y in range(32):
        for x in range(32):
            if not inside(x, y): continue
            tone = 2
            if not inside(x + light[0], y + light[1]): tone = 0
            elif not inside(x + 2 * light[0], y + 2 * light[1]): tone = 1
            elif not inside(x - light[0], y - light[1]): tone = 4
            elif not inside(x - 2 * light[0], y - 2 * light[1]): tone = 3
            img.putpixel((x, y), ramp[tone])
    return img


def stack(*layers):
    out = canvas(32)
    for layer in layers: out.alpha_composite(layer)
    return out


ICON_COLORS = {
    tuple(bytes.fromhex(src)): tuple(bytes.fromhex(dst))
    for src, dst in json.loads(Path(__file__).with_name('wa_palette.json').read_text(encoding='utf-8'))['icons'].items()
}


def icon(name, img):
    ICONS.mkdir(parents=True, exist_ok=True)
    img = outline(img)
    for y in range(img.height):
        for x in range(img.width):
            pixel = img.getpixel((x, y))
            if pixel[3] and pixel[:3] in ICON_COLORS:
                img.putpixel((x, y), ICON_COLORS[pixel[:3]] + pixel[3:])
    img.save(ICONS / (name + '.png'))
    return name, img


def dots(points, color, img=None):
    img = img or canvas(32)
    for x, y in points: img.putpixel((x, y), color)
    return img


def icons():
    R, out = RAMPS, []
    bolt = lambda ox=0, oy=0: (lambda d: d.polygon([(18 + ox, 2 + oy), (8 + ox, 17 + oy), (14 + ox, 17 + oy), (11 + ox, 29 + oy), (24 + ox, 12 + oy), (17 + ox, 12 + oy), (22 + ox, 2 + oy)], fill=255))
    # Power: a clenched gauntlet with a rising flare.
    fist = shaded(lambda d: (d.rounded_rectangle([7, 11, 24, 22], 3, fill=255)), R['steel'])
    d = ImageDraw.Draw(fist)
    for x in (12, 16, 20): d.line([x, 11, x, 16], fill=R['steel'][4])
    d.rectangle([7, 17, 17, 18], fill=R['steel'][4]); d.rectangle([8, 16, 16, 16], fill=R['steel'][1])
    cuff = shaded(lambda d: d.rectangle([10, 23, 22, 28], fill=255), R['gold'])
    flare = canvas(32); d = ImageDraw.Draw(flare)
    for x, h, c in ((9, 4, 2), (12, 7, 1), (16, 9, 0), (20, 7, 1), (23, 4, 2)): d.rectangle([x - 1, 10 - h, x, 8], fill=R['fire'][c])
    out.append(icon('Power', stack(flare, cuff, fist)))
    # Rapid fire: three rounds with speed lines.
    layers = []
    for i, y in enumerate((5, 13, 21)):
        x = 12 + (4 if i == 1 else 0)
        case = shaded(lambda d: d.rectangle([x, y, x + 6, y + 5], fill=255), R['gold'], (0, -1))
        tip = shaded(lambda d: d.polygon([(x + 7, y), (x + 10, y), (x + 13, y + 2), (x + 13, y + 3), (x + 10, y + 5), (x + 7, y + 5)], fill=255), R['steel'], (0, -1))
        line = canvas(32); dl = ImageDraw.Draw(line); dl.line([x - 8, y + 1, x - 3, y + 1], fill=R['fire'][1]); dl.line([x - 6, y + 4, x - 3, y + 4], fill=R['fire'][2])
        layers += [line, case, tip]
    out.append(icon('RapidFire', stack(*layers)))
    # Fleet foot: a winged boot.
    boot = shaded(lambda d: d.polygon([(12, 5), (20, 5), (20, 17), (27, 20), (28, 25), (11, 25), (12, 17)], fill=255), R['leather'])
    sole = shaded(lambda d: d.rectangle([10, 25, 28, 27], fill=255), R['steel'], (0, -1)); cuff = shaded(lambda d: d.rectangle([11, 4, 21, 8], fill=255), R['gold'], (0, -1))
    wing = shaded(lambda d: (d.polygon([(13, 18), (2, 8), (3, 13), (1, 13), (4, 17), (3, 18), (7, 20), (13, 21)], fill=255)), R['cyan'])
    out.append(icon('FleetFoot', stack(boot, sole, cuff, wing)))
    # Flame orbit: one ember core, two orbs on a ring.
    ring = canvas(32); d = ImageDraw.Draw(ring); d.ellipse([3, 7, 28, 24], outline=R['fire'][3], width=2)
    def orb(cx, cy, r):
        img = canvas(32); d = ImageDraw.Draw(img)
        for tone, k, o in ((3, r, 0), (2, r - 1, 0), (1, r - 2.2, -.6), (0, r - 3.6, -1)):
            if k > 0: d.ellipse([round(cx - k + o), round(cy - k + o), round(cx + k + o), round(cy + k + o)], fill=R['fire'][tone])
        return img
    tail = canvas(32); d = ImageDraw.Draw(tail); d.polygon([(12, 14), (15, 4), (17, 8), (20, 5), (20, 14)], fill=R['fire'][2]); d.polygon([(14, 13), (16, 8), (18, 13)], fill=R['fire'][1])
    out.append(icon('FlameOrbit', stack(ring, tail, orb(16, 16, 6), orb(5, 19, 4), orb(26, 11, 4))))
    # Storm.
    cloud = shaded(lambda d: (d.ellipse([3, 6, 15, 16], fill=255), d.ellipse([10, 2, 23, 15], fill=255), d.ellipse([18, 6, 29, 16], fill=255), d.rectangle([8, 10, 25, 16], fill=255)), R['storm'])
    b = shaded(lambda d: d.polygon([(17, 12), (10, 21), (15, 21), (12, 30), (23, 18), (17, 18), (21, 12)], fill=255), R['gold'])
    out.append(icon('Storm', stack(cloud, outline(b))))
    # Gravity well: a tight spiral around a dark core.
    img = canvas(32)
    for i in range(420):
        t = i / 420; a = t * math.tau * 1.15
        for arm in range(3):
            r = 11.5 * (1 - t) + 3; x, y = 15.5 + math.cos(a + arm * math.tau / 3) * r, 15.5 + math.sin(a + arm * math.tau / 3) * r * .86
            w = 1.0 * (1 - t) + .5
            tone = min(3, int(t * 1.8) + (0 if arm == 0 else 1))
            for yy in range(int(y - w), int(y + w) + 1):
                for xx in range(int(x - w), int(x + w) + 1):
                    if 0 <= xx < 32 and 0 <= yy < 32: img.putpixel((xx, yy), R['violet'][tone])
    d = ImageDraw.Draw(img); d.ellipse([11, 12, 20, 19], fill=R['violet'][4]); d.ellipse([13, 13, 18, 18], fill=INK); d.point([(13, 13), (14, 12)], fill=R['violet'][0])
    out.append(icon('Gravity', img))
    # Echo lance: a full-size spear on the diagonal with a cyan echo behind it.
    def spear(o, blade, shaft):
        s = shaded(lambda d: d.line([5 + o, 27, 20 + o, 12], fill=255, width=3), shaft)
        g = shaded(lambda d: d.polygon([(15 + o, 11), (18 + o, 9), (24 + o, 15), (21 + o, 17)], fill=255), R['gold'])
        h = shaded(lambda d: d.polygon([(18 + o, 11), (20 + o, 6), (min(31, 29 + o), 2), (26 + o, 12), (21 + o, 14)], fill=255), blade)
        return stack(s, g, h)
    echo = canvas(32); d = ImageDraw.Draw(echo)
    for off, tone in ((0, 3), (5, 2)): d.line([2 + off, 20 - off, 14 + off, 8 - off], fill=R['cyan'][tone], width=2); d.line([12 + off, 30 - off // 2, 25 + off // 2, 18 - off // 2], fill=R['cyan'][tone], width=2)
    out.append(icon('EchoLance', stack(echo, outline(spear(0, R['cyan'], R['leather'])))))
    # Toughness: a heart set in a shield.
    shield = shaded(lambda d: d.polygon([(4, 4), (16, 2), (27, 4), (27, 17), (22, 25), (16, 30), (15, 30), (9, 25), (4, 17)], fill=255), R['steel'])
    heart = shaded(lambda d: (d.ellipse([8, 8, 16, 16], fill=255), d.ellipse([15, 8, 23, 16], fill=255), d.polygon([(8, 13), (23, 13), (16, 22), (15, 22)], fill=255)), R['red'])
    out.append(icon('Toughness', stack(shield, outline(heart))))
    # Snow spirit.
    img = canvas(32); d = ImageDraw.Draw(img)
    for i in range(6):
        a = math.tau * i / 6 + math.pi / 6; ex, ey = 15.5 + math.cos(a) * 13, 15.5 + math.sin(a) * 13
        d.line([15.5, 15.5, ex, ey], fill=R['ice'][1], width=3)
        for side in (-.75, .75):
            bx, by = 15.5 + math.cos(a) * 8, 15.5 + math.sin(a) * 8
            d.line([bx, by, bx + math.cos(a + side) * 5, by + math.sin(a + side) * 5], fill=R['ice'][2], width=2)
    d.regular_polygon((15.5, 15.5, 5), 6, fill=R['ice'][3]); d.regular_polygon((15.5, 15.5, 3), 6, fill=R['ice'][0])
    out.append(icon('Snow', img))
    # Pin and Return ammo.
    pins = []
    for ox, oy in ((-6, -5), (0, 0), (6, 5)):
        pins += [shaded(lambda d: d.line([10 + ox, 21 + oy, 17 + ox, 14 + oy], fill=255, width=3), R['gold']), shaded(lambda d: d.polygon([(15 + ox, 13 + oy), (23 + ox, 8 + oy), (18 + ox, 16 + oy)], fill=255), R['steel'])]
    out.append(icon('PinShot', stack(*pins)))
    arc = canvas(32); d = ImageDraw.Draw(arc); d.arc([5, 5, 26, 26], 100, 350, fill=R['cyan'][3], width=5); d.arc([6, 6, 25, 25], 100, 350, fill=R['cyan'][2], width=3); d.arc([7, 7, 24, 24], 150, 320, fill=R['cyan'][0], width=1)
    head = shaded(lambda d: d.polygon([(20, 14), (30, 14), (25, 22)], fill=255), R['gold']); core = shaded(lambda d: d.ellipse([12, 12, 19, 19], fill=255), R['gold'])
    out.append(icon('ReturnShot', stack(arc, head, core)))
    # Awakening: a crowned star for the R slot.
    star = shaded(lambda d: d.polygon([(16, 1), (19, 12), (30, 16), (19, 19), (16, 30), (12, 19), (1, 16), (12, 12)], fill=255), R['gold'])
    out.append(icon('Awaken', stack(star, shaded(lambda d: d.ellipse([12, 12, 19, 19], fill=255), R['fire']))))
    return out


def contact(items, path):
    scale, x, y, row = 4, 10, 10, 0
    sheet = Image.new('RGBA', (1500, 1400), (62, 68, 48, 255))
    for _, img in items:
        big = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
        if x + big.width > 1490: x, y, row = 10, y + row + 10, 0
        sheet.alpha_composite(big, (x, y)); x += big.width + 14; row = max(row, big.height)
    sheet.crop((0, 0, 1500, y + row + 10)).save(path)


if __name__ == '__main__':
    r = RAMPS
    made = [digits(), alert(), spark('SparkWeapon', r['steel'], 1), spark('SparkFire', r['fire'], 2, 7), spark('SparkFrost', r['ice'], 3, 6),
            spark('SparkStorm', r['storm'], 5, 7), spark('SparkEcho', r['cyan'], 6, 10, 32, 14, 6), spark('SparkEvolved', r['gold'], 7, 8, 24, 10),
            puff(), glint('Glint', r['cyan']), glint('WindupGlint', r['fire'])] + icons()
    if '--sheet' in sys.argv: contact(made, sys.argv[sys.argv.index('--sheet') + 1])
    print('drew', len(made), 'files')
