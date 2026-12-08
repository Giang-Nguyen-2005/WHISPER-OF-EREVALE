import {resolve, join} from "node:path";
import {pathToFileURL} from "node:url";
import {writeFileSync} from "node:fs";
import assert from "node:assert/strict";
import {effects} from "./effects.mjs";
const root = resolve(process.argv[2] || join(process.env.USERPROFILE, "pixelfx"));
const {createFrame, painterFor, createFx, composite} = await import(pathToFileURL(join(root, "src/core/index.js")));
const {renderFrames} = await import(pathToFileURL(join(root, "tools/lib/fxlib.mjs")));
const report = {};
for (const e of effects()) {
  const renderAt = (t) => {
    const f = createFrame(e.size, e.size);
    e.mod.draw(painterFor(f).place(...e.meta.origin), t, {});
    return composite(f, new Uint8ClampedArray(e.size * e.size * 4));
  };
  const sequential = renderFrames(e, {actor: false});
  // Sample in reverse order as well: direct time sampling must match sequential
  // pipeline playback exactly, including frame zero and the transparent ending.
  for (let i = e.count - 1; i >= 0; i--) {
    assert.deepEqual(renderAt(i / e.fps), sequential.frames[i].clear);
    const inst = createFx(e.mod, {x: e.size / 2, y: e.size / 2});
    inst.update(i / e.fps);
    const f = createFrame(e.size, e.size);
    inst.draw(f);
    assert.deepEqual(composite(f, new Uint8ClampedArray(e.size * e.size * 4)), sequential.frames[i].clear);
  }
  if (e.loop) assert.deepEqual(renderAt(e.meta.duration), renderAt(0));
  report[e.name] = {absoluteTimeMatchesSequential: true, reverseOrderIndependent: true,
    ...(e.loop ? {exactPeriodClosure: true} : {})};
}
writeFileSync(new URL("../../../docs/VongAm/timing-validation.json", import.meta.url), JSON.stringify(report, null, 2) + "\n");
console.log(JSON.stringify(report, null, 2));
