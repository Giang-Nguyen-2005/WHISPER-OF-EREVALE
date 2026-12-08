using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class SurvivalTerrainChunk : MonoBehaviour
{
    public Grid grid;
    public Tilemap ground, details;
    public int LayoutVariant { get; private set; }
    public int ActivePropCount { get; private set; }
    private TileBase[] groundBuffer, detailBuffer;
    private bool[] tier1, tier2;
    private readonly List<BiomeProp> propPool = new List<BiomeProp>();
    private readonly List<Candidate> macroProps = new List<Candidate>();
    private Transform propContainer, boundPlayer;
    private SurvivalBiome paintedBiome;
    private Vector2Int paintedCoordinate;
    private bool painted;
    private struct Candidate { public int index; public float x, downY; public string id; }

    public void Paint(SurvivalBiome biome, Vector2Int coordinate, Transform player = null)
    {
        if (painted && paintedBiome == biome && paintedCoordinate == coordinate && player == boundPlayer) return;
        int side = biome.tilesPerSide, halo = side + 4, cells = side * side;
        if (groundBuffer == null || groundBuffer.Length != cells)
        {
            groundBuffer = new TileBase[cells]; detailBuffer = new TileBase[cells];
            tier1 = new bool[halo * halo]; tier2 = new bool[halo * halo];
            ground.ClearAllTiles(); details.ClearAllTiles();
        }
        int startX = coordinate.x * side - side / 2, startY = coordinate.y * side - side / 2;
        grid.cellSize = new Vector3(biome.CellSize, biome.CellSize, 1);
        grid.transform.localPosition = new Vector3(-biome.ChunkSize / 2, -biome.ChunkSize / 2, 0);
        for (int y = 0; y < halo; y++) for (int x = 0; x < halo; x++)
            tier1[x + y * halo] = biome.IsTier1(startX + x - 2, startY + y - 2);
        for (int y = 1; y < halo - 1; y++) for (int x = 1; x < halo - 1; x++)
        {
            int wx = startX + x - 2, wy = startY + y - 2; bool allowed = (double)wx * wx + (double)wy * wy > 72;
            for (int dy = -1; dy <= 1 && allowed; dy++) for (int dx = -1; dx <= 1; dx++)
                if (!tier1[x + dx + (y + dy) * halo]) allowed = false;
            tier2[x + y * halo] = allowed && biome.RawTier2(wx, wy);
        }
        for (int y = 0; y < side; y++) for (int x = 0; x < side; x++)
        {
            int wx = startX + x, wy = startY + y, i = x + y * side, h = x + 2 + (y + 2) * halo;
            uint random = BiomeNoise.Hash(wx, -wy, biome.seed + 17);
            int indexA = tier1[h] ? TileIndex(tier1, h, halo, biome.maskLut, random, false) : 50 + (int)(random % 4);
            groundBuffer[i] = biome.tier1Tiles[indexA];
            detailBuffer[i] = tier2[h] ? biome.tier2Tiles[TileIndex(tier2, h, halo, biome.maskLut, random, true)] : null;
        }
        var bounds = new BoundsInt(0, 0, 0, side, side, 1);
        ground.SetTilesBlock(bounds, groundBuffer); details.SetTilesBlock(bounds, detailBuffer);
        ground.color = details.color = biome.groundColor;
        PlaceProps(biome, coordinate, player);
        paintedBiome = biome; paintedCoordinate = coordinate; boundPlayer = player; painted = true;
    }
    private static int TileIndex(bool[] values, int p, int stride, int[] lut, uint h, bool second)
    {
        bool n = values[p + stride], e = values[p + 1], s = values[p - stride], w = values[p - 1];
        int mask = (n ? 1 : 0) | (n && e && values[p + stride + 1] ? 2 : 0) | (e ? 4 : 0) |
            (e && s && values[p - stride + 1] ? 8 : 0) | (s ? 16 : 0) | (s && w && values[p - stride - 1] ? 32 : 0) |
            (w ? 64 : 0) | (w && n && values[p + stride - 1] ? 128 : 0);
        return mask == 255 ? second ? 46 + (int)(h % 4) : h % 5 < 3 ? 46 : 47 + (int)(h % 3) : lut[mask];
    }
    private void PlaceProps(SurvivalBiome b, Vector2Int coordinate, Transform player)
    {
        if (propContainer == null) { propContainer = new GameObject("Pooled landmarks").transform; propContainer.SetParent(transform, false); }
        ActivePropCount = 0;
        int side = b.tilesPerSide, cell = b.macroCellTiles;
        int minX = coordinate.x * side - side / 2, minY = coordinate.y * side - side / 2;
        int cx0 = Mathf.FloorToInt((minX - 4f) / cell), cx1 = Mathf.FloorToInt((minX + side + 4f) / cell);
        int cy0 = Mathf.FloorToInt((-minY - side - 4f) / cell), cy1 = Mathf.FloorToInt((-minY + 4f) / cell);
        for (int cy = cy0; cy <= cy1; cy++) for (int cx = cx0; cx <= cx1; cx++)
        {
            Macro(b, cx, cy);
            foreach (var p in macroProps)
            {
                Vector2 native = new Vector2(p.x, -p.downY);
                var owner = new Vector2Int(Mathf.FloorToInt((native.x + side / 2f) / side), Mathf.FloorToInt((native.y + side / 2f) / side));
                if (owner != coordinate) continue;
                if (ActivePropCount == propPool.Count)
                {
                    var obj = new GameObject("Landmark"); obj.transform.SetParent(propContainer, false); propPool.Add(obj.AddComponent<BiomeProp>());
                }
                var prop = propPool[ActivePropCount++];
                prop.Configure(b, b.props[p.index], native * b.CellSize, player, p.id); prop.gameObject.SetActive(true);
            }
        }
        for (int i = ActivePropCount; i < propPool.Count; i++) propPool[i].gameObject.SetActive(false);
    }
    private void Macro(SurvivalBiome b, int cx, int cy)
    {
        macroProps.Clear();
        if (cx == 0 && cy == 0) for (int i = 0; i < b.spawnProps.Length; i++)
        {
            var p = b.spawnProps[i]; macroProps.Add(new Candidate { index = p.propIndex, x = p.x, downY = p.y, id = "spawn:" + i });
        }
        int cell = b.macroCellTiles; uint h = BiomeNoise.Hash(cx, cy, b.seed + 4001);
        if (h % 100 < b.stampChancePercent)
        {
            int ax = cx * cell + 2 + (int)((h >> 8) % (uint)(cell - 4));
            int ay = cy * cell + 2 + (int)((h >> 14) % (uint)(cell - 4));
            if ((double)ax * ax + (double)ay * ay >= 68)
            {
                bool water = b.IsTier2(ax, -ay), valid = true;
                if (water) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (!b.IsTier2(ax + dx, -(ay + dy))) valid = false;
                int choices = 0;
                foreach (var stamp in b.stamps) if (Matches(stamp, water)) choices++;
                if (valid && choices > 0)
                {
                    int selected = (int)((h >> 20) % (uint)choices); SurvivalBiome.Stamp chosen = null;
                    foreach (var stamp in b.stamps) if (Matches(stamp, water) && selected-- == 0) { chosen = stamp; break; }
                    for (int i = 0; i < chosen.items.Length; i++)
                    {
                        var p = chosen.items[i]; float x = ax + p.x, y = ay + p.y;
                        if (!water && b.IsTier2(Mathf.FloorToInt(x + 0.5f), -Mathf.FloorToInt(y + 0.5f))) continue;
                        macroProps.Add(new Candidate { index = p.propIndex, x = x, downY = y, id = "stamp:" + cx + ":" + cy + ":" + i });
                    }
                }
            }
        }
        for (int y = 0; y < cell; y++) for (int x = 0; x < cell; x++)
        {
            int wx = cx * cell + x, wy = cy * cell + y;
            if ((double)wx * wx + (double)wy * wy < 64 || b.IsTier2(wx, -wy)) continue;
            uint mh = BiomeNoise.Hash(wx, wy, b.seed + 9011);
            if (mh % (uint)b.microModulus != 0) continue;
            bool close = false;
            foreach (var p in macroProps) if ((wx - p.x) * (wx - p.x) + (wy - p.downY) * (wy - p.downY) < 6) { close = true; break; }
            if (!close) macroProps.Add(new Candidate { index = b.microProps[(mh >> 12) % (uint)b.microProps.Length], x = wx + 0.5f, downY = wy + 0.5f, id = "micro:" + wx + ":" + wy });
        }
    }
    private static bool Matches(SurvivalBiome.Stamp stamp, bool water) => water ? stamp.terrain == "tier2" || stamp.terrain == "tier2_edge" : stamp.terrain == "land" || stamp.terrain == "tier1";
}
