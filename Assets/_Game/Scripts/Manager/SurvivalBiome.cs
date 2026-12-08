using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Erevale/Survival Biome")]
public class SurvivalBiome : ScriptableObject
{
    public enum Style { Forest, Snow, Ruins, Desert }
    public Style style;
    public string biomeId;
    public int seed = 1741;
    public int tilesPerSide = 64, tilePixels = 16, pixelsPerUnit = 32;
    public GameObject chunkPrefab;
    public TileBase[] groundTiles, detailTiles;
    // The snow/ice pack uses 47 canonical blob masks in an eight-neighbour grid.
    public TileBase[] patchByMask = new TileBase[256], patchFill;
    public Color groundColor = Color.white, detailColor = Color.white;
    public float CellSize => (float)tilePixels / pixelsPerUnit;
    public float ChunkSize => tilesPerSide * CellSize;

    [System.Serializable] public class NoiseSettings { public double t1Thresh, t2Thresh, t1Scale, t2Scale; }
    [System.Serializable] public class Light { public float offsetX, offsetY, radiusPx, alpha; public Color color; }
    [System.Serializable] public class Prop
    {
        public string id; public Sprite sprite; public int width, height;
        public float colliderRadiusPx; public Vector2 shadowSize; public Light light;
    }
    [System.Serializable] public class Placement { public int propIndex; public float x, y; }
    [System.Serializable] public class Stamp { public string name, terrain; public Placement[] items; }
    public bool unifiedTerrain, enablePropColliders;
    public NoiseSettings noise;
    public TileBase[] tier1Tiles, tier2Tiles;
    public int[] maskLut;
    public Prop[] props;
    public Placement[] spawnProps;
    public Stamp[] stamps;
    public int[] microProps;
    public int macroCellTiles = 15, stampChancePercent = 56, microModulus = 280;
    public string weather;
    public Color propTint = Color.white;
    public Sprite contactShadow, glowHalo;
    public Material propMaterial, glowMaterial, weatherMaterial;
    public bool IsTier1(int x, int y)
    {
        if ((double)x * x + (double)y * y <= 56) return true;
        return BiomeNoise.Fbm(x * noise.t1Scale, -y * noise.t1Scale, seed) > noise.t1Thresh;
    }
    public bool IsTier2(int x, int y)
    {
        if ((double)x * x + (double)y * y <= 72) return false;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (!IsTier1(x + dx, y + dy)) return false;
        return RawTier2(x, y);
    }
    public bool RawTier2(int x, int y) => BiomeNoise.Fbm(x * noise.t2Scale + 31.7, -y * noise.t2Scale - 19.3, seed + 701) > noise.t2Thresh;
    public bool IsTier2AtWorldPos(Vector2 position) => unifiedTerrain && IsTier2(Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.y / CellSize));
}

// Constants and double arithmetic match the approved browser preview. Its Y axis
// points down; SurvivalBiome mirrors the noise input, while tile N stays +Y.
public static class BiomeNoise
{
    public static uint Hash(int x, int y, int seed)
    {
        unchecked { uint h = (uint)(x * 374761393) ^ (uint)(y * 668265263) ^ (uint)(seed * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }
    }
    public static double Value(double x, double y, int seed)
    {
        int ix = (int)System.Math.Floor(x), iy = (int)System.Math.Floor(y);
        double fx = x - ix, fy = y - iy, u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
        double a = (Hash(ix, iy, seed) & 65535) / 65535.0, b = (Hash(ix + 1, iy, seed) & 65535) / 65535.0;
        double c = (Hash(ix, iy + 1, seed) & 65535) / 65535.0, d = (Hash(ix + 1, iy + 1, seed) & 65535) / 65535.0;
        a += (b - a) * u; c += (d - c) * u; return (a + (c - a) * v) * 2 - 1;
    }
    public static double Fbm(double x, double y, int seed)
    {
        double value = 0, amplitude = 0.58, frequency = 1;
        for (int i = 0; i < 3; i++) { value += Value(x * frequency, y * frequency, seed + i * 97) * amplitude; frequency *= 2.05; amplitude *= 0.48; }
        return value;
    }
}
