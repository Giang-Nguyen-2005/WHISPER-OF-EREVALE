using UnityEngine;

public class BiomeWaterRipple : MonoBehaviour
{
    private SurvivalBiome biome;
    private Vector2 previous;
    private float distance, idle;
    private bool wasInWater;
    public void Configure(SurvivalBiome value) { biome = value; previous = transform.position; distance = idle = 0; wasInWater = false; }
    private void Update()
    {
        if (biome == null || biome.biomeId != "AshenDesert" || !GameManager.AllowsGameplay) return;
        Vector2 position = transform.position; float moved = Vector2.Distance(previous, position); previous = position;
        bool water = biome.IsTier2AtWorldPos(position);
        if (water)
        {
            if (!wasInWater) { Emit(); distance = idle = 0; }
            else if (moved > 0.001f) { distance += moved; idle = 0; if (distance >= 0.48f) { Emit(); distance %= 0.48f; } }
            else { idle += Time.deltaTime; if (idle >= 1.1f) { Emit(); idle = 0; } }
        }
        else distance = idle = 0;
        wasInWater = water;
    }
    private void Emit()
    {
        var pool = ObjectPooler.Instance;
        if (pool == null) return;
        var obj = pool.GetFromPool("Biome_OasisRipple", transform.position, Quaternion.identity);
        if (obj != null) obj.GetComponent<VongAmEffect>()?.Play(null);
    }
}
