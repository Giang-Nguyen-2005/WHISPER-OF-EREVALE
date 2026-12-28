using UnityEngine;
using UnityEngine.UI;

/// <summary>What caused a hit. It chooses the colour of the number and the spark.</summary>
public enum DamageSource { Weapon, Tick, Fire, Frost, Storm, Evolved }

/// <summary>
/// All damage numbers in one mesh with one pixel-digit texture. Hits on the same target within a moment add up,
/// numbers are pushed apart, and only a limited count is shown (burn ticks give way first).
/// Digits are written straight into the mesh, so a hit creates no strings, objects or garbage.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DamageNumbers : MaskableGraphic
{
    public enum Style { Tick, Normal, Strong, Fire, Frost, Storm, Evolved, Echo, PlayerHurt, Heal }
    public const int Capacity = 32;
    public const float CombineSeconds = 0.15f, TickCombineSeconds = 0.55f;
    private const int Cell = 9, Advance = 6, Columns = 13; // Digits.png: "0123456789+-!", 9 px cells, 5 px glyphs with outline
    private const int Plus = 10, Minus = 11;

    private struct Entry
    {
        public bool active;
        public int target, amount;
        public Style style;
        public Vector2 position;
        public float age, sinceHit;
    }
    private readonly Entry[] entries = new Entry[Capacity];
    private Texture2D digits;
    private Camera view;
    private int side = 1;

    public override Texture mainTexture => digits != null ? digits : s_WhiteTexture;
    public int ActiveCount { get { int n = 0; for (int i = 0; i < Capacity; i++) if (entries[i].active) n++; return n; } }
    public int TotalShown { get { int n = 0; for (int i = 0; i < Capacity; i++) if (entries[i].active) n += entries[i].amount; return n; } }

    protected override void Awake()
    {
        base.Awake(); raycastTarget = false; digits = Resources.Load<Texture2D>("CombatFX/Digits");
    }
    public void Clear() { for (int i = 0; i < Capacity; i++) entries[i].active = false; SetVerticesDirty(); }

    public void Add(int target, Vector2 world, int amount, Style style)
    {
        float window = style == Style.Tick ? TickCombineSeconds : CombineSeconds;
        for (int i = 0; i < Capacity; i++)
        {
            ref Entry same = ref entries[i];
            if (!same.active || same.target != target || same.sinceHit > window || Family(same.style) != Family(style)) continue;
            same.amount += amount; same.sinceHit = 0f; same.age = Mathf.Min(same.age, 0.02f);
            if (style > same.style) same.style = style;
            return;
        }
        int slot = FreeSlot(style);
        if (slot < 0) return;
        side = -side;
        world.x += side * 0.14f;
        // Climb over numbers that are already there instead of covering them.
        for (int tries = 0, i = 0; i < Capacity && tries < 5; i++)
        {
            if (!entries[i].active || i == slot) continue;
            Vector2 delta = Position(entries[i]) - world;
            if (Mathf.Abs(delta.x) < 0.9f && Mathf.Abs(delta.y) < 0.4f) { world.y += 0.42f; tries++; i = -1; }
        }
        entries[slot] = new Entry { active = true, target = target, amount = amount, style = style, position = world };
        SetVerticesDirty();
    }
    // Player numbers, weapon hits and burn ticks never add into each other.
    private static int Family(Style style) => style == Style.Tick ? 0 : style == Style.PlayerHurt ? 2 : style == Style.Heal ? 3 : 1;
    private int FreeSlot(Style style)
    {
        int oldestTick = -1, oldest = -1;
        for (int i = 0; i < Capacity; i++)
        {
            if (!entries[i].active) return i;
            if (entries[i].style == Style.Tick) { if (oldestTick < 0 || entries[i].age > entries[oldestTick].age) oldestTick = i; }
            else if (entries[i].style < Style.PlayerHurt && (oldest < 0 || entries[i].age > entries[oldest].age)) oldest = i;
        }
        return oldestTick >= 0 ? oldestTick : style == Style.Tick ? -1 : oldest;
    }
    private static float Life(Style style) => style == Style.Tick ? 0.6f : style >= Style.Evolved ? 0.8f : style == Style.Normal ? 0.55f : 0.65f;
    private static Vector2 Position(in Entry e) => e.position + Vector2.up * (0.55f * (1f - (1f - Mathf.Clamp01(e.age / 0.5f)) * (1f - Mathf.Clamp01(e.age / 0.5f))));
    private static Color32 Tint(Style style)
    {
        switch (style)
        {
            case Style.Tick: return new Color32(236, 150, 92, 255);
            case Style.Strong: return new Color32(255, 208, 84, 255);
            case Style.Fire: return new Color32(255, 176, 92, 255);
            case Style.Frost: return new Color32(190, 226, 255, 255);
            case Style.Storm: return new Color32(200, 196, 255, 255);
            case Style.Evolved: return new Color32(255, 226, 130, 255);
            case Style.Echo: return new Color32(112, 240, 255, 255);
            case Style.PlayerHurt: return new Color32(255, 84, 72, 255);
            case Style.Heal: return new Color32(120, 236, 128, 255);
            default: return new Color32(246, 240, 226, 255);
        }
    }

    private void Update()
    {
        bool any = false;
        float dt = Time.unscaledDeltaTime;
        if (GameManager.Instance != null && GameManager.Instance.State != RunState.Playing) dt = 0f; // Hold still behind cards and menus.
        for (int i = 0; i < Capacity; i++)
        {
            ref Entry e = ref entries[i];
            if (!e.active) continue;
            any = true; e.age += dt; e.sinceHit += dt;
            if (e.age >= Life(e.style)) e.active = false;
        }
        if (any) SetVerticesDirty();
    }

    /// <summary>Cards, pause, results or the guide cover the fight. The numbers wait unseen, then go on.</summary>
    private static bool BehindScreen => HowToPlayGuideUI.IsOpen ||
        GameManager.Instance != null && (GameManager.Instance.State is RunState.Upgrading or RunState.Paused or RunState.Ended);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (view == null) view = Camera.main;
        if (view == null || digits == null || BehindScreen) return;
        // Whole screen pixels per digit pixel, a little larger than the world's own pixels.
        int unit = Mathf.Max(2, Mathf.RoundToInt(Screen.height / 400f));
        for (int i = 0; i < Capacity; i++)
        {
            ref Entry e = ref entries[i];
            if (!e.active) continue;
            float left = Life(e.style) - e.age;
            int scale = unit + (e.style == Style.Echo || e.style == Style.Evolved ? 1 : e.style == Style.Strong || e.style == Style.PlayerHurt ? 1 : 0);
            if (e.style >= Style.Strong && e.style != Style.Heal && e.age < 0.07f) scale++;
            Color32 tint = Tint(e.style); tint.a = (byte)(left > 0.18f ? 255 : left > 0.12f ? 190 : left > 0.06f ? 125 : 60);
            int count = 1; for (int v = e.amount; v >= 10; v /= 10) count++;
            bool signed = e.style == Style.PlayerHurt || e.style == Style.Heal;
            int glyphs = count + (signed ? 1 : 0);
            Vector3 screen = view.WorldToScreenPoint(Position(e));
            int x = Mathf.RoundToInt(screen.x) - (glyphs * Advance + Cell - Advance) * scale / 2, y = Mathf.RoundToInt(screen.y);
            if (signed) { Glyph(mesh, x, y, scale, e.style == Style.Heal ? Plus : Minus, tint); x += Advance * scale; }
            int divisor = 1; for (int k = 1; k < count; k++) divisor *= 10;
            for (; divisor > 0; divisor /= 10) { Glyph(mesh, x, y, scale, e.amount / divisor % 10, tint); x += Advance * scale; }
        }
    }
    private static void Glyph(VertexHelper mesh, int x, int y, int scale, int index, Color32 tint)
    {
        float u0 = index / (float)Columns, u1 = (index + 1) / (float)Columns, size = Cell * scale;
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x, y), tint, new Vector4(u0, 0f)); mesh.AddVert(new Vector3(x, y + size), tint, new Vector4(u0, 1f));
        mesh.AddVert(new Vector3(x + size, y + size), tint, new Vector4(u1, 1f)); mesh.AddVert(new Vector3(x + size, y), tint, new Vector4(u1, 0f));
        mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first + 2, first + 3, first);
    }
}
