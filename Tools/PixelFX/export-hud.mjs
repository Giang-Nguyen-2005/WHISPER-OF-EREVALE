import {resolve, dirname} from "node:path";
import {pathToFileURL} from "node:url";
import {readFileSync, writeFileSync} from "node:fs";
const root = resolve(process.argv[2]);
const {loadEffect, renderFrames, spriteSheet} = await import(pathToFileURL(resolve(root,"tools/lib/fxlib.mjs")));
const dest = "Assets/_Game/Art/PixelFX/Resources/HudFX/";
for (const count of [10,20,30,0]) {
  const fx = await loadEffect(count ? "ui/combo-counter" : "ui/health-bar-hit");
  if (!count) {
    // Keep all original simulation, but render only chips, sparks and light.
    const src = readFileSync(fx.file,"utf8").replace(/from "([^"]+)"/g,(_,p)=>'from "'+pathToFileURL(resolve(dirname(fx.file),p)).href+'"');
    const variant = src.replace(/draw\(p\) \{[\s\S]*?bits.draw\(p\);/, "draw(p) { bits.draw(p);");
    if (variant === src) throw Error("Unexpected health bar source");
    fx.mod = await import("data:text/javascript;base64,"+Buffer.from(variant).toString("base64"));
  }
  const r=renderFrames(fx,{options:count?{count}:{}});
  const name=count?"Combo_"+count:"HealthHit";
  const sheet=spriteSheet(fx,r,name);
  writeFileSync(dest+name+".png",sheet.png);
  writeFileSync(dest+name+".json",JSON.stringify(sheet.json));
  console.log(name,r.n,r.w,r.h);
}
