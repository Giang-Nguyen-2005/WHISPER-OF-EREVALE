Pixel Winter Tileset Lite
=========================

A free sample of the Pixel Winter Tileset: 16 x 16 top-down winter tiles
with full 47-tile autotiles for Godot 4 and Tiled, snowy and Christmas
props, a village cabin by day, by night and decorated for Christmas, an
animated villager, a workshop elf, a snow rabbit, a twinkling light string
and falling snow.

NEW IN v3 (North Pole & Christmas)
  A small taste of the v3 update: the small log cabin decorated for
    Christmas (day, night and a 4-frame twinkle), 6 Christmas props (a gift,
    a candy cane, a door wreath, a decorated tree, a snowman with a Santa
    hat and a golden bell), one multicolor light string that twinkles, and a
    workshop elf who idles and walks in 4 directions.

NEW IN v2
  The skating rink autotile, the small log cabin with a night version, 9
    winter props, a white rabbit, chimney smoke, ice sparkles, light falling
    snow and a villager in a red coat who idles, walks and skates in 4
    directions.

WHAT'S INSIDE
  2 terrain pairs x 54 tiles: snow on grass, skating rink on snow
  23 props: pine small, pine, bush snow, rock snow, snowman, fence h, fence
    post, gift red, firewood stack, sled red, snowman top hat, lantern
    double, bench snowy, hot chocolate stand, ice fishing hole rod, snowbank
    large, spruce frosted, xmas tree small, gift red gold, candy cane, door
    wreath, snowman santa hat, golden bell
  1 cabin (day, night, and decorated for Christmas with a twinkling night
    loop)
  2 characters (16 x 32, 20 animations, 104 frames): a villager in a red
    coat and a workshop elf; 1 animal (white rabbit)
  1 light string (multicolor, 4-frame twinkle), chimney smoke, ice sparkles
    and falling snow
  Godot 4 TileSets and SpriteFrames, Tiled tilesets with Wang sets

FOLDERS
  willosuna_winter/x1/tilesets/<pair>.png   16 x 16 tiles, 8 columns
      tiles 0-46: the 47-tile blob autotile (terrain A over terrain B)
      tiles 47-49: extra fill variants of A, 50-53: fills of B
  willosuna_winter/x1/props/ and props/christmas/   pivot bottom centre
  willosuna_winter/x1/buildings/ and buildings/christmas/
  willosuna_winter/x1/characters/, animals/, effects/, lights/
  willosuna_winter/x1/overlays/   320 x 180 frames, tile both ways
  willosuna_winter/x2/ and x4/   the same files at 2x and 4x
  willosuna_winter/godot/   TileSets and SpriteFrames for Godot 4
  willosuna_winter/tiled/<pair>.tsx    Tiled tileset with a Wang set
  willosuna_winter/manifest.json   every tile and sprite

GODOT 4 (4.3+)
  Add a TileMapLayer, set its Tile Set to willosuna_winter/godot/<pair>.tres
  and paint with the Terrains tab (terrain set 0). Or from code:
  set_cells_terrain_connect(cells, 0, 0). Characters and the decorated
  cabin: AnimatedSprite2D + the .tres in willosuna_winter/godot/.

TILED
  Add willosuna_winter/tiled/<pair>.tsx to your map and paint with the Wang
  brush (Terrain Sets panel).

UNITY / GAMEMAKER / OTHERS
  Import with point filtering and no compression. manifest.json lists
  every tile's 8-neighbour mask (N=1 NE=2 E=4 SE=8 S=16 SW=32 W=64
  NW=128), the same layout used by Rule Tiles and most 47-tile autotile
  scripts. Strips and single frames for every animation.

THE FULL PACK
  Pixel Winter Tileset: 3500 sprites and tiles, 13 terrain pairs, 41
    buildings with night versions (the village, the village at Christmas and
    the North Pole), Santa, 8 elf outfits and carolers (24 characters in
    all), reindeer and a sleigh, 175 props, light strings in 4 colors,
    animated weather and Godot demos.
  https://willosuna.itch.io/pixel-winter-tileset

LICENSE
  Free for commercial use, royalty free, no attribution required. Reselling or
  redistributing the image files as an asset pack is not permitted. Full
  terms in LICENSE.txt
