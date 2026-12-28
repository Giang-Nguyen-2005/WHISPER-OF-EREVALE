"""Draws "Erevale Pixel", the game's own pixel font, and writes it as a TrueType file.

    python Tools/PixelFX/make_pixel_font.py [--preview out.png]

Every glyph is drawn below as rows of '#'. Vietnamese letters are built from a base letter plus marks, so all
223 characters of the old UI font are covered. One font pixel is 1/12 em: at 1080p a font size of 16 (on the
1280x720 canvases) gives exactly 2 screen pixels per font pixel, 24 gives 3 and 32 gives 4.
After running it, use the Unity menu  Erevale/Art/Bake Pixel Font  to refresh Resources/UI/PixelFont.asset.
"""
import sys, unicodedata
from pathlib import Path
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/_Game/Art/UI/PixelFont/ErevalePixel.ttf"
EM, UNIT, CAP = 12, 64, 8  # pixels per em, font units per pixel, capital height in pixels

# Rows from the top. Capitals and ascenders start 8 rows above the baseline; '|' lines up the first row that
# belongs below the baseline.
G = {
 'A': ".###. #...# #...# #...# ##### #...# #...# #...#", 'B': "####. #...# #...# ####. #...# #...# #...# ####.",
 'C': ".###. #...# #.... #.... #.... #.... #...# .###.", 'D': "####. #...# #...# #...# #...# #...# #...# ####.",
 'E': "##### #.... #.... ####. #.... #.... #.... #####", 'F': "##### #.... #.... ####. #.... #.... #.... #....",
 'G': ".###. #...# #.... #.... #.### #...# #...# .###.", 'H': "#...# #...# #...# ##### #...# #...# #...# #...#",
 'I': "### .#. .#. .#. .#. .#. .#. ###", 'J': "..### ...#. ...#. ...#. ...#. ...#. #..#. .##..",
 'K': "#...# #..#. #.#.. ##... ##... #.#.. #..#. #...#", 'L': "#.... #.... #.... #.... #.... #.... #.... #####",
 'M': "#.....# ##...## #.#.#.# #..#..# #..#..# #.....# #.....# #.....#", 'N': "#...# ##..# ##..# #.#.# #.#.# #..## #..## #...#",
 'O': ".###. #...# #...# #...# #...# #...# #...# .###.", 'P': "####. #...# #...# #...# ####. #.... #.... #....",
 'Q': ".###. #...# #...# #...# #...# #.#.# #..#. .##.#", 'R': "####. #...# #...# #...# ####. #.#.. #..#. #...#",
 'S': ".###. #...# #.... .##.. ...#. ....# #...# .###.", 'T': "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#.. ..#..",
 'U': "#...# #...# #...# #...# #...# #...# #...# .###.", 'V': "#...# #...# #...# #...# #...# .#.#. .#.#. ..#..",
 'W': "#.....# #.....# #.....# #..#..# #..#..# #.#.#.# ##...## #.....#", 'X': "#...# #...# .#.#. ..#.. ..#.. .#.#. #...# #...#",
 'Y': "#...# #...# #...# .#.#. ..#.. ..#.. ..#.. ..#..", 'Z': "##### ....# ...#. ..#.. ..#.. .#... #.... #####",
 'a': "..... ..... .###. ....# .#### #...# #...# .####", 'b': "#.... #.... ####. #...# #...# #...# #...# ####.",
 'c': ".... .... .### #... #... #... #... .###", 'd': "....# ....# .#### #...# #...# #...# #...# .####",
 'e': "..... ..... .###. #...# ##### #.... #.... .####", 'f': "..## .#.. #### .#.. .#.. .#.. .#.. .#..",
 'g': "..... ..... .#### #...# #...# #...# #...# .#### | ....# .###.", 'h': "#.... #.... ####. #...# #...# #...# #...# #...#",
 'ı': "## ## ## ## ## ## ## ##", 'k': "#... #... #..# #.#. ##.. ##.. #.#. #..#",
 'l': "#. #. #. #. #. #. #. .#", 'm': "....... ....... ###.##. #..#..# #..#..# #..#..# #..#..# #..#..#",
 'n': "..... ..... ####. #...# #...# #...# #...# #...#", 'o': "..... ..... .###. #...# #...# #...# #...# .###.",
 'p': "..... ..... ####. #...# #...# #...# #...# ####. | #.... #....", 'q': "..... ..... .#### #...# #...# #...# #...# .#### | ....# ....#",
 'r': ".... .... #.## ##.. #... #... #... #...", 's': "..... ..... .#### #.... .##.. ...#. ....# ####.",
 't': ".#.. .#.. #### .#.. .#.. .#.. .#.. ..##", 'u': "..... ..... #...# #...# #...# #...# #...# .####",
 'v': "..... ..... #...# #...# #...# .#.#. .#.#. ..#..", 'w': "....... ....... #.....# #..#..# #..#..# #..#..# #.#.#.# .#...#.",
 'x': "..... ..... #...# .#.#. ..#.. ..#.. .#.#. #...#", 'y': "..... ..... #...# #...# #...# #...# #...# .#### | ....# .###.",
 'z': "..... ..... ##### ...#. ..#.. .#... #.... #####",
 '0': ".###. #...# #..## #.#.# #.#.# ##..# #...# .###.", '1': ".#. ##. .#. .#. .#. .#. .#. ###",
 '2': ".###. #...# ....# ...#. ..#.. .#... #.... #####", '3': "####. ....# ....# .###. ....# ....# ....# ####.",
 '4': "...#. ..##. .#.#. #..#. ##### ...#. ...#. ...#.", '5': "##### #.... #.... ####. ....# ....# #...# .###.",
 '6': ".###. #.... #.... ####. #...# #...# #...# .###.", '7': "##### ....# ....# ...#. ..#.. ..#.. ..#.. ..#..",
 '8': ".###. #...# #...# .###. #...# #...# #...# .###.", '9': ".###. #...# #...# #...# .#### ....# ....# .###.",
 '!': "# # # # # . # #", '"': "#.# #.# ... ... ... ... ... ...", '#': ".#.#. .#.#. ##### .#.#. .#.#. ##### .#.#. .#.#.",
 '$': "..#.. .#### #.#.. .###. ..#.# ..#.# ####. ..#..", '%': "##..# ##..# ...#. ..#.. ..#.. .#... #..## #..##",
 '&': ".##.. #..#. #..#. .##.. #.#.# #..#. #..#. .##.#", "'": "# # . . . . . .", '(': ".# #. #. #. #. #. #. .#", ')': "#. .# .# .# .# .# .# #.",
 '*': "..... #.#.# .###. ##### .###. #.#.# ..... .....", '+': "..... ..... ..#.. ..#.. ##### ..#.. ..#.. .....",
 ',': ".. .. .. .. .. .. .# .# | #.", '-': ".... .... .... .... #### .... .... ....", '.': ". . . . . . # #",
 '/': "...# ...# ..#. ..#. .#.. .#.. #... #...", ':': ". . # # . . # #", ';': ".. .. .# .# .. .. .# .# | #.",
 '<': "... ... ..# .#. #.. .#. ..# ...", '=': ".... .... .... #### .... #### .... ....", '>': "... ... #.. .#. ..# .#. #.. ...",
 '?': ".###. #...# ....# ...#. ..#.. ..... ..#.. ..#..", '@': ".####. #....# #.##.# #.##.# #.##.# #.###. #..... .####.",
 '[': "## #. #. #. #. #. #. ##", '\\': "#... #... .#.. .#.. ..#. ..#. ...# ...#", ']': "## .# .# .# .# .# .# ##",
 '^': "..#.. .#.#. #...# ..... ..... ..... ..... .....", '_': "..... ..... ..... ..... ..... ..... ..... ..... | #####",
 '`': "#. .# .. .. .. .. .. ..", '{': "..# .#. .#. #.. .#. .#. .#. ..#", '|': "# # # # # # # #", '}': "#.. .#. .#. ..# .#. .#. .#. #..",
 '~': "..... ..... ..... .#..# #.##. ..... ..... .....",
}
G['ı'] = ". . # # # # # #"
G['j'] = "..# ... ..# ..# ..# ..# ..# ..# | #.# .#."
# Marks, bottom row last.
M = {'acute': ["..#", ".#."], 'grave': [".#.", "..#"], 'hook': ["##.", "..#", ".#."], 'tilde': [".#..#", "#.##."],
     'circ': ["..#..", ".#.#."], 'breve': ["#...#", ".###."]}
COMBINING = {0x301: 'acute', 0x300: 'grave', 0x309: 'hook', 0x303: 'tilde', 0x302: 'circ', 0x306: 'breve', 0x323: 'dot', 0x31B: 'horn'}


def parse(ch):
    """Set of (x, y) pixels, y = 0 on the row above the baseline and up; plus the drawn width."""
    top, _, low = G[ch].partition(" | ")
    rows, pixels, width = top.split(), set(), 0
    assert len(rows) == CAP, ch
    for i, row in enumerate(rows + low.split()):
        width = max(width, len(row))
        pixels |= {(x, CAP - 1 - i) for x, c in enumerate(row) if c == '#'}
    return pixels, width


def put(pixels, rows, x, bottom):
    for i, row in enumerate(rows):
        pixels |= {(x + dx, bottom + len(rows) - 1 - i) for dx, c in enumerate(row) if c == '#'}


def glyph(ch):
    if ch == ' ':
        return set(), 3
    if ch in 'Đđ':
        pixels, width = parse('D' if ch == 'Đ' else 'd')
        if ch == 'Đ':
            pixels = {(x + 1, y) for x, y in pixels} | {(0, 4), (2, 4)}
            return pixels, width + 1
        return pixels | {(3, 7 - 1), (5, 7 - 1)}, width + 1
    parts = unicodedata.normalize('NFD', ch)
    base, marks = parts[0], [COMBINING[ord(c)] for c in parts[1:]]
    above = [m for m in marks if m not in ('dot', 'horn')]
    if base == 'i':
        pixels, width = parse('ı')
        if not above:
            pixels.add((0, 7))
    else:
        pixels, width = parse(base)
    top = CAP if base.isupper() else 6
    body = width
    if 'horn' in marks:
        pixels |= {(width, top - 1), (width, top)}
        width += 1
    if 'dot' in marks:
        # Under a letter that has a tail, the dot sits beside it.
        x, y = (body // 2, -2) if base != 'y' else (body // 2 - 2, -2)
        if base == 'y':
            pixels -= {(1, -2), (2, -2), (3, -2)}
            pixels |= {(3, -2)}
            x = 0
        pixels |= {(x, y), (x, y - 1)} if base != 'y' else {(1, -2)}
    shape = [m for m in above if m in ('circ', 'breve')]
    tone = [m for m in above if m not in ('circ', 'breve')]
    # Marks are 5 wide around the letter's middle column; a narrow letter grows so its mark never hits a neighbour.
    middle, bottom = body // 2, top + 1
    if shape:
        put(pixels, M[shape[0]], middle - 2, bottom)
        bottom += 2
        if tone:
            if tone[0] == 'tilde':
                put(pixels, M['tilde'], middle - 2, bottom + 1)
            else:  # Beside the roof, the usual Vietnamese way, so lines stay close together.
                put(pixels, M[tone[0]], middle + 2, bottom - 1)
    elif tone:
        rows = M[tone[0]]
        put(pixels, rows, middle - (2 if tone[0] == 'tilde' else 1), bottom)
    left = min(x for x, _ in pixels)
    if left < 0:
        pixels = {(x - left, y) for x, y in pixels}
        width -= left
    right = max(x for x, y in pixels) + 1
    # The tone beside a roof may hang over the next letter's empty shoulder by one pixel.
    return pixels, max(width, right - (1 if shape and tone else 0))


def charset():
    vietnamese = "ÀÁÂÃÉÊÌÍÒÓÔÚàáâãèéêìíòóôùúĂăĐđĨĩŨũƠơƯưẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ" + "ÈÙÕõÝýÇç"[:6]
    return [chr(c) for c in range(32, 127)] + sorted(set(vietnamese))


def build():
    chars = charset()
    names, cmap, glyphs, metrics = ['.notdef'], {}, {}, {}
    pen = TTGlyphPen(None)
    glyphs['.notdef'], metrics['.notdef'] = pen.glyph(), (6 * UNIT, 0)
    for ch in chars:
        name = 'uni%04X' % ord(ch)
        names.append(name)
        cmap[ord(ch)] = name
        pixels, width = glyph(ch)
        pen = TTGlyphPen(None)
        # Horizontal runs merged into rectangles; equal runs in consecutive rows merge into one box.
        boxes, open_runs = [], {}
        ys = sorted({y for _, y in pixels})
        for y in range(ys[0], ys[-1] + 2) if ys else []:
            xs, runs = sorted(x for x, yy in pixels if yy == y), []
            for x in xs:
                if runs and runs[-1][1] == x: runs[-1][1] = x + 1
                else: runs.append([x, x + 1])
            now = {tuple(r) for r in runs}
            for r in list(open_runs):
                if r not in now: boxes.append((r[0], open_runs.pop(r), r[1], y))
            for r in now: open_runs.setdefault(r, y)
        for x0, y0, x1, y1 in boxes:
            pts = [(x0, y0), (x0, y1), (x1, y1), (x1, y0)]
            pen.moveTo(tuple(v * UNIT for v in pts[0]))
            for p in pts[1:]: pen.lineTo(tuple(v * UNIT for v in p))
            pen.closePath()
        glyphs[name] = pen.glyph()
        metrics[name] = ((width + 1) * UNIT, 0)
    fb = FontBuilder(EM * UNIT, isTTF=True)
    fb.setupGlyphOrder(names)
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics({n: (w, fb.font['glyf'][n].xMin if fb.font['glyf'][n].numberOfContours else 0) for n, (w, _) in metrics.items()})
    fb.setupHorizontalHeader(ascent=11 * UNIT, descent=-3 * UNIT)
    fb.setupNameTable({'familyName': 'Erevale Pixel', 'styleName': 'Regular', 'fullName': 'Erevale Pixel', 'psName': 'ErevalePixel-Regular',
                       'copyright': 'Drawn for Whisper of Erevale by Tools/PixelFX/make_pixel_font.py'})
    fb.setupOS2(sTypoAscender=11 * UNIT, sTypoDescender=-3 * UNIT, usWinAscent=13 * UNIT, usWinDescent=3 * UNIT, sCapHeight=CAP * UNIT, sxHeight=6 * UNIT)
    fb.setupPost()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    fb.save(OUT)
    print('wrote', OUT.relative_to(ROOT), len(chars), 'characters')


def preview(path):
    from PIL import Image, ImageDraw
    lines = ["ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789", "abcdefghijklmnopqrstuvwxyz !?.,:;+-*/%()[]<>=&@#",
             "Mọi đòn đánh gây thêm 10% sát thương.", "Tinh linh tuyết thổi gió lạnh làm quái chậm lại hoặc đóng băng.",
             "HƯỚNG DẪN CHƠI  CÀI ĐẶT  ĐỘI NGŨ & TÀI NGUYÊN  BỎ LƯỢT, VỀ TRẠI", "Lượt chơi bỏ dở sẽ không nhận được vàng. Ngọn giáo khổng lồ, kỹ năng, Mỹ, yến ỷ ỵ ý ỳ",
             "ẤẦẨẪẬ ẮẰẲẴẶ ẾỀỂỄỆ ỐỒỔỖỘ ỚỜỞỠỢ ỨỪỬỮỰ ấầẩẫậ ắằẳẵặ ếềểễệ ốồổỗộ ớờởỡợ ứừửữự", "ỈỊÍÌĨ ỉịíìĩ ỶỴỲỸ Đđ Your dash thrusts 3 lances at once."]
    s, lh = 2, 16
    img = Image.new('RGB', (1000, len(lines) * lh * s + 20), (18, 24, 34))
    d = ImageDraw.Draw(img)
    for i, line in enumerate(lines):
        x = 5
        for ch in line:
            px, w = glyph(ch)
            for gx, gy in px:
                X, Y = (x + gx) * s, (i * lh + 13 - gy) * s
                d.rectangle([X, Y, X + s - 1, Y + s - 1], fill=(255, 222, 150))
            x += w + 1
    img.save(path)


if __name__ == '__main__':
    build()
    if '--preview' in sys.argv: preview(sys.argv[sys.argv.index('--preview') + 1])
