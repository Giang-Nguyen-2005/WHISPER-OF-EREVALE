"""Validate the actual exported PNGs, then create separate nearest-neighbour previews.
Run after: node Tools/PixelFX/export-vong-am.mjs [path-to-pixelfx]
"""
from pathlib import Path
import hashlib
import json
import math
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / "Assets/_Game/Art/PixelFX/VongAm"
OUT = ROOT / "docs/VongAm"
OUT.mkdir(parents=True, exist_ok=True)
PALETTE = {tuple(bytes.fromhex(h)) for h in ["233B54", "315979", "347F9B", "55C8CF", "A5EEE8", "F1FFF3"]}
ALPHAS = {0, 64, 128, 192, 255}
SPECS = [("Mark", 32, 8, 12, True), ("ResonanceBurst", 96, 8, 24, False),
         ("GuardLoop", 64, 8, 12, True), ("GuardBreak", 64, 6, 24, False)]
BACKGROUNDS = {"olive": "#808449", "earth": "#98734C", "dark": "#23302E"}
FONT = ImageFont.load_default(size=10)
frames, report = {}, {"passed": True, "animations": {}}

for name, size, count, fps, loop in SPECS:
    png = ART / f"{name}.png"
    img = Image.open(png)
    data = json.loads((ART / f"{name}.json").read_text())
    assert img.mode == "RGBA" and img.size == (size * count, size), name
    assert (data["fps"], data["frameCount"], data["loop"], data["ppu"]) == (fps, count, loop, 32)
    assert data["pivot"] == {"x": size / 2, "y": size / 2}
    assert data["coordinateOrigin"] == "top-left"
    assert data["sheetSize"] == {"w": size * count, "h": size}
    assert data["frameSize"] == {"w": size, "h": size}
    assert data["border"] == data["padding"] == 0
    for r, g, b, a in img.getdata():
        assert a in ALPHAS, (name, "alpha", a)
        if a:
            assert (r, g, b) in PALETTE, (name, "RGB", (r, g, b))
        else:
            assert (r, g, b) == (0, 0, 0), (name, "transparent RGB")
    bounds, margins, centres = [], [], []
    frames[name] = []
    peak_white, coverage = [], []
    for i in range(count):
        entry = data["frames"][i]
        assert entry["frame"] == {"x": i * size, "y": 0, "w": size, "h": size}
        assert entry["rotated"] is False and entry["trimmed"] is False
        f = img.crop((i * size, 0, (i + 1) * size, size))
        frames[name].append(f)
        box = f.getbbox()
        bounds.append(box)
        if box:
            margin = min(box[0], box[1], size - box[2], size - box[3])
            assert margin >= 2, (name, i, "clipped", box)
            margins.append(margin)
            centre = ((box[0] + box[2]) / 2, (box[1] + box[3]) / 2)
            assert centre == (size / 2, size / 2), (name, i, "centre", centre)
            centres.append(centre)
            pixels = list(f.getdata())
            peak_white.append(sum(p[:3] == (241, 255, 243) and p[3] > 0 for p in pixels))
            coverage.append(sum(p[3] > 0 for p in pixels))
    assert loop or not frames[name][-1].getbbox(), (name, "last frame not clear")
    if name.startswith("Guard"):
        for f in frames[name]:
            assert f.crop((24, 16, 40, 48)).getbbox() is None, (name, "character obscured")
    if name == "ResonanceBurst":
        assert data["impactFrame"] == 2
        for f in frames[name]:
            for y in range(size):
                for x in range(size):
                    assert not f.getpixel((x, y))[3] or math.hypot(x + .5 - 48, y + .5 - 48) <= 40
    loop_diff = None
    if loop:
        def difference(a, b):
            return sum(abs(x-y) for x,y in zip(a.tobytes(), b.tobytes()))
        diffs = [difference(frames[name][i], frames[name][(i + 1) % count]) for i in range(count)]
        assert diffs[-1] <= max(diffs[:-1]), (name, "loop seam exceeds normal motion")
        loop_diff = {"cyclicFrameDifferences": diffs, "seamWithinNormalStep": True}
        assert frames[name][0].tobytes() != frames[name][-1].tobytes(), "Duplicated first frame"
    report["animations"][name] = {
        "sha256": hashlib.sha256(png.read_bytes()).hexdigest(),
        "sheetSize": list(img.size), "frameCount": count, "fps": fps, "loop": loop,
        "boundsPerFrame": bounds, "minimumClearMarginPx": min(margins),
        "allNonEmptyBoundsCentred": True, "paletteAndAlphaExact": True,
        "lastFrameTransparent": not bool(frames[name][-1].getbbox()),
        "maximumPeakWhitePixels": max(peak_white), "effectPixelsPerFrame": coverage,
        "loopCheck": loop_diff,
    }

assert frames["GuardLoop"][0].tobytes() == frames["GuardBreak"][0].tobytes(), "Guard transition mismatch"
report["guardBreakFrame0MatchesGuardLoopFrame0"] = True

# Contact sheets: each original cell remains at exactly 1x, then the entire
# image is scaled by integer replication. Backgrounds only exist in docs.
for bgname, bg in BACKGROUNDS.items():
    contact = Image.new("RGB", (800, 430), bg)
    d = ImageDraw.Draw(contact)
    d.text((12, 8), f"VONG AM / {bgname.upper()} {bg} / NATIVE 1X", font=FONT, fill="#F1FFF3")
    y = 30
    for name, size, count, fps, loop in SPECS:
        d.text((12, y), f"{name} / {fps} FPS / {'LOOP' if loop else 'ONE SHOT'}", font=FONT, fill="#F1FFF3")
        y += 15
        for i, f in enumerate(frames[name]):
            x = 12 + i * size
            contact.paste(f, (x, y), f)
            d.text((x, y + size + 1), str(i), font=FONT, fill="#F1FFF3")
        y += size + 16
    for scale in [1, 4]:
        contact.resize((contact.width * scale, contact.height * scale), Image.Resampling.NEAREST).save(OUT / f"contact-{bgname}-{scale}x.png")

    # Four simultaneous animations, time in absolute 24 Hz ticks, 2 seconds.
    # Nonloops replay once per second with a transparent hold after consumption.
    gif_frames = []
    for tick in range(48):
        board = Image.new("RGB", (256, 272), bg)
        draw = ImageDraw.Draw(board)
        for j, (name, size, count, fps, loop) in enumerate(SPECS):
            cx, cy = (j % 2) * 128, (j // 2) * 136
            index = (tick // 2) % count if loop else min(tick % 24, count - 1)
            f = frames[name][index]
            draw.text((cx + 6, cy + 3), name, font=FONT, fill="#F1FFF3")
            board.paste(f, (cx + (128-size)//2, cy + 21 + (112-size)//2), f)
        gif_frames.append(board)
    for scale in [1, 4]:
        seq = [im.resize((256*scale, 272*scale), Image.Resampling.NEAREST) for im in gif_frames]
        # GIF uses centiseconds: these durations add to precisely two seconds.
        durations = [round((i+1)*100/24)*10 - round(i*100/24)*10 for i in range(48)]
        seq[0].save(OUT / f"animated-{bgname}-{scale}x.gif", save_all=True,
                    append_images=seq[1:], duration=durations, loop=0, disposal=2, optimize=False)

# Review board compares representative poses on all requested backgrounds.
overview = Image.new("RGB", (768, 520), "#23302E")
d = ImageDraw.Draw(overview)
for col, (bgname, bg) in enumerate(BACKGROUNDS.items()):
    x = col * 256
    d.rectangle((x, 0, x+255, 519), fill=bg)
    d.text((x+10, 8), f"{bgname.upper()} / {bg}", font=FONT, fill="#F1FFF3")
    for row, (name, size, count, fps, loop) in enumerate(SPECS):
        y = 32 + row * 120
        f = frames[name][2 if name == "ResonanceBurst" else 0]
        d.text((x+8, y+4), name, font=FONT, fill="#F1FFF3")
        overview.paste(f, (x + 144 - size//2, y + 64 - size//2), f)
overview.resize((1536, 1040), Image.Resampling.NEAREST).save(OUT / "overview.png")
(OUT / "validation.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
print(json.dumps(report, indent=2))
