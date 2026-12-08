"""Copy artist-v2 outputs without modifying art; normalize nested arrays for JsonUtility."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, default=Path('C:/Users/Giang/stylized-vfx-lab/public/erevale-camp-v1/artist-v2'))
    args = parser.parse_args()
    source = args.source.resolve()
    root = Path(__file__).resolve().parents[1]
    destination = root / 'Assets/_Game/Art/Camp/ArtistV2'
    destination.mkdir(parents=True, exist_ok=True)
    manifest = json.loads((source / 'manifest.json').read_text(encoding='utf-8'))
    animations = json.loads((source / 'animations.json').read_text(encoding='utf-8'))
    tiles = json.loads((source / 'tiles.json').read_text(encoding='utf-8'))
    layout = json.loads((source / 'layout.json').read_text(encoding='utf-8'))
    files = {'manifest.json', 'animations.json', 'tiles.json', 'layout.json', 'palette.json', tiles['atlas']['file']}
    files.update(item['file'] for item in manifest['staticSprites'])
    files.update(item['file'] for item in animations['animations'])
    for name in ['source/provenance.json', 'source/style-reference.json']:
        if (source / name).exists():
            files.add(name)
    hashes = {}
    for name in sorted(files):
        original = (source / name).resolve()
        original.relative_to(source)
        target = destination / name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(original, target)
        hashes[name] = hashlib.sha256(target.read_bytes()).hexdigest()
    for layer in layout['groundLayers']:
        layer['tiles'] = [cell for row in layer.pop('rows') for cell in row]
    layout['boundary']['points'] = [dict(x=x, y=y) for x, y in layout['boundary']['points']]
    (destination / 'layout-unity.json').write_text(json.dumps(layout, ensure_ascii=False, indent=2), encoding='utf-8')
    (root / 'Logs').mkdir(exist_ok=True)
    (root / 'Logs/ArtistCamp-source-assets.json').write_text(json.dumps({'source': str(source), 'files': hashes}, indent=2), encoding='utf-8')
    print(json.dumps({'copied': len(files), 'animations': len(animations['animations']), 'instances': len(layout['instances']), 'destination': str(destination)}))


if __name__ == '__main__':
    main()
