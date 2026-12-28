using System.Collections.Generic;
using UnityEngine;

public class MapController : MonoBehaviour
{
    [Header("Map Settings")]
    public GameObject chunkPrefab;
    public float chunkSize = 32f;
    public Transform player;
    private readonly Dictionary<Vector2Int, GameObject> activeChunks = new Dictionary<Vector2Int, GameObject>(9);
    private readonly Queue<GameObject> chunkPool = new Queue<GameObject>(9);
    private readonly List<Vector2Int> toRemove = new List<Vector2Int>(9);
    private Vector2Int currentChunkPosition;
    private SurvivalBiome biome;
    public int ActiveChunkCount => activeChunks.Count;

    private void Start()
    {
        biome = StageRun.Current != null ? StageRun.Current.Stage.biome : null;
        if (biome != null) { chunkPrefab = biome.chunkPrefab; chunkSize = biome.ChunkSize; }
        if (player == null || chunkPrefab == null || chunkSize <= 0f)
        {
            Debug.LogError("Map needs a player, chunk prefab and positive chunk size.", this); enabled = false; return;
        }
        if (biome != null && biome.unifiedTerrain)
        {
            BiomeDepthActor.Attach(player.gameObject);
            if (Camera.main != null)
            {
                Camera.main.gameObject.AddComponent<BiomeWeather>().Configure(biome);
            }
            if (biome.biomeId == "AshenDesert") player.gameObject.AddComponent<BiomeWaterRipple>().Configure(biome);
        }
        // Every stage draws on whole screen pixels; otherwise a hairline of the next tile shows between tiles.
        if (Camera.main != null && Camera.main.GetComponent<BiomePixelCamera>() == null) Camera.main.gameObject.AddComponent<BiomePixelCamera>();
        currentChunkPosition = PlayerCoordinate(); UpdateMapChunks();
    }
    private Vector2Int PlayerCoordinate() => new Vector2Int(Mathf.RoundToInt(player.position.x / chunkSize), Mathf.RoundToInt(player.position.y / chunkSize));
    private void Update()
    {
        var coordinate = PlayerCoordinate();
        if (coordinate == currentChunkPosition) return;
        currentChunkPosition = coordinate; UpdateMapChunks();
    }
    private void UpdateMapChunks()
    {
        // Recycle outgoing chunks first to keep the same nine instances.
        toRemove.Clear();
        foreach (var entry in activeChunks)
        {
            if (Mathf.Abs(entry.Key.x - currentChunkPosition.x) <= 1 && Mathf.Abs(entry.Key.y - currentChunkPosition.y) <= 1) continue;
            entry.Value.SetActive(false); chunkPool.Enqueue(entry.Value); toRemove.Add(entry.Key);
        }
        foreach (var key in toRemove) activeChunks.Remove(key);
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        {
            var coordinate = currentChunkPosition + new Vector2Int(x, y);
            if (!activeChunks.ContainsKey(coordinate)) SpawnChunk(coordinate);
        }
    }
    private void SpawnChunk(Vector2Int coordinate)
    {
        Vector3 position = new Vector3(coordinate.x * chunkSize, coordinate.y * chunkSize, 0);
        var chunk = chunkPool.Count > 0 ? chunkPool.Dequeue() : Instantiate(chunkPrefab);
        chunk.transform.position = position;
        if (biome != null) chunk.GetComponent<SurvivalTerrainChunk>().Paint(biome, coordinate, player);
        StageRun.ApplyChunk(chunk);
        GroundScatter.Apply(chunk, coordinate, chunkSize, biome);
        chunk.SetActive(true); activeChunks.Add(coordinate, chunk);
    }
}
