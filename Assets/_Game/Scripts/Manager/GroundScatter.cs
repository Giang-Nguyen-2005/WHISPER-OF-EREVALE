using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small flat details (tufts, pebbles, flowers) on a ground chunk. The layout depends only on the chunk's
/// coordinate, so a place looks the same when the player returns, and repeated chunks stop looking identical.
/// One mesh per chunk, below warnings, gems and characters. Art: Tools/PixelFX/make_ground_details.py.
/// </summary>
public sealed class GroundScatter : MonoBehaviour
{
    private const int Columns = 8, Rows = 4;
    private const float Size = 0.5f; // 16 pixels at 32 per unit
    private static Material material;
    private static readonly List<Vector3> vertices = new List<Vector3>();
    private static readonly List<Vector2> uvs = new List<Vector2>();
    private static readonly List<Color> colors = new List<Color>();
    private static readonly List<int> triangles = new List<int>();
    private Mesh mesh;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => material = null;

    public static void Apply(GameObject chunk, Vector2Int coordinate, float chunkSize, SurvivalBiome biome)
    {
        var scatter = chunk.GetComponentInChildren<GroundScatter>(true);
        if (scatter == null)
        {
            if (material == null)
            {
                var sheet = Resources.Load<Texture2D>("CombatFX/GroundDetails");
                if (sheet == null) return;
                material = new Material(PixelFx.UnlitMaterial) { mainTexture = sheet };
            }
            var obj = new GameObject("Ground details", typeof(MeshFilter), typeof(MeshRenderer)); obj.transform.SetParent(chunk.transform, false);
            scatter = obj.AddComponent<GroundScatter>();
            scatter.mesh = new Mesh { name = "Ground details" }; obj.GetComponent<MeshFilter>().sharedMesh = scatter.mesh;
            var renderer = obj.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingLayerName = "Default";
            renderer.sortingOrder = biome != null ? -106 : -4; // just above the ground tilemaps of that kind of chunk
        }
        scatter.Build(coordinate, chunkSize, biome);
    }

    private void Build(Vector2Int coordinate, float chunkSize, SurvivalBiome biome)
    {
        int row = biome == null ? 0 : biome.biomeId == "VenomForest" ? 1 : biome.biomeId == "FrozenBastion" ? 2 : 3;
        // The biomes already have landmarks; the open fen gets more.
        int clusters = biome == null ? 34 : 20;
        Color tint = biome != null ? biome.groundColor : StageRun.Current != null ? StageRun.Current.Stage.groundTint : Color.white;
        vertices.Clear(); uvs.Clear(); colors.Clear(); triangles.Clear();
        Vector2 origin = (Vector2)coordinate * chunkSize;
        for (int c = 0; c < clusters; c++)
        {
            uint h = BiomeNoise.Hash(coordinate.x * 97 + c, coordinate.y * 89 - c * 31, 5171 + row);
            var centre = new Vector2(((h & 1023) / 1023f - 0.5f) * (chunkSize - 3f), (((h >> 10) & 1023) / 1023f - 0.5f) * (chunkSize - 3f));
            int kind = (int)((h >> 20) % Columns), count = 1 + (int)((h >> 24) % 4);
            for (int i = 0; i < count; i++)
            {
                uint p = BiomeNoise.Hash(c * 13 + i, coordinate.x * 7 + coordinate.y * 131, 907 + row);
                var spot = i == 0 ? centre : centre + new Vector2((p & 255) / 255f - 0.5f, ((p >> 8) & 255) / 255f - 0.5f) * 2.6f;
                if (biome != null && biome.IsTier2AtWorldPos(origin + spot)) continue; // not on water or void
                Add(spot, i == 0 || (p >> 16) % 3 != 0 ? kind : (int)((p >> 18) % Columns), row, (p >> 22 & 1) == 0, tint);
            }
        }
        mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
    }

    private static void Add(Vector2 spot, int column, int row, bool mirrored, Color tint)
    {
        float x = Mathf.Round(spot.x * 32f) / 32f, y = Mathf.Round(spot.y * 32f) / 32f; int first = vertices.Count;
        float u0 = column / (float)Columns, u1 = (column + 1f) / Columns, v0 = 1f - (row + 1f) / Rows, v1 = 1f - row / (float)Rows;
        if (mirrored) (u0, u1) = (u1, u0);
        vertices.Add(new Vector3(x, y)); vertices.Add(new Vector3(x, y + Size)); vertices.Add(new Vector3(x + Size, y + Size)); vertices.Add(new Vector3(x + Size, y));
        uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u0, v1)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u1, v0));
        for (int i = 0; i < 4; i++) colors.Add(tint);
        triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2); triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
    }

    private void OnDestroy() { if (mesh != null) Destroy(mesh); }
}
