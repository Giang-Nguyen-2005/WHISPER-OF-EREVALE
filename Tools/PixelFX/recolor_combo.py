"""Moves the combo badge from magenta to the gold of the UI and removes its soft halo.

    python Tools/PixelFX/recolor_combo.py

Run it after export-hud.mjs, which draws the badge in magenta. Running it twice changes nothing.
"""
from pathlib import Path
import numpy as np
from PIL import Image

DIR = Path(__file__).resolve().parents[2] / "Assets/_Game/Art/PixelFX/Resources/HudFX"
STEPS = np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in ("0B0E14", "3A2616", "6B4726", "A97836", "E3B45C", "FFE9A8", "FFFFFF")])
for path in sorted(DIR.glob("Combo_*.png")):
    a = np.asarray(Image.open(path).convert("RGBA")).astype(int)
    light = a[..., :3].max(2) * 0.55 + a[..., 1] * 0.45  # magenta has no green, white has
    grey = np.ptp(a[..., :3], axis=2) < 12
    if (a[..., 3] > 0).any() and not ((a[..., 0] > a[..., 1] + 40) & (a[..., 2] > a[..., 1] + 40)).any():
        print(path.name, "already gold"); continue
    out = np.zeros_like(a)
    out[..., :3] = STEPS[np.clip((light / 256 * len(STEPS)).astype(int), 0, len(STEPS) - 1)]
    out[grey & (light < 60), :3] = STEPS[0]
    out[..., 3] = np.where(a[..., 3] >= 110, 255, 0)
    out[out[..., 3] == 0] = 0
    Image.fromarray(out.astype("uint8"), "RGBA").save(path); print(path.name)
