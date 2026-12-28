using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Short sprite effects: white hurt blinks, cyan dash afterimages and the flash on detonated enemies.
/// Every renderer is created once and reused.
/// </summary>
[DefaultExecutionOrder(100)] // After BiomeDepthActor has sorted the actors for this frame.
public class PlayerSpriteFx : MonoBehaviour
{
    private sealed class Ghost
    {
        public SpriteRenderer renderer, source; // A source means the ghost follows a living sprite.
        public Color color;
        public float age, life;
        public bool blink;
    }

    private const float GhostSpacing = 0.6f, GhostLife = 0.3f, StreakLife = 0.22f, StreakWidth = 0.55f;
    private const int GhostCount = 16, StreakPixels = 32, StreakRows = 9;
    private static readonly Color EchoCyan = new Color(0.12f, 0.78f, 1f), DetonateFlash = new Color(0.80f, 1f, 1f);

    private readonly Ghost[] ghosts = new Ghost[GhostCount];
    private SpriteRenderer body, streak;
    private PlayerMovement movement;
    private GameObject worldRoot;
    private Material material;
    private Texture2D streakTexture;
    private Sprite streakSprite;
    private int cursor;
    private bool trailing;
    private Vector2 dashStart, lastGhost;
    private float streakAge = StreakLife;

    public void Setup(SpriteRenderer playerBody, PlayerMovement playerMovement)
    {
        body = playerBody;
        movement = playerMovement;
        var shader = Resources.Load<Shader>("Shaders/SpriteSilhouette");
        if (body == null || shader == null) { Debug.LogError("Player effects need a body sprite and its shader.", this); enabled = false; return; }
        material = new Material(shader);

        worldRoot = new GameObject("Player Sprite Ghosts");
        for (int i = 0; i < GhostCount; i++)
        {
            ghosts[i] = new Ghost { renderer = Make("Ghost", worldRoot.transform) };
            ghosts[i].renderer.enabled = false;
        }
        streak = Make("Dash Streak", worldRoot.transform);
        streak.sprite = streakSprite = MakeStreak();
        streak.enabled = false;
    }

    private SpriteRenderer Make(string label, Transform parent)
    {
        var obj = new GameObject(label, typeof(SpriteRenderer));
        obj.transform.SetParent(parent, false);
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    // Tapers from nothing at the dash start to full width at the player, so it reads as a direction.
    private Sprite MakeStreak()
    {
        streakTexture = new Texture2D(StreakPixels, StreakRows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[StreakPixels * StreakRows];
        for (int y = 0; y < StreakRows; y++)
            for (int x = 0; x < StreakPixels; x++)
            {
                float along = (x + 0.5f) / StreakPixels;
                bool inside = Mathf.Abs(y - StreakRows / 2) <= Mathf.FloorToInt(along * (StreakRows / 2 + 0.99f));
                pixels[y * StreakPixels + x] = new Color32(255, 255, 255, inside ? (byte)Mathf.RoundToInt(255f * along) : (byte)0);
            }
        streakTexture.SetPixels32(pixels);
        streakTexture.Apply();
        return Sprite.Create(streakTexture, new Rect(0, 0, StreakPixels, StreakRows), new Vector2(0f, 0.5f), 1f);
    }

    public void BeginDashTrail()
    {
        if (!enabled) return;
        trailing = true;
        streakAge = 0f;
        dashStart = lastGhost = body.transform.position;
        Stamp();
    }
    /// <summary>Two white blinks: white is the one colour that no attack warning uses.</summary>
    public void HurtFlash() { if (enabled) Follow(body, Color.white, 0.26f, true); }
    public void DetonationFlash(EnemyBase enemy)
    {
        var source = enabled && enemy != null ? enemy.GetComponentInChildren<SpriteRenderer>() : null;
        if (source != null) Follow(source, DetonateFlash, 0.2f, false);
    }

    private Ghost Next()
    {
        var ghost = ghosts[cursor];
        cursor = (cursor + 1) % GhostCount;
        ghost.age = 0f;
        return ghost;
    }
    private void Follow(SpriteRenderer source, Color color, float life, bool blink)
    {
        var ghost = Next();
        ghost.source = source; ghost.color = color; ghost.life = life; ghost.blink = blink;
        Copy(source, ghost.renderer, 2);
        Paint(ghost);
    }
    private void Stamp()
    {
        var ghost = Next();
        ghost.source = null; ghost.color = EchoCyan; ghost.life = GhostLife; ghost.blink = false;
        Copy(body, ghost.renderer, -1);
        Paint(ghost);
    }

    // Ghosts live outside the actor, so they take the sorting of its group (biome stages) or of the sprite itself.
    private static void Copy(SpriteRenderer source, SpriteRenderer target, int orderOffset)
    {
        target.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        target.transform.localScale = source.transform.lossyScale;
        target.sprite = source.sprite; target.flipX = source.flipX; target.flipY = source.flipY;
        Sort(source, target, orderOffset);
    }
    private static void Sort(SpriteRenderer source, SpriteRenderer target, int orderOffset)
    {
        var group = source.GetComponentInParent<SortingGroup>();
        target.sortingLayerID = group != null ? group.sortingLayerID : source.sortingLayerID;
        target.sortingOrder = (group != null ? group.sortingOrder : source.sortingOrder) + orderOffset;
    }
    private static void Paint(Ghost ghost)
    {
        float t = ghost.age / ghost.life;
        Color color = ghost.color;
        color.a = ghost.source == null ? 0.75f * (1f - t) : ghost.blink ? (t < 0.38f || t > 0.62f ? 1f : 0f) : Mathf.Clamp01(2f - 2f * t);
        ghost.renderer.color = color;
        ghost.renderer.enabled = true;
    }

    // Runs after the animator has picked this frame's sprite.
    private void LateUpdate()
    {
        if (trailing)
        {
            Vector2 position = body.transform.position;
            if ((position - lastGhost).sqrMagnitude >= GhostSpacing * GhostSpacing) { lastGhost = position; Stamp(); }
            if (!movement.isDashing) trailing = false;
            Vector2 path = position - dashStart;
            streak.transform.SetPositionAndRotation(dashStart, Quaternion.Euler(0, 0, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg));
            streak.transform.localScale = new Vector3(path.magnitude / StreakPixels, StreakWidth / StreakRows, 1f);
            Sort(body, streak, -2);
        }
        else streakAge += Time.deltaTime;
        streak.enabled = streakAge < StreakLife;
        streak.color = new Color(EchoCyan.r, EchoCyan.g, EchoCyan.b, 0.8f * Mathf.Clamp01(1f - streakAge / StreakLife));

        foreach (var ghost in ghosts)
        {
            if (!ghost.renderer.enabled) continue;
            ghost.age += Time.deltaTime;
            bool lost = ghost.source != null && !ghost.source.gameObject.activeInHierarchy;
            if (ghost.age >= ghost.life || lost) { ghost.renderer.enabled = false; ghost.source = null; continue; }
            if (ghost.source != null) Copy(ghost.source, ghost.renderer, 2);
            else Sort(body, ghost.renderer, -1); // Stay behind the player when dashing up the screen.
            Paint(ghost);
        }
    }

    private void OnDestroy()
    {
        if (worldRoot != null) Destroy(worldRoot);
        if (material != null) Destroy(material);
        if (streakSprite != null) Destroy(streakSprite);
        if (streakTexture != null) Destroy(streakTexture);
    }
}
