using UnityEngine;

public class BiomeProp : MonoBehaviour
{
    public string StableId { get; private set; }
    private SpriteRenderer body, shadow, glow;
    private CircleCollider2D footCollider;
    private Transform player;
    private float width, height, alpha = 1, glowAlpha, phase;
    public void Configure(SurvivalBiome biome, SurvivalBiome.Prop prop, Vector2 worldFoot, Transform actor, string id)
    {
        StableId = id; transform.position = worldFoot; player = actor;
        if (body == null)
        {
            body = gameObject.AddComponent<SpriteRenderer>();
            shadow = Child("Contact shadow"); glow = Child("Additive light");
        }
        body.sprite = prop.sprite; body.sharedMaterial = biome.propMaterial; body.color = biome.propTint;
        body.sortingLayerName = "Enemy"; body.sortingOrder = -Mathf.RoundToInt(worldFoot.y * 100);
        width = prop.width; height = prop.height; alpha = 1;
        shadow.enabled = prop.shadowSize.x > 0; shadow.sprite = biome.contactShadow; shadow.sharedMaterial = biome.propMaterial;
        shadow.sortingLayerName = "Default"; shadow.sortingOrder = -112;
        shadow.transform.localScale = new Vector3(prop.shadowSize.x / 64f, prop.shadowSize.y / 32f, 1);
        glow.enabled = prop.light != null;
        if (prop.light != null)
        {
            glow.sprite = biome.glowHalo; glow.sharedMaterial = biome.glowMaterial; glow.sortingLayerName = "Default"; glow.sortingOrder = -109;
            glow.transform.localPosition = new Vector3(prop.light.offsetX / 32f, -prop.light.offsetY / 32f, 0);
            glow.transform.localScale = Vector3.one * (prop.light.radiusPx * 2f / 128f);
            var color = prop.light.color; glowAlpha = prop.light.alpha; color.a = glowAlpha; glow.color = color;
            phase = BiomeNoise.Hash(Mathf.FloorToInt(worldFoot.x * 32), Mathf.FloorToInt(worldFoot.y * 32), biome.seed) % 6283 / 1000f;
        }
        bool solid = biome.enablePropColliders && prop.colliderRadiusPx > 0;
        if (solid && footCollider == null) footCollider = gameObject.AddComponent<CircleCollider2D>();
        if (footCollider != null) { footCollider.enabled = solid; footCollider.radius = prop.colliderRadiusPx / 32f; }
    }
    private SpriteRenderer Child(string name)
    { var child = new GameObject(name, typeof(SpriteRenderer)); child.transform.SetParent(transform, false); return child.GetComponent<SpriteRenderer>(); }
    private void LateUpdate()
    {
        if (body == null) return;
        bool behind = false;
        if (height >= 40 && player != null)
        {
            var delta = player.position - transform.position;
            behind = delta.y > 0 && delta.y < height * 0.85f / 32f && Mathf.Abs(delta.x) < width * 0.44f / 32f;
        }
        alpha = Mathf.MoveTowards(alpha, behind ? 0.45f : 1, Time.unscaledDeltaTime * 4);
        var color = body.color; color.a = alpha; body.color = color;
        if (glow.enabled) { color = glow.color; color.a = glowAlpha * (0.92f + 0.08f * Mathf.Sin(Time.time * 3.1f + phase)); glow.color = color; }
    }
}
