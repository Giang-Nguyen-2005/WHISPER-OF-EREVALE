using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small one-shot pixel effects (sparks, death puffs, glints) from the sheets that Tools/PixelFX/make_combat_fx.py draws.
/// Pooled; playing one allocates nothing once the pool is warm.
/// </summary>
public sealed class PixelFx : MonoBehaviour
{
    public const int PixelsPerUnit = 32;
    private const int PoolSize = 64;
    private const float FramesPerSecond = 22f;
    private struct Shot { public SpriteRenderer renderer; public Sprite[] frames; public float age; }
    private static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();
    private static PixelFx instance;
    private static Material unlit;
    private readonly Shot[] pool = new Shot[PoolSize];
    private int cursor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { instance = null; unlit = null; sheets.Clear(); }
    public static Material UnlitMaterial => unlit != null ? unlit : unlit = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));

    /// <summary>Frames are square cells in one row, so a sheet needs no slicing data.</summary>
    public static Sprite[] Frames(string sheet)
    {
        if (sheets.TryGetValue(sheet, out var frames) && frames.Length > 0 && frames[0] != null) return frames;
        var texture = Resources.Load<Texture2D>("CombatFX/" + sheet);
        if (texture == null) { Debug.LogError("Missing effect sheet " + sheet); return sheets[sheet] = new Sprite[0]; }
        int cell = texture.height;
        frames = new Sprite[texture.width / cell];
        for (int i = 0; i < frames.Length; i++) frames[i] = Sprite.Create(texture, new Rect(i * cell, 0, cell, cell), Vector2.one * 0.5f, PixelsPerUnit, 0, SpriteMeshType.FullRect);
        return sheets[sheet] = frames;
    }
    public static Sprite Frame(string sheet, int index) { var frames = Frames(sheet); return index < frames.Length ? frames[index] : null; }

    public static void Play(string sheet, Vector2 position)
    {
        if (instance == null) instance = new GameObject("Pixel effects").AddComponent<PixelFx>();
        instance.Spawn(Frames(sheet), position);
    }
    private void Spawn(Sprite[] frames, Vector2 position)
    {
        if (frames.Length == 0) return;
        ref Shot shot = ref pool[cursor]; cursor = (cursor + 1) % PoolSize;
        if (shot.renderer == null)
        {
            var obj = new GameObject("Effect", typeof(SpriteRenderer)); obj.transform.SetParent(transform, false);
            shot.renderer = obj.GetComponent<SpriteRenderer>(); shot.renderer.sharedMaterial = UnlitMaterial;
            shot.renderer.sortingLayerName = "Player"; shot.renderer.sortingOrder = 26;
        }
        shot.frames = frames; shot.age = 0f; shot.renderer.sprite = frames[0]; shot.renderer.enabled = true;
        shot.renderer.transform.position = new Vector3(Snap(position.x), Snap(position.y), 0f);
    }
    public static float Snap(float value) => Mathf.Round(value * PixelsPerUnit) / PixelsPerUnit;
    private void Update()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            ref Shot shot = ref pool[i];
            if (shot.renderer == null || !shot.renderer.enabled) continue;
            shot.age += Time.deltaTime;
            int frame = (int)(shot.age * FramesPerSecond);
            if (frame >= shot.frames.Length) shot.renderer.enabled = false;
            else shot.renderer.sprite = shot.frames[frame];
        }
    }
}
