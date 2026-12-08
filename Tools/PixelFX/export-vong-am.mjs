import {mkdirSync, writeFileSync} from "node:fs";
import {resolve, join} from "node:path";
import {pathToFileURL, fileURLToPath} from "node:url";
import {effects, PALETTE} from "./vong-am/effects.mjs";

const project = resolve(fileURLToPath(new URL("../../", import.meta.url)));
const root = resolve(process.argv[2] || join(process.env.USERPROFILE, "pixelfx"));
const {renderFrames} = await import(pathToFileURL(join(root, "tools/lib/fxlib.mjs")));
const {encodePNG} = await import(pathToFileURL(join(root, "tools/lib/png.mjs")));
const dest = join(project, "Assets/_Game/Art/PixelFX/VongAm");
mkdirSync(dest, {recursive: true});
for (const e of effects()) {
  const r = renderFrames(e, {seed: 32032, actor: false, bg: "none"});
  if (r.n !== e.count) throw Error(`${e.name}: wrong frame count`);
  // Copy straight RGBA bytes. PixelFX canvas.paste() composites RGB against black
  // on transparent canvases; that would premultiply alpha and change the palette.
  // The stock spriteSheet() also packs a grid. Use a lossless one-row adapter.
  const w = r.w * r.n, rgba = new Uint8ClampedArray(w * r.h * 4);
  r.frames.forEach((f, i) => {
    for (let y = 0; y < r.h; y++) rgba.set(f.clear.subarray(y * r.w * 4, (y + 1) * r.w * 4), (y * w + i * r.w) * 4);
  });
  const frames = r.frames.map((_, i) => ({
    filename: `${e.name}_${String(i).padStart(2, "0")}`,
    frame: {x: i * r.w, y: 0, w: r.w, h: r.h}, rotated: false, trimmed: false,
    spriteSourceSize: {x: 0, y: 0, w: r.w, h: r.h}, sourceSize: {w: r.w, h: r.h}, duration: 1000 / e.fps,
  }));
  const json = {
    name: e.name, frameSize: {w: r.w, h: r.h}, sheetSize: {w, h: r.h},
    coordinateOrigin: "top-left", fps: e.fps, frameCount: r.n, loop: e.loop,
    ppu: 32, pivot: {x: r.w / 2, y: r.h / 2}, pivotUnits: "pixels-from-top-left",
    padding: 0, border: 0, ...(e.impactFrame !== undefined ? {impactFrame: e.impactFrame} : {}),
    palette: PALETTE, alphaLevels: [0, 64, 128, 192, 255], frames,
    meta: {app: "PixelFX / VongAm native raster exporter", image: `${e.name}.png`,
      size: {w, h: r.h}, format: "RGBA8888", scale: "1",
      frameTags: [{name: e.name, from: 0, to: r.n - 1, direction: "forward"}],
      pixelfx: {id: e.id, name: e.name, fps: e.fps, loop: e.loop, frames: r.n,
        frameSize: [r.w, r.h], pivot: [r.w / 2, r.h / 2], columns: r.n, ppu: 32}},
  };
  // Write metadata first so Unity never encounters a PNG lacking its companion.
  writeFileSync(join(dest, e.name + ".json"), JSON.stringify(json, null, 2) + "\n");
  writeFileSync(join(dest, e.name + ".png"), encodePNG(w, r.h, rgba));
  console.log(`${e.name}: ${w}x${r.h}, ${r.n} frames @ ${e.fps} FPS`);
}
