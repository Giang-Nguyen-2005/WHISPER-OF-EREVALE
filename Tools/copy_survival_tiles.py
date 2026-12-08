"""Copy only the selected terrain sources; keep the downloaded collection intact."""
import hashlib
import json
from pathlib import Path
import shutil

root = Path(__file__).resolve().parents[1]
source = root / 'Assets/Art/Tile-New-Collection'
destination = root / 'Assets/_Game/Art/SurvivalBiomes'
fantasy = source / 'top-down-collection-pack/top-down-collection-pack'
winter = source / 'pixel-winter-tileset-demo-v3'
files = {
    'Forest.png': fantasy / 'Topview Fantasy Patreon Collection/Top-Down-Forest/PNG/top-down-forest-tileset.png',
    'Dungeon.png': fantasy / 'Topview Fantasy Patreon Collection/single-dungeon-crawler/PNG/dungeon-tileset.png',
    'Snow.png': winter / 'willosuna_winter/x1/tilesets/snow_on_grass.png',
    'Ice.png': winter / 'willosuna_winter/x1/tilesets/skating_rink_on_snow.png',
    'Snowbank.png': winter / 'willosuna_winter/x1/props/snowbank_large.png',
    'SnowBush.png': winter / 'willosuna_winter/x1/props/bush_snow.png',
    'Winter-manifest.json': winter / 'willosuna_winter/manifest.json',
    'Licenses/Ansimuz.txt': fantasy / 'public-license.txt',
    'Licenses/Willosuna.txt': winter / 'LICENSE.txt',
}
inventory = {}
for name, original in files.items():
    target = destination / name
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(original, target)
    inventory[name] = {'source': str(original.relative_to(root)), 'sha256': hashlib.sha256(target.read_bytes()).hexdigest()}
(root / 'Logs').mkdir(exist_ok=True)
(root / 'Logs/SurvivalBiomes-source-assets.json').write_text(json.dumps(inventory, indent=2), encoding='utf-8')
print(json.dumps({'selectedFiles': len(files), 'pngs': 6, 'destination': str(destination)}))
