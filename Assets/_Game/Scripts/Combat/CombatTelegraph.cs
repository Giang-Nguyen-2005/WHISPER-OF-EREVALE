using UnityEngine;

// Native pixel shapes for readable attack warnings; shared geometry across enemies.
public sealed class CombatTelegraph
{
    private static Sprite disc, ring, rectangle;
    private static Material material;
    private readonly SpriteRenderer fill, border;
    public CombatTelegraph(Transform owner)
    {
        if (disc == null)
        {
            var filled = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var outline = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var colors = new Color32[4096]; var edges = new Color32[4096];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                colors[y * 64 + x] = new Color32(255, 255, 255, radius <= 31f ? (byte)255 : (byte)0);
                edges[y * 64 + x] = new Color32(255, 255, 255, radius <= 31f && radius >= 29.5f ? (byte)255 : (byte)0);
            }
            filled.SetPixels32(colors); filled.Apply(); outline.SetPixels32(edges); outline.Apply();
            disc = Sprite.Create(filled, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 62f);
            ring = Sprite.Create(outline, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 62f);
            rectangle = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
            material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
        }
        border = Make(owner, "Attack warning border", 14);
        fill = Make(owner, "Attack warning area", 15);
        Hide();
    }
    private static SpriteRenderer Make(Transform parent, string name, int order)
    {
        var obj = new GameObject(name, typeof(SpriteRenderer)); obj.transform.SetParent(parent, false);
        var renderer = obj.GetComponent<SpriteRenderer>(); renderer.sharedMaterial = material;
        renderer.sortingLayerName = "Default"; renderer.sortingOrder = order;
        return renderer;
    }
    private static void Place(SpriteRenderer renderer, Vector3 position, Quaternion rotation, Vector2 size)
    {
        renderer.gameObject.SetActive(true); renderer.transform.SetPositionAndRotation(position, rotation);
        Vector3 inherited = renderer.transform.parent.lossyScale;
        renderer.transform.localScale = new Vector3(size.x / Mathf.Max(0.001f, Mathf.Abs(inherited.x)), size.y / Mathf.Max(0.001f, Mathf.Abs(inherited.y)), 1f);
    }
    public void Circle(Vector3 center, float radius, float progress, Color color)
    {
        fill.sprite = disc; border.sprite = ring;
        Place(fill, center, Quaternion.identity, Vector2.one * radius * 2f);
        Place(border, center, Quaternion.identity, Vector2.one * radius * 2f);
        fill.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.10f, 0.3f, Mathf.Clamp01(progress)));
        border.color = new Color(color.r, color.g, color.b, 0.85f);
    }
    public void Lane(Vector3 origin, Vector2 direction, float length, float width, float progress)
    {
        Vector3 center = origin + (Vector3)direction * length * 0.5f;
        Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        fill.sprite = border.sprite = rectangle;
        Place(border, center, rotation, new Vector2(length + 0.06f, width + 0.06f));
        Place(fill, center, rotation, new Vector2(length, width));
        border.color = new Color(1f, 0.35f, 0.2f, 0.25f);
        fill.color = new Color(1f, 0.25f, 0.15f, Mathf.Lerp(0.08f, 0.28f, Mathf.Clamp01(progress)));
    }
    public void Hide() { if (fill != null) fill.gameObject.SetActive(false); if (border != null) border.gameObject.SetActive(false); }
}
