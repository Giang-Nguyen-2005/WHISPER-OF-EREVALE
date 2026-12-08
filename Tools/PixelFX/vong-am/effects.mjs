// Native-resolution PixelFX effects. Every draw is a pure function of absolute time.
// No simulation state, per-frame randomness, antialiasing, additive light or blur.
export const PALETTE = ["#233B54", "#315979", "#347F9B", "#55C8CF", "#A5EEE8", "#F1FFF3"];
const TAU = Math.PI * 2;
const packed = PALETTE.map(h => {
  const n = parseInt(h.slice(1), 16);
  return ((n & 255) << 16) | (n & 0xff00) | (n >>> 16);
});
const ink = (i, a = 255) => (packed[i] | (a << 24)) >>> 0;
const phase = (a, b) => Math.atan2(Math.sin(a - b), Math.cos(a - b));
const frameAt = (t, fps) => Math.round(t * fps);

// Shader samples pixel centres. Opposite pixels share the same geometry about
// the exact cell centre, including even-sized cells whose centre is between pixels.
function field(p, rx, ry, fn) {
  p.each(-rx, -ry, rx, ry, (x, y, sx, sy) => {
    const c = fn(x, y);
    if (c) p.put(sx, sy, c);
  });
}

function mark(p, t) {
  const theta = TAU * t / (8 / 12);
  const pulse = Math.cos(theta);
  field(p, 14, 14, (x, y) => {
    // Hollow 14 x 18 diamond, two continuous orbiting strokes outside it.
    const d = Math.abs(x) / 7 + Math.abs(y) / 9.6;
    const a = Math.atan2(y / 11, x / 10);
    const orbit = Math.abs(Math.sqrt((x / 10) ** 2 + (y / 11) ** 2) - 1);
    const u = Math.min(Math.abs(phase(a, theta / 2)), Math.abs(phase(a, theta / 2 + Math.PI)));
    if (orbit < .075 && u < .25) return ink(u < .12 ? 4 : 3);
    if (orbit < .075 && u < .56) return ink(2, 192);
    if (d > 1 || d < .64) return 0;
    if (d > .87) return ink(0);
    if (d < .72) return ink(2);
    return ink(Math.abs(y) > 5 && pulse > .35 ? 4 : 3);
  });
}

function guard(p, t, flash = false) {
  const theta = TAU * t / (8 / 12);
  field(p, 23, 27, (x, y) => {
    const r = Math.sqrt((x / 22) ** 2 + (y / 26) ** 2);
    if (r > 1 || r < .914) return 0;
    const a = Math.atan2(y / 26, x / 22);
    const u = Math.min(...[0, 1].map(i => Math.abs(phase(a, theta / 2 + i * Math.PI))));
    if (flash) return ink(r > .97 ? 3 : u < .12 ? 5 : 4);
    if (r > .974) return ink(0);
    if (u < .11) return ink(4);
    if (u < .27) return ink(3);
    if (r < .94) return ink(2);
    return ink(3, Math.cos(theta) > .5 ? 255 : 192);
  });
}

// Eight fixed shard identities: arc centre, direction and facet remain persistent.
// Opposite pairs keep the origin stable and make the silhouette readable at 1x.
const shards = Object.freeze(Array.from({length: 8}, (_, i) => Object.freeze({
  angle: (i + .5) * TAU / 8,
  dx: Math.cos((i + .5) * TAU / 8),
  dy: Math.sin((i + .5) * TAU / 8),
})));

function guardBreak(p, t) {
  const f = frameAt(t, 24);
  if (f >= 5) return;
  if (f === 0) return guard(p, 0);
  if (f === 1) return guard(p, 0, true);
  const travel = [0, 0, 1, 2, 3][f];
  const half = [0, 0, .25, .18, .12][f];
  const alpha = [255, 255, 255, 128, 64][f];
  for (const s of shards) {
    const ox = Math.round(s.dx * travel), oy = Math.round(s.dy * travel);
    field(p, 30, 31, (x, y) => {
      const xx = x - ox, yy = y - oy;
      const r = Math.sqrt((xx / 22) ** 2 + (yy / 26) ** 2);
      const u = phase(Math.atan2(yy / 26, xx / 22), s.angle);
      if (r > 1 || r < .925 || Math.abs(u) > half) return 0;
      return ink(r > .974 ? 1 : u < -.04 ? 4 : 3, alpha);
    });
  }
}

function burst(p, t) {
  const f = frameAt(t, 24);
  if (f >= 7) return;
  field(p, 41, 41, (x, y) => {
    const r = Math.hypot(x, y), a = Math.atan2(y, x);
    if (f === 0) {
      const d = Math.abs(x) + Math.abs(y);
      return d <= 2 ? ink(4) : d <= 4 && Math.min(Math.abs(x), Math.abs(y)) < 1 ? ink(2) : 0;
    }
    if (f === 1) {
      if (r <= 16 && r >= 12.5) return ink(r > 15 ? 1 : r < 13.5 ? 2 : 3);
      if (r <= 3) return ink(4);
      return 0;
    }
    const sector = Math.min(...shards.map(s => Math.abs(phase(a, s.angle))));
    if (f === 2) {
      // Main ring radius exactly 40; the bright core occupies only 12 pixels.
      if (r <= 40 && r >= 36) return ink(r > 39 ? 0 : r < 37.2 ? 2 : sector < .11 ? 4 : 3);
      const d = Math.abs(x) + Math.abs(y);
      if (d <= 2) return ink(5);
      if (d <= 5 && Math.min(Math.abs(x), Math.abs(y)) < 1) return ink(4);
      // Eight short radial rays inside the wave, not long screen-filling spikes.
      if (r >= 24 && r <= 32 && sector * r < (r < 28 ? 1.4 : .8)) return ink(r < 29 ? 3 : 4);
      return 0;
    }
    if (f === 3 && r <= 40 && r >= 38.2 && sector < .27)
      return ink(r > 39.3 ? 1 : 3, 192);
    if (f === 4 && r <= 40 && r >= 38.8 && sector < .14)
      return ink(2, 128);
    // Persistent arc fragments: 34 -> 36 -> 38 -> 39.5 px, decreasing span.
    const rr = [0, 0, 0, 34, 36, 38, 39.5][f];
    const span = [0, 0, 0, .10, .085, .065, .05][f];
    const thickness = f < 5 ? 2 : 1.4;
    if (r <= rr && r >= rr - thickness && sector < span)
      return ink(f <= 4 ? 3 : 2, [0, 0, 0, 192, 128, 128, 64][f]);
    return 0;
  });
}

export function effects() {
  return [
    {name: "Mark", size: 32, count: 8, fps: 12, loop: true, draw: mark},
    {name: "ResonanceBurst", size: 96, count: 8, fps: 24, loop: false, impactFrame: 2, draw: burst},
    {name: "GuardLoop", size: 64, count: 8, fps: 12, loop: true, draw: (p, t) => guard(p, t)},
    {name: "GuardBreak", size: 64, count: 6, fps: 24, loop: false, draw: guardBreak},
  ].map(e => {
    const meta = {name: e.name, size: [e.size, e.size], origin: [e.size / 2, e.size / 2],
      fps: e.fps, loop: e.loop, duration: (e.count - (e.loop ? 0 : 1)) / e.fps, bg: "none"};
    return {...e, id: `vong-am/${e.name}`, meta, mod: {meta, draw: e.draw}};
  });
}
