using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(GameManager))]
public class StageRun : MonoBehaviour
{
    public CampaignCatalog campaign;
    public int stageIndex;
    public CampaignCatalog.Stage Stage => campaign.stages[Mathf.Clamp(stageIndex, 0, campaign.stages.Length - 1)];
    public static StageRun Current { get; private set; }
    private void Awake()
    {
        Current = this;
        var spawner = FindFirstObjectByType<EnemySpawner>();
        if (spawner != null)
        {
            spawner.SetBossTag(Stage.bossTag);
            // Beside the player, so the whole boss is in view under the boss bar when it arrives.
            spawner.SetBossSpawnOffset(new Vector2(4.5f, 0.8f));
        }
        if (Camera.main != null) Camera.main.backgroundColor = Stage.ambience;
    }
    public static void ApplyChunk(GameObject chunk)
    {
        if (Current == null) return;
        if (Current.Stage.biome != null && chunk.GetComponent<SurvivalTerrainChunk>() != null) return;
        foreach (var tilemap in chunk.GetComponentsInChildren<Tilemap>()) tilemap.color = Current.Stage.groundTint;
    }
    private void OnDestroy() { if (Current == this) Current = null; }
}
