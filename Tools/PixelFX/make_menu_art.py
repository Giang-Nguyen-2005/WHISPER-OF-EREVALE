"""Draws the art of the menus: wordmark, focus lance, dithered shades, tiles, stage pictures and shop icons.

    python Tools/PixelFX/make_menu_art.py [--sheet preview.png]

Output: Art/UI/Menu (75 pixels per 100 canvas units: one pixel is 4/3 units, two screen pixels at 1080p) and
Art/UI/Icons for the shop. Stage pictures are composed from the ground tiles and props of each stage.
Then run  Erevale/Art/Import Pixel Art  in Unity.
"""
import math, random, sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
from make_combat_fx import RAMPS, canvas, icon, outline, shaded, stack

ROOT = Path(__file__).resolve().parents[2]; ART = ROOT / "Assets/_Game/Art"; OUT = ART / "UI/Menu"; ICONS_DIR = ART / "UI/Icons"
hexa = lambda h, a=255: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)
INK, NIGHT = hexa("0B0E14"), hexa("0A0F17")
GOLD = [hexa(c) for c in ("FFF6D2", "FFE09A", "EDBB5C", "C98C3C", "8E5A2A")]
CYAN = [hexa(c) for c in ("F1FFFF", "97F2F5", "3FC2D3", "1F7690", "173F5B")]
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
MADE = []


def save(name, img): OUT.mkdir(parents=True, exist_ok=True); img.save(OUT / (name + ".png")); MADE.append((name, img)); return img


# ---- Shades: a few alpha steps with ordered dithering between them, never a smooth ramp.
def shade(name, w, h, strength):
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0)); steps = 7
    for y in range(h):
        for x in range(w):
            v = strength(x / max(1, w - 1), y / max(1, h - 1)) * steps
            level = min(steps, int(v) + (1 if (v % 1) * 16 > BAYER[y % 4][x % 4] + .5 else 0))
            img.putpixel((x, y), NIGHT[:3] + (round(235 * level / steps),))
    return save(name, img)


# ---- Wordmark: roman capitals built from strokes, thick stems and thin arms, thresholded to pixels.
STROKES = {  # width, [(x0, y0, x1, y1, weight)], serif feet at (x, y)
    'E': (.62, [(.14, 0, .14, 1, 1), (.14, .03, .6, .03, .5), (.14, .5, .48, .5, .5), (.14, .97, .62, .97, .5), (.59, 0, .59, .2, .45), (.61, .8, .61, 1, .45), (.47, .4, .47, .6, .4)], [(.14, 0), (.14, 1)]),
    'R': (.74, [(.14, 0, .14, 1, 1), (.14, .03, .46, .03, .5), (.46, .03, .6, .14, .6), (.6, .14, .6, .38, 1), (.6, .38, .46, .5, .6), (.14, .5, .46, .5, .5), (.4, .5, .72, 1, 1)], [(.14, 0), (.14, 1), (.72, 1)]),
    'V': (.84, [(.1, 0, .42, 1, 1), (.76, 0, .44, 1, .55)], [(.1, 0), (.76, 0)]),
    'A': (.84, [(.42, 0, .1, 1, .55), (.42, 0, .76, 1, 1), (.22, .66, .6, .66, .45)], [(.1, 1), (.76, 1)]),
    'L': (.6, [(.14, 0, .14, 1, 1), (.14, .97, .6, .97, .5), (.59, .76, .59, 1, .45)], [(.14, 0), (.14, 1)]),
    'W': (1.16, [(.1, 0, .34, 1, 1), (.34, 1, .58, .12, .55), (.58, .12, .82, 1, 1), (.82, 1, 1.06, 0, .55)], [(.1, 0), (1.06, 0)]),
    'H': (.82, [(.14, 0, .14, 1, 1), (.68, 0, .68, 1, 1), (.14, .5, .68, .5, .5)], [(.14, 0), (.14, 1), (.68, 0), (.68, 1)]),
    'I': (.3, [(.14, 0, .14, 1, 1)], [(.14, 0), (.14, 1)]),
    'S': (.62, [(.54, .1, .36, .02, .5), (.36, .02, .16, .1, .6), (.16, .1, .12, .28, 1), (.12, .28, .5, .62, 1), (.5, .62, .52, .84, 1), (.52, .84, .32, .98, .6), (.32, .98, .1, .88, .5), (.55, 0, .55, .22, .4), (.09, .78, .09, 1, .4)], []),
    'P': (.68, [(.14, 0, .14, 1, 1), (.14, .03, .46, .03, .5), (.46, .03, .6, .16, .6), (.6, .16, .6, .4, 1), (.6, .4, .46, .54, .6), (.14, .54, .46, .54, .5)], [(.14, 0), (.14, 1)]),
    'O': (.86, [(.42, .02, .16, .2, .7), (.16, .2, .12, .5, 1), (.12, .5, .16, .8, 1), (.16, .8, .42, .98, .7), (.42, .98, .68, .8, .7), (.68, .8, .72, .5, 1), (.72, .5, .68, .2, 1), (.68, .2, .42, .02, .7)], []),
    'F': (.58, [(.14, 0, .14, 1, 1), (.14, .03, .56, .03, .5), (.14, .5, .46, .5, .5), (.55, 0, .55, .2, .45), (.45, .4, .45, .6, .4)], [(.14, 0), (.14, 1)])}


def word(text, h, stem, gap):
    k, x, spots = 8, 2, []
    for ch in text: spots.append((ch, x)); x += round(h * (STROKES[ch][0] if ch != ' ' else .4)) + (gap if ch != ' ' else 0)
    big = Image.new('L', ((x + 6) * k, (h + 6) * k)); d = ImageDraw.Draw(big)
    for ch, ox in spots:
        if ch == ' ': continue
        _, lines, feet = STROKES[ch]
        px = lambda u, v: ((ox + u * h) * k, (3 + v * h) * k)
        for x0, y0, x1, y1, wgt in lines:
            a, b, w = px(x0, y0), px(x1, y1), max(1.3, stem * wgt) * k
            L = math.hypot(b[0] - a[0], b[1] - a[1]) or 1; nx, ny = -(b[1] - a[1]) / L * w / 2, (b[0] - a[0]) / L * w / 2
            d.polygon([(a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny), (b[0] - nx, b[1] - ny), (a[0] - nx, a[1] - ny)], fill=255)
            if x0 != x1 and y0 != y1:
                for q in (a, b): d.ellipse([q[0] - w * .4, q[1] - w * .4, q[0] + w * .4, q[1] + w * .4], fill=255)
        for u, v in feet:  # a flat foot that narrows into the stem
            cx, cy = px(u, v); s = 1 if v == 0 else -1; r, t = (stem * .5 + h * .07) * k, max(1.2, h * .045) * k
            d.polygon([(cx - r, cy), (cx + r, cy), (cx + r, cy + s * t), (cx + stem * .5 * k, cy + s * t * 2.4), (cx - stem * .5 * k, cy + s * t * 2.4), (cx - r, cy + s * t)], fill=255)
    return big.resize((x + 6, h + 6), Image.BOX).point(lambda v: 255 if v > 118 else 0)


def gild(mask, ramp):
    w, h = mask.size; m, img = mask.load(), Image.new('RGBA', mask.size, (0, 0, 0, 0)); on = lambda x, y: 0 <= x < w and 0 <= y < h and m[x, y]
    for y in range(h):
        for x in range(w):
            if not on(x, y): continue
            v = 1 + (y - 3) / (h - 6) * 2.2; tone = int(v) + (1 if (v % 1) * 16 > BAYER[y % 4][x % 4] else 0)
            if not on(x, y - 1): tone = 0
            elif not on(x, y + 1) or not on(x + 1, y): tone = min(4, tone + 1)
            img.putpixel((x, y), ramp[min(4, tone)])
    return img


def grow(img, border=1):
    out = Image.new('RGBA', (img.width + border * 2 + 2, img.height + border * 2 + 2), (0, 0, 0, 0)); a = img.getchannel('A')
    dark = Image.new('RGBA', img.size, INK)
    for dx in range(-border, border + 2):
        for dy in range(-border, border + 2): out.paste(dark, (border + dx, border + dy), a)
    out.alpha_composite(img, (border, border)); return out


def lance(length, tail=True):
    """The echo lance lying flat: leaf blade, collar, shaft, and an echo that breaks up behind it."""
    img = Image.new('RGBA', (length, 9), (0, 0, 0, 0)); d = ImageDraw.Draw(img); e = length - 1
    for x in range(length - 14):
        gone = 1 - x / max(1, length - 14)
        if tail and gone > .35 and BAYER[1][x % 4] / 16 < (gone - .35) * 1.6: continue
        img.putpixel((x, 4), CYAN[2 if gone > .6 else 1]); 
        if gone < .55: img.putpixel((x, 5), CYAN[3])
    d.polygon([(e - 13, 4), (e - 9, 1), (e, 4), (e - 9, 7)], fill=CYAN[2]); d.polygon([(e - 12, 4), (e - 9, 2), (e - 1, 4)], fill=CYAN[1]); d.line([e - 10, 3, e - 4, 3], fill=CYAN[0])
    d.line([e - 14, 2, e - 14, 6], fill=GOLD[2]); img.putpixel((e - 14, 2), GOLD[1]); return img


def wordmark():
    top, main = grow(gild(word("WHISPER OF", 17, 2.6, 3), GOLD)), grow(gild(word("EREVALE", 46, 6.4, 5), GOLD), 2)
    img = Image.new('RGBA', (main.width + 26, 98), (0, 0, 0, 0))
    img.alpha_composite(top, (4, 0)); img.alpha_composite(main, (0, 25))
    spear = lance(main.width + 6)
    for off, keep in ((8, 5), (4, 9)):  # echoes: the same lance, thinned out
        ghost = spear.copy()
        for y in range(9):
            for x in range(ghost.width):
                if BAYER[y % 4][x % 4] >= keep: ghost.putpixel((x, y), (0, 0, 0, 0))
        img.alpha_composite(ghost, (0, 81 + off))
    img.alpha_composite(grow(spear), (12, 79)); return save('Wordmark', img)


# ---- Frames. Quiet navy tile; cyan when focused; gold only for the main action (PixelHud/Primary).
def tile(name, fill, rim, inner=None, glow=None):
    img = Image.new('RGBA', (20, 20), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([1, 1, 18, 18], fill=INK); d.rectangle([2, 2, 17, 17], fill=rim); d.rectangle([3, 3, 16, 16], fill=fill)
    if inner: d.line([3, 3, 16, 3], fill=inner)
    if glow: d.rectangle([0, 0, 19, 19], outline=glow); d.rectangle([1, 1, 18, 18], outline=INK)
    for x, y in ((0, 0), (19, 0), (0, 19), (19, 19)): img.putpixel((x, y), (0, 0, 0, 0))
    for x, y in ((1, 1), (18, 1), (1, 18), (18, 18)): img.putpixel((x, y), glow or (0, 0, 0, 0))
    for x, y in ((2, 2), (17, 2), (2, 17), (17, 17)): img.putpixel((x, y), INK)
    return save(name, img)


def small():
    save('Lance', lance(26))
    for name, light, mid, dark in (('PipOn', GOLD[0], GOLD[2], GOLD[4]), ('PipOff', hexa("5B6E80"), hexa("33424F"), hexa("212C37")), ('PipNext', CYAN[0], CYAN[2], CYAN[3])):
        img = Image.new('RGBA', (9, 9), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        d.polygon([(4, 0), (8, 4), (4, 8), (0, 4)], fill=INK); d.polygon([(4, 1), (7, 4), (4, 7), (1, 4)], fill=mid); d.line([2, 3, 4, 1], fill=light); d.line([4, 7, 7, 4], fill=dark); save(name, img)
    lock = Image.new('RGBA', (18, 20), (0, 0, 0, 0)); d = ImageDraw.Draw(lock)
    d.arc([4, 1, 13, 14], 180, 360, fill=hexa("8E9BAA"), width=2); d.rectangle([4, 7, 5, 9], fill=hexa("8E9BAA")); d.rectangle([12, 7, 13, 9], fill=hexa("5B6978"))
    d.rectangle([2, 9, 15, 18], fill=GOLD[3]); d.line([2, 9, 15, 9], fill=GOLD[1]); d.line([2, 18, 15, 18], fill=GOLD[4]); d.rectangle([8, 12, 9, 15], fill=INK); save('Lock', outline(lock))
    check = Image.new('RGBA', (16, 14), (0, 0, 0, 0)); d = ImageDraw.Draw(check)
    d.line([2, 7, 6, 11], fill=hexa("8FE39A"), width=3); d.line([6, 11, 13, 3], fill=hexa("8FE39A"), width=3); save('Check', outline(check))
    arrow = Image.new('RGBA', (9, 13), (0, 0, 0, 0)); d = ImageDraw.Draw(arrow); d.polygon([(2, 1), (7, 6), (2, 11)], fill=CYAN[1]); d.line([2, 11, 7, 6], fill=CYAN[2]); save('Arrow', outline(arrow))
    flag = {}
    for name, c in (('LineOn', CYAN), ('LineOff', [hexa("5B6E80")] * 5)):  # the road between stages
        img = Image.new('RGBA', (8, 3), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.rectangle([0, 0, 4, 2], fill=c[3]); d.line([0, 1, 4, 1], fill=c[1]); save(name, img)
    head = Image.new('RGBA', (160, 3), (0, 0, 0, 0))  # thin rule under a title, breaking up to the right
    for x in range(160):
        if x < 60 or BAYER[2][x % 4] / 16 > (x - 60) / 100: head.putpixel((x, 1), GOLD[3])
    ImageDraw.Draw(head).rectangle([0, 0, 2, 2], fill=GOLD[1]); save('Rule', head)


# ---- Stage pictures, 200x232, from the stage's own tiles and props.
W, H = 200, 232


def ground(tiles, size, seed):
    rng, img = random.Random(seed), Image.new('RGBA', (W, H))
    for y in range(0, H, size):
        for x in range(0, W, size): img.paste(rng.choice(tiles), (x, y))
    return img


def picture(name, img, props, tint, lights=()):
    for path, x, y in sorted(props, key=lambda p: p[2]):  # x, y: middle of the foot
        p = Image.open(ART / "SurvivalBiomesV2" / (path + ".png")).convert('RGBA')
        d = Image.new('RGBA', img.size, (0, 0, 0, 0)); ImageDraw.Draw(d).ellipse([x - p.width * .4, y - 5, x + p.width * .4, y + 3], fill=(8, 10, 18, 110)); img.alpha_composite(d)
        img.alpha_composite(p, (max(0, x - p.width // 2), max(0, y - p.height)) if x - p.width // 2 >= 0 and y >= p.height else (max(0, x - p.width // 2), max(0, y - p.height)), (max(0, p.width // 2 - x), max(0, p.height - y)))
    px = img.load()
    for y in range(H):
        for x in range(W):
            r, g, b, _ = px[x, y]; r, g, b = r * tint[0], g * tint[1], b * tint[2]
            for lx, ly, rad, c in lights:
                k = 1 - math.hypot(x - lx, (y - ly) * 1.35) / rad
                if k > 0:
                    k = (int(k * 4) + (1 if (k * 4 % 1) * 16 > BAYER[y % 4][x % 4] else 0)) / 4; r, g, b = r + c[0] * k, g + c[1] * k, b + c[2] * k
            edge = max(abs(x - W / 2) / (W / 2), 0) ** 4 * .35 + max(0, (y - 120) / 112) * 1.02 + max(0, (34 - y) / 34) * .45
            v = min(1, edge) * 5; k = min(5, int(v) + (1 if (v % 1) * 16 > BAYER[y % 4][x % 4] else 0)) / 5 * .94
            px[x, y] = tuple(max(0, min(255, round(c * (1 - k) + n * k))) for c, n in zip((r, g, b), NIGHT)) + (255,)
    return save('Stage_' + name, img)


def stages():
    clean = Image.open(ROOT / "Assets/Art/Environment/GroundCleanA/clean-a-atlas.png").convert('RGBA')
    at = lambda sheet, x, y, s: sheet.crop((x, y, x + s, y + s))
    mire = ground([at(clean, x, 0, 32) for x in (0, 32, 64)], 32, 3); dirt = [at(clean, x, 32, 32) for x in (0, 32, 64)]
    rng = random.Random(5)
    mask = Image.new('L', (W, H)); d = ImageDraw.Draw(mask); d.ellipse([18, 96, 182, 214], fill=255); d.ellipse([88, 40, 176, 130], fill=255)
    m = mask.load(); earth = ground(dirt, 32, 9); jag = [rng.randint(-3, 3) for _ in range(999)]
    for y in range(H):
        for x in range(W):
            X, Y = x + jag[(y // 3) % 999], y + jag[(x // 3 + 400) % 999]
            if 0 <= X < W and 0 <= Y < H and m[X, Y]:
                below = 0 <= Y - 3 < H and m[X, Y - 3]; mire.putpixel((x, y), earth.getpixel((x, y)) if below else hexa("4B3A2A"))
    biome = lambda folder: Image.open(ART / "SurvivalBiomesV2" / folder / "tier1_on_tier0.png").convert('RGBA')
    details = Image.open(ROOT / "Assets/_Game/Resources/CombatFX/GroundDetails.png").convert('RGBA')
    def strew(img, row, count, seed):
        r = random.Random(seed)
        for _ in range(count): img.alpha_composite(details.crop(((c := r.randrange(8)) * 16, row * 16, c * 16 + 16, row * 16 + 16)), (r.randrange(W - 16), r.randrange(30, H - 60)))
        return img
    full = lambda folder: [at(biome(folder), x, 96, 16) for x in (0, 16)] + [at(biome(folder), 112, 80, 16)]
    v, f, e = 'venom_forest/', 'frozen_bastion/', 'eclipse_ruins/'
    picture('mire_fen', strew(mire, 0, 26, 2), [(v + 'oak_olive', 24, 92), (v + 'dead_tree', 178, 84), (v + 'moss_rock_med', 32, 176), (v + 'bush_dark', 176, 158), (v + 'fern_tuft', 60, 88), (v + 'moss_pot', 150, 82)], (1, .98, .9), [(100, 118, 88, (34, 26, 6))])
    picture('venom_hollow', strew(ground(full('venom_forest'), 16, 4), 1, 26, 3), [(v + 'oak_tall', 22, 88), (v + 'oak_large', 180, 92), (v + 'dead_tree', 98, 62), (v + 'moss_crag', 24, 168), (v + 'mushroom_cluster', 60, 150), (v + 'mushroom_cluster', 158, 160), (v + 'moss_pillar_tall', 146, 92)], (.72, .95, .8), [(100, 118, 84, (12, 66, 26)), (60, 146, 26, (70, 12, 40)), (158, 156, 26, (70, 12, 40))])
    picture('frozen_bastion', strew(ground(full('frozen_bastion'), 16, 6), 2, 22, 5), [(f + 'spruce_frosted', 18, 74), (f + 'spruce_frosted', 40, 92), (f + 'pine', 62, 64), (f + 'spruce_frosted', 182, 88), (f + 'pine', 160, 66), (f + 'cabin_small_night', 118, 66), (f + 'snowbank_large', 26, 160), (f + 'rock_snow', 176, 150), (f + 'lantern_double', 34, 128), (f + 'lantern_double', 168, 122)], (.6, .72, .92), [(34, 104, 34, (90, 62, 18)), (168, 98, 34, (90, 62, 18)), (100, 118, 80, (10, 26, 46))])
    picture('eclipse_sanctum', strew(ground(full('eclipse_ruins'), 16, 8), 3, 20, 7), [(e + 'eclipse_monolith', 100, 74), (e + 'pillar_tall', 40, 78), (e + 'pillar_tall', 160, 78), (e + 'pillar_cracked', 20, 120), (e + 'pillar_med', 180, 120), (e + 'eclipse_brazier', 48, 142), (e + 'eclipse_brazier', 152, 142), (e + 'skull_pile', 26, 166), (e + 'stone_small', 172, 168)], (1.05, .95, 1.2), [(100, 100, 92, (60, 20, 80)), (48, 116, 34, (110, 46, 14)), (152, 116, 34, (110, 46, 14))])


# ---- Shop icons, in the hand of the skill icons.
def shop():
    R, out = RAMPS, []
    heart = shaded(lambda d: (d.ellipse([3, 5, 16, 18], fill=255), d.ellipse([15, 5, 28, 18], fill=255), d.polygon([(4, 14), (27, 14), (17, 28), (14, 28)], fill=255)), R['red'])
    d = ImageDraw.Draw(heart); d.rectangle([7, 8, 9, 10], fill=R['red'][0]); d.rectangle([14, 11, 17, 20], fill=R['gold'][1]); d.rectangle([11, 14, 20, 17], fill=R['gold'][1]); d.line([11, 17, 20, 17], fill=R['gold'][2]); out.append(icon('ShopHeart', heart))
    gem = shaded(lambda d: d.polygon([(16, 7), (22, 13), (22, 19), (16, 26), (10, 19), (10, 13)], fill=255), R['cyan']); d = ImageDraw.Draw(gem); d.line([16, 9, 16, 24], fill=R['cyan'][1]); d.line([12, 14, 15, 11], fill=R['cyan'][0])
    pull = canvas(32); d = ImageDraw.Draw(pull)
    for a in (20, 110, 200, 290): d.arc([2, 2, 29, 29], a, a + 50, fill=R['gold'][2], width=2)
    for x, y, dx, dy in ((4, 4, 1, 1), (27, 4, -1, 1), (4, 27, 1, -1), (27, 27, -1, -1)): d.line([x, y, x + dx * 4, y + dy * 4], fill=R['gold'][0], width=2)
    out.append(icon('ShopReach', stack(pull, outline(gem))))
    glass = shaded(lambda d: (d.ellipse([5, 11, 26, 30], fill=255), d.rectangle([12, 6, 19, 14], fill=255)), R['ice'])
    d = ImageDraw.Draw(glass); d.chord([7, 13, 24, 28], 350, 190, fill=R['violet'][2]); d.chord([8, 17, 23, 27], 10, 170, fill=R['violet'][3]); d.line([8, 19, 23, 19], fill=R['violet'][0]); d.rectangle([12, 23, 13, 24], fill=R['violet'][0]); d.point([(17, 22), (19, 25), (10, 22)], fill=R['violet'][1]); d.line([9, 15, 11, 13], fill=R['ice'][0])
    out.append(icon('ShopMana', stack(glass, shaded(lambda d: d.rectangle([11, 2, 20, 6], fill=255), R['leather'], (0, -1)))))
    blade = shaded(lambda d: d.polygon([(27, 2), (29, 4), (28, 9), (14, 23), (9, 18), (22, 4)], fill=255), R['steel']); d = ImageDraw.Draw(blade); d.line([12, 20, 26, 5], fill=R['steel'][1])
    guard = shaded(lambda d: d.line([6, 15, 17, 26], fill=255, width=4), R['gold']); grip = shaded(lambda d: d.line([4, 28, 10, 22], fill=255, width=4), R['leather'])
    spark = canvas(32); d = ImageDraw.Draw(spark); d.line([23, 18, 23, 26], fill=R['fire'][0]); d.line([19, 22, 27, 22], fill=R['fire'][0]); d.point([(23, 17), (23, 27), (18, 22), (28, 22)], fill=R['fire'][1]); out.append(icon('ShopBlade', stack(blade, grip, guard, spark)))
    ring = canvas(32); d = ImageDraw.Draw(ring); d.arc([3, 3, 28, 28], 300, 250, fill=R['cyan'][3], width=4); d.arc([3, 3, 28, 28], 300, 250, fill=R['cyan'][2], width=3); d.arc([4, 4, 27, 27], 150, 250, fill=R['cyan'][0], width=1)
    tip = shaded(lambda d: d.polygon([(10, 0), (18, 5), (10, 11)], fill=255), R['cyan'])
    shell = stack(shaded(lambda d: d.rectangle([13, 15, 19, 23], fill=255), R['gold'], (-1, 0)), shaded(lambda d: d.polygon([(13, 14), (14, 10), (16, 8), (18, 10), (19, 14)], fill=255), R['steel'], (-1, 0)))
    out.append(icon('ShopReload', stack(ring, outline(tip), outline(shell)))); return out


# ---- Guide pictures, 400x210: one moment of play each, from the game's own sprites.
GW, GH = 400, 210


def guide():
    clean = Image.open(ROOT / "Assets/Art/Environment/GroundCleanA/clean-a-atlas.png").convert('RGBA'); fx = ROOT / "Assets/_Game/Resources/CombatFX"
    def cell(path, col, row, size=64, w=None): return Image.open(path).convert('RGBA').crop((col * (w or size), row * size, (col + 1) * (w or size), (row + 1) * size))
    hero = lambda sheet, col: cell(ART / "Characters" / sheet, col, 0)
    slime = lambda kind, col, row=3: cell(ART / f"free-slime-mobs-pixel-art-top-down-sprite-pack/PNG/Slime{kind}/Walk/Slime{kind}_Walk_full.png", col, row)
    spark = lambda name, col: cell(fx / (name + ".png"), col, 0, 32)
    def zoom(i, k=2): return i.resize((i.width * k, i.height * k), 0)
    def scene(seed):
        rng, img = random.Random(seed), Image.new('RGBA', (GW, GH))
        for y in range(0, GH, 64):
            for x in range(0, GW, 64): img.paste(zoom(clean.crop(((k := rng.choice((0, 32, 64))), 0, k + 32, 32))), (x, y))
        det = Image.open(fx / "GroundDetails.png").convert('RGBA')
        for _ in range(7): c = rng.randrange(8) * 16; img.alpha_composite(zoom(det.crop((c, 0, c + 16, 16))), (rng.randrange(GW - 32), rng.randrange(GH - 32)))
        return img
    def put(img, s, x, y, k=2, alpha=1.0, tint=None):  # x, y: middle
        s = zoom(s, k)
        if tint: s = Image.merge('RGBA', [Image.new('L', s.size, c) for c in tint] + [s.getchannel('A')])
        if alpha < 1: s.putalpha(s.getchannel('A').point(lambda a: int(a * alpha)))
        img.alpha_composite(s, (max(0, x - s.width // 2), max(0, y - s.height // 2)), (max(0, s.width // 2 - x), max(0, s.height // 2 - y)))
    def finish(name, img):
        px = img.load()
        for y in range(GH):
            for x in range(GW):
                v = min(1, max(abs(x - GW / 2) / (GW / 2), abs(y - GH / 2) / (GH / 2)) ** 5 * .9) * 5
                k = min(5, int(v) + (1 if (v % 1) * 16 > BAYER[y % 4][x % 4] else 0)) / 5
                px[x, y] = tuple(round(c * (.84 - .6 * k) + n * (.16 + .6 * k)) for c, n in zip(px[x, y][:3], NIGHT)) + (255,)
        save('Guide_' + name, img)
    # Shoot: she walks, the gun picks the nearest one.
    img = scene(1); d = ImageDraw.Draw(img); put(img, slime(1, 1, 2), 300, 92); put(img, slime(1, 4, 2), 352, 150); put(img, slime(2, 2, 2), 338, 44)
    put(img, hero("Idle/Gun/Idle_Gun_Right_Down.png", 0), 96, 104)
    for x in (150, 186, 222): d.rectangle([x, 100, x + 13, 105], fill=GOLD[4]); d.rectangle([x + 2, 101, x + 13, 104], fill=GOLD[1]); d.rectangle([x + 9, 102, x + 13, 103], fill=GOLD[0])
    put(img, spark('SparkWeapon', 1), 268, 100); finish('Shoot', img)
    # Dash: afterimages, the lance, and the marked slime bursting.
    img = scene(2); d = ImageDraw.Draw(img); dash = hero("Dash/Spear/Dash_Spear_Right_Down.png", 2)
    for x, a in ((84, .25), (134, .4), (184, .6)): put(img, dash, x, 104, alpha=a, tint=(63, 194, 211))
    for y, c in ((98, 3), (106, 2), (114, 3)): d.rectangle([40, y, 236, y + 1], fill=CYAN[c])
    put(img, slime(2, 1, 2), 312, 100); put(img, spark('SparkEcho', 2), 312, 100, 4); put(img, spark('SparkEcho', 1), 346, 60, 2); put(img, dash, 250, 104); finish('Dash', img)
    # Cards.
    img = scene(3); d = ImageDraw.Draw(img); 
    for i, n in enumerate(('Storm', 'EchoLance', 'Snow')):
        x, y = 74 + i * 92, 38 - (8 if i == 1 else 0); edge = CYAN[1] if i == 1 else GOLD[3]
        d.rectangle([x - 3, y - 3, x + 70, y + 118], fill=INK); d.rectangle([x - 1, y - 1, x + 68, y + 116], fill=edge); d.rectangle([x + 1, y + 1, x + 66, y + 114], fill=hexa("1A2532"))
        img.alpha_composite(zoom(Image.open(ICONS_DIR / (n + '.png')).convert('RGBA')), (x + 2, y + 8))
        for k, w in enumerate((44, 36, 28)): d.rectangle([x + 34 - w // 2, y + 82 + k * 9, x + 34 + w // 2, y + 85 + k * 9], fill=hexa("5B6978") if k else GOLD[2])
    finish('Cards', img)
    # Danger: a red ring on the ground, and she leaves it.
    img = scene(4); d = ImageDraw.Draw(img); red = RAMPS['red']
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); ImageDraw.Draw(layer).ellipse([150, 74, 330, 190], fill=red[2][:3] + (90,), outline=red[1], width=4); img.alpha_composite(layer)
    boss = cell(ART / "Bosses/MireWarden/MireWarden_Idle.png", 0, 0, 128); put(img, boss, 268, 84, 1)
    for x, a in ((172, .3), (140, .55)): put(img, hero("Dash/Spear/Dash_Spear_Left_Down.png", 2), x, 142, alpha=a, tint=(63, 194, 211))
    put(img, hero("Dash/Spear/Dash_Spear_Left_Down.png", 2), 98, 142); finish('Danger', img)
    # Camp: gold for the merchant.
    img = scene(5); camp = ART / "Camp/ArtistV2"
    stall = Image.open(camp / "props/merchant_stall_base.png").convert('RGBA'); awn = Image.open(camp / "foreground/merchant_awning.png").convert('RGBA')
    put(img, stall, 130, 76); put(img, awn, 130, 74) ; put(img, cell(camp / "animations/merchant_npc_idle/merchant_npc_idle_sheet.png", 0, 0, 40, 32), 190, 140); put(img, hero("Idle/Normal/Idle_Left_Down.png", 0), 262, 138)
    for i, n in enumerate(('ShopHeart', 'ShopBlade', 'ShopMana')): img.alpha_composite(zoom(Image.open(ICONS_DIR / (n + '.png')).convert('RGBA')), (326, 6 + i * 66))
    finish('Camp', img)


if __name__ == '__main__':
    shade('ShadeSide', 420, 4, lambda x, y: 1 if x < .42 else max(0, 1 - (x - .42) / .58) ** 1.25)
    shade('ShadeFoot', 4, 90, lambda x, y: y ** 1.1 * .95)
    wordmark(); small()
    tile('Tile', hexa("131C27", 236), hexa("2A3949"), hexa("1D2A38", 240)); tile('TileFocus', hexa("1A2B3A", 246), CYAN[1], hexa("2A465A", 250), CYAN[3]); tile('TileChosen', hexa("1A2532", 246), GOLD[2], hexa("2B3A49", 246))
    stages(); icons = shop(); guide()
    if '--sheet' in sys.argv:
        s = Image.new('RGBA', (1700, 1250), (74, 92, 66, 255)); mark = dict(MADE)
        s.alpha_composite(mark['ShadeSide'].resize((840, 8), 0).resize((840, 220)), (0, 0)); s.alpha_composite(mark['Wordmark'].resize((mark['Wordmark'].width * 2, 196), 0), (20, 14))
        x = 900
        for n in ('Lance', 'PipOn', 'PipOff', 'PipNext', 'Lock', 'Check', 'Arrow', 'Tile', 'TileFocus', 'TileChosen'): i = mark[n]; s.alpha_composite(i.resize((i.width * 3, i.height * 3), 0), (x, 20)); x += i.width * 3 + 14
        for k, (n, i) in enumerate(icons): s.alpha_composite(i.resize((96, 96), 0), (900 + k * 110, 110))
        for k, n in enumerate(('mire_fen', 'venom_hollow', 'frozen_bastion', 'eclipse_sanctum')): s.alpha_composite(mark['Stage_' + n].resize((400, 464), 0), (10 + k * 420, 240))
        for k, n in enumerate(('Shoot', 'Dash', 'Cards', 'Danger', 'Camp')): s.alpha_composite(mark['Guide_' + n], (10 + k % 4 * 410, 730 + k // 4 * 220))
        s.save(sys.argv[sys.argv.index('--sheet') + 1])
    print('drew', len(MADE) + len(icons))
