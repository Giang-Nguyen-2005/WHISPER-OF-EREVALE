using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Red screen-edge pulse while the player is at low HP. Driven only by
/// PlayerEvents.OnHealthChanged (no polling of the player) and drawn under every HUD canvas.
/// The radial texture is generated once at runtime, so no art asset is needed.
/// </summary>
public class LowHealthVignette : MonoBehaviour
{
    private const float Threshold = 0.3f;
    private static LowHealthVignette instance;
    private GameObject canvasRoot;
    private Image image;
    private float healthFraction = 1f;
    private float intensity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("LowHealthVignette");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<LowHealthVignette>();
    }

    private void OnEnable()
    {
        PlayerEvents.OnHealthChanged += OnHealthChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        PlayerEvents.OnHealthChanged -= OnHealthChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy() { if (instance == this) instance = null; }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { healthFraction = 1f; intensity = 0f; }

    private void OnHealthChanged(int current, int max) => healthFraction = max > 0 ? Mathf.Clamp01((float)current / max) : 1f;

    private void Update()
    {
        var game = GameManager.Instance;
        bool playing = game != null && (game.State == RunState.Playing || game.State == RunState.Upgrading);
        float target = playing && healthFraction > 0f && healthFraction <= Threshold ? 1f - healthFraction / Threshold * 0.5f : 0f;
        intensity = Mathf.MoveTowards(intensity, target, Time.unscaledDeltaTime * 2.5f);
        if (intensity <= 0.001f)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }
        EnsureUI();
        if (!canvasRoot.activeSelf) canvasRoot.SetActive(true);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        image.color = new Color(0.85f, 0.05f, 0.05f, 0.55f * intensity * pulse);
    }

    private void EnsureUI()
    {
        if (canvasRoot != null) return;
        canvasRoot = new GameObject("Low Health Canvas", typeof(RectTransform), typeof(Canvas));
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;

        var go = new GameObject("Vignette", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvasRoot.transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image = go.GetComponent<Image>();
        image.sprite = CreateVignetteSprite(128);
        image.raycastTarget = false;
    }

    private static Sprite CreateVignetteSprite(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LowHealthVignette" };
        var pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, distance));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
