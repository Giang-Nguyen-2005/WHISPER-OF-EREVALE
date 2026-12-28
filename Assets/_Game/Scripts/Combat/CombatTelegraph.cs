using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>An area on the ground in world units. The warning shader draws exactly this area.</summary>
public struct GroundShape
{
    public enum Kind { Ellipse, Lane, Cone, Shots }
    public Kind kind;
    public Vector2 center, direction, size; // Ellipse: radii. Lane: travel length, radius. Cone: range, half angle. Shots: length.
    public float rounding, spread;
    public int count;

    public static GroundShape Circle(Vector2 center, float radius) => Ellipse(center, Vector2.one * radius);
    public static GroundShape Ellipse(Vector2 center, Vector2 radii) => new GroundShape { kind = Kind.Ellipse, center = center, direction = Vector2.right, size = radii };
    /// <summary>The area swept by a circle of this radius that moves length units.</summary>
    public static GroundShape Lane(Vector2 origin, Vector2 direction, float length, float radius) =>
        new GroundShape { kind = Kind.Lane, center = origin, direction = Unit(direction), size = new Vector2(length, radius) };
    /// <summary>The area swept by a beam of this thickness that turns halfAngle degrees to each side.</summary>
    public static GroundShape Cone(Vector2 origin, Vector2 direction, float range, float halfAngle, float thickness) =>
        new GroundShape { kind = Kind.Cone, center = origin, direction = Unit(direction), size = new Vector2(range, halfAngle * Mathf.Deg2Rad), rounding = thickness };
    public static GroundShape Shots(Vector2 origin, Vector2 direction, float length, int count, float spread) =>
        new GroundShape { kind = Kind.Shots, center = origin, direction = Unit(direction), size = new Vector2(length, 0f), count = Mathf.Clamp(count, 1, 24), spread = spread * Mathf.Deg2Rad };

    private static Vector2 Unit(Vector2 value) => value.sqrMagnitude > 0.0001f ? value.normalized : Vector2.right;
    public float Extent => kind == Kind.Ellipse ? Mathf.Max(size.x, size.y) : kind == Kind.Lane ? size.x + size.y : size.x + rounding;
}

/// <summary>
/// Pixel-art attack warnings below the actors. One quad per warning; the shader works per world pixel, so a warning
/// of any size keeps the pixel size of the ground and its bright edge is the edge of the damage area.
/// Red-orange always means danger from enemies; gold marks a reward.
/// </summary>
public sealed class CombatTelegraph
{
    public static readonly Color Danger = new Color(1f, 0.44f, 0.20f), DangerFill = new Color(0.86f, 0.17f, 0.10f);
    public static readonly Color Reward = new Color(1f, 0.80f, 0.34f), RewardFill = new Color(0.80f, 0.52f, 0.14f);
    private static Sprite quad, alertBadge;
    private static Material material;
    private static MaterialPropertyBlock block;
    private static readonly int CenterId = Shader.PropertyToID("_Center"), ShapeId = Shader.PropertyToID("_Shape"), FanId = Shader.PropertyToID("_Fan"),
        ProgressId = Shader.PropertyToID("_Progress"), EdgeId = Shader.PropertyToID("_Edge"), FillId = Shader.PropertyToID("_Fill"), ClockId = Shader.PropertyToID("_Clock");
    private readonly SpriteRenderer area, badge;
    private GroundShape shape;

    /// <summary>The area shown now, for tests and for the impact mark.</summary>
    public GroundShape Shape => shape;
    public bool Visible => area != null && area.gameObject.activeSelf;

    public CombatTelegraph(Transform owner)
    {
        EnsureAssets();
        area = Make(owner, "Attack warning area", 15);
        badge = Make(owner, "Attack warning badge", 28);
        badge.sprite = alertBadge; badge.sharedMaterial = PixelFx.UnlitMaterial;
        badge.sortingLayerName = badge.GetComponent<SortingGroup>().sortingLayerName = "Player";
        Hide();
    }
    private static void EnsureAssets()
    {
        if (quad != null && material != null) return;
        quad = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
        alertBadge = PixelFx.Frame("Alert", 0);
        material = new Material(Resources.Load<Shader>("Shaders/GroundWarning"));
        block = new MaterialPropertyBlock();
    }
    internal static SpriteRenderer Make(Transform parent, string name, int order)
    {
        EnsureAssets();
        var obj = new GameObject(name, typeof(SpriteRenderer)); obj.transform.SetParent(parent, false);
        var renderer = obj.GetComponent<SpriteRenderer>(); renderer.sharedMaterial = material; renderer.sprite = quad;
        renderer.sortingLayerName = "Default"; renderer.sortingOrder = order;
        // In biome stages the owner is a sorting group, which would lift the ground warning over a player standing behind it.
        var group = obj.AddComponent<SortingGroup>();
        group.sortAtRoot = true; group.sortingLayerName = "Default"; group.sortingOrder = order;
        return renderer;
    }
    private static void Place(SpriteRenderer renderer, Vector3 position, float size)
    {
        if (!renderer.gameObject.activeSelf) renderer.gameObject.SetActive(true);
        renderer.transform.SetPositionAndRotation(position, Quaternion.identity);
        Vector3 inherited = renderer.transform.parent != null ? renderer.transform.parent.lossyScale : Vector3.one;
        renderer.transform.localScale = new Vector3(size / Mathf.Max(0.001f, Mathf.Abs(inherited.x)), size / Mathf.Max(0.001f, Mathf.Abs(inherited.y)), 1f);
    }
    internal static void Draw(SpriteRenderer renderer, in GroundShape shape, float progress, Color edge, Color fill, float weight, float impactAge)
    {
        Place(renderer, shape.center, (shape.Extent + 0.2f) * 2f);
        renderer.GetPropertyBlock(block);
        block.SetVector(CenterId, new Vector4(shape.center.x, shape.center.y, shape.direction.x, shape.direction.y));
        block.SetVector(ShapeId, new Vector4((float)shape.kind, shape.size.x, shape.size.y, shape.rounding));
        block.SetVector(FanId, new Vector4(shape.count, shape.spread, weight, impactAge));
        block.SetFloat(ProgressId, Mathf.Clamp01(progress)); block.SetFloat(ClockId, Time.time);
        block.SetColor(EdgeId, edge); block.SetColor(FillId, fill);
        renderer.SetPropertyBlock(block);
    }

    public void Show(in GroundShape value, float progress, float weight = 1f)
    {
        shape = value; Draw(area, shape, progress, Danger, DangerFill, weight, -1f);
    }
    public void Circle(Vector2 center, float radius, float progress) => Show(GroundShape.Circle(center, radius), progress);
    public void Lane(Vector2 origin, Vector2 direction, float length, float radius, float progress) => Show(GroundShape.Lane(origin, direction, length, radius), progress);
    /// <summary>Not an attack: a gold ring under an elite, a hunt or a supply cache.</summary>
    public void Marker(Vector2 center, float radius, float progress)
    {
        shape = GroundShape.Circle(center, radius); Draw(area, shape, progress, Reward, RewardFill, 0.7f, -1f);
    }
    /// <summary>One thin dashed line, clearly weaker than any area warning, with a small '!' over the shooter.</summary>
    public void AimShot(Vector2 origin, Vector2 direction, float length, float progress)
    {
        float p = Mathf.Clamp01(progress);
        Show(GroundShape.Shots(origin, direction, length + 0.35f, 1, 0f), p, 0.8f);
        // Pops up one pixel and settles; whole pixels only.
        float lift = Mathf.Round((0.62f + (p < 0.2f ? 0.06f : 0f)) * PixelFx.PixelsPerUnit) / PixelFx.PixelsPerUnit;
        Place(badge, origin + Vector2.up * lift, 1f);
    }
    /// <summary>The hit landed: replaces the warning with a flash and a mark on the ground.</summary>
    public void Land()
    {
        if (!Visible) return;
        GroundImpact.Play(shape); Hide();
    }
    public void Hide()
    {
        if (area != null && area.gameObject.activeSelf) area.gameObject.SetActive(false);
        if (badge != null && badge.gameObject.activeSelf) badge.gameObject.SetActive(false);
    }
}

/// <summary>Flash, cracks and dust left where an attack landed. Pooled, so it outlives the attacker.</summary>
public sealed class GroundImpact : MonoBehaviour
{
    private const float Seconds = 0.6f;
    private struct Mark { public SpriteRenderer renderer; public GroundShape shape; public float age; }
    private static GroundImpact instance;
    private readonly List<Mark> marks = new List<Mark>(16);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;
    public static void Play(in GroundShape shape)
    {
        if (instance == null) instance = new GameObject("Ground impacts").AddComponent<GroundImpact>();
        instance.Add(shape);
    }
    private void Add(in GroundShape shape)
    {
        int slot = marks.FindIndex(m => !m.renderer.gameObject.activeSelf);
        if (slot < 0)
        {
            if (marks.Count >= 16) return;
            marks.Add(new Mark { renderer = CombatTelegraph.Make(transform, "Impact mark", 13) }); slot = marks.Count - 1;
        }
        var mark = marks[slot]; mark.shape = shape; mark.age = 0f; marks[slot] = mark;
        CombatTelegraph.Draw(mark.renderer, shape, 1f, CombatTelegraph.Danger, CombatTelegraph.DangerFill, 1f, 0f);
    }
    private void Update()
    {
        for (int i = 0; i < marks.Count; i++)
        {
            var mark = marks[i];
            if (!mark.renderer.gameObject.activeSelf) continue;
            mark.age += Time.deltaTime; marks[i] = mark;
            if (mark.age >= Seconds) { mark.renderer.gameObject.SetActive(false); continue; }
            CombatTelegraph.Draw(mark.renderer, mark.shape, 1f, CombatTelegraph.Danger, CombatTelegraph.DangerFill, 1f, mark.age / Seconds);
        }
    }
}
