using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// What a hit looks like: a pooled pixel number, a short spark by damage type, the Echo callout and a tiny hitstop.
/// Built on the first hit, so it costs nothing in the camp or in headless tests.
/// </summary>
public class CombatJuiceSystem : MonoBehaviour
{
    private const float CalloutSeconds = 0.8f;
    private static CombatJuiceSystem instance;
    private DamageNumbers numbers;
    private TextMeshProUGUI callout;
    private Vector3 calloutAt;
    private float calloutAge = CalloutSeconds;
    private PlayerCombat combat;
    private Camera view;

    private bool hitstopActive;
    private float hitstopUntil;
    private float lastHitstopAt = -10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;

    private static CombatJuiceSystem EnsureInstance()
    {
        if (instance == null)
        {
            var go = new GameObject("CombatJuiceSystem");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CombatJuiceSystem>();
            instance.Build();
        }
        return instance;
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnDestroy()
    {
        EndHitstop();
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EndHitstop();
        numbers.Clear(); calloutAge = CalloutSeconds; callout.enabled = false;
    }

    private void Build()
    {
        // No scaler: numbers are laid out in whole screen pixels.
        var root = new GameObject("Combat Juice Canvas", typeof(RectTransform), typeof(Canvas));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 180;
        numbers = Child<DamageNumbers>(root.transform, "Damage numbers");
        callout = Child<TextMeshProUGUI>(root.transform, "Callout");
        callout.font = Resources.Load<TMP_FontAsset>("UI/PixelFont");
        callout.alignment = TextAlignmentOptions.Center; callout.raycastTarget = false; callout.enabled = false;
        callout.outlineWidth = 0.28f; callout.outlineColor = new Color32(12, 16, 22, 255);
    }
    private static T Child<T>(Transform parent, string name) where T : Component
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(T)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero; rect.anchoredPosition = Vector2.zero; rect.sizeDelta = Vector2.zero;
        return obj.GetComponent<T>();
    }

    public static void ShowHit(EnemyBase enemy, int damage, DamageSource source)
    {
        if (damage <= 0 || !GameManager.AllowsGameplay) return;
        if (source != DamageSource.Tick) AudioManager.Play(GameSound.EnemyHit);
        EnsureInstance().Hit(enemy, damage, source);
    }
    private void Hit(EnemyBase enemy, int damage, DamageSource source)
    {
        Vector2 at = enemy.transform.position;
        float height = enemy is BossEnemy ? 1.9f : 0.5f; // Above the head, not on the body.
        if (enemy is BossEnemy) at.y += 0.7f;
        bool echo = VongAmCombat.IsResolvingBurst;
        if (echo) PixelFx.Play("SparkEcho", at + Vector2.up * 0.2f);
        else if (source != DamageSource.Tick) PixelFx.Play(Spark(source), at + new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.05f, 0.35f)));
        if (!PlayerProfile.ShowDamageNumbers) return;
        numbers.Add(enemy.GetInstanceID(), (Vector2)enemy.transform.position + Vector2.up * height, damage, StyleFor(echo, source, damage));
    }
    private DamageNumbers.Style StyleFor(bool echo, DamageSource source, int damage)
    {
        if (echo) return DamageNumbers.Style.Echo;
        switch (source)
        {
            case DamageSource.Tick: return DamageNumbers.Style.Tick;
            case DamageSource.Evolved: return DamageNumbers.Style.Evolved;
            case DamageSource.Fire: return DamageNumbers.Style.Fire;
            case DamageSource.Frost: return DamageNumbers.Style.Frost;
            case DamageSource.Storm: return DamageNumbers.Style.Storm;
            default: return damage >= StrongHit() ? DamageNumbers.Style.Strong : DamageNumbers.Style.Normal;
        }
    }
    // "Strong" is measured against the gun as it is now, so it stays special when the whole build grows.
    private float StrongHit()
    {
        if (combat == null) combat = FindFirstObjectByType<PlayerCombat>();
        return combat != null ? combat.ScaleDamage(50f) * 1.15f : 58f;
    }
    private static string Spark(DamageSource source)
    {
        switch (source)
        {
            case DamageSource.Fire: return "SparkFire";
            case DamageSource.Frost: return "SparkFrost";
            case DamageSource.Storm: return "SparkStorm";
            case DamageSource.Evolved: return "SparkEvolved";
            default: return "SparkWeapon";
        }
    }

    /// <summary>Red "-12" or green "+6" beside the player.</summary>
    public static void ShowPlayer(Vector2 position, int amount, bool heal)
    {
        if (amount <= 0 || !PlayerProfile.ShowDamageNumbers) return;
        EnsureInstance().numbers.Add(heal ? -2 : -1, position + new Vector2(0.55f, 0.35f), amount, heal ? DamageNumbers.Style.Heal : DamageNumbers.Style.PlayerHurt);
    }

    public static void ShowCallout(Vector3 worldPos, string text, Color color)
    {
        if (string.IsNullOrEmpty(text) || !GameManager.AllowsGameplay) return;
        var sys = EnsureInstance();
        sys.calloutAt = worldPos + Vector3.up * 1.1f; sys.calloutAge = 0f;
        sys.callout.text = text; sys.callout.color = color; sys.callout.enabled = true;
        sys.callout.fontSize = 12f * Mathf.Max(2, Mathf.RoundToInt(Screen.height / 540f)); // Whole screen pixels per font pixel.
        sys.callout.rectTransform.sizeDelta = new Vector2(400f, 60f); sys.callout.rectTransform.pivot = Vector2.one * 0.5f;
    }

    public static void TriggerHitstop(float durationSeconds = 0.032f)
    {
        if (!GameManager.AllowsGameplay || HowToPlayGuideUI.IsOpen) return;
        var sys = EnsureInstance();
        // Throttle micro-hitstop so rapid AoE hits feel punchy without stuttering
        if (Time.unscaledTime - sys.lastHitstopAt < 0.14f) return;
        if (Time.timeScale < 0.5f && !sys.hitstopActive) return;

        sys.lastHitstopAt = Time.unscaledTime;
        sys.hitstopActive = true;
        sys.hitstopUntil = Time.unscaledTime + Mathf.Clamp(durationSeconds, 0.015f, 0.06f);
        Time.timeScale = 0.06f;
    }

    public static void FinishHitstopBeforePause()
    {
        if (instance != null) instance.EndHitstop();
    }

    private void EndHitstop()
    {
        if (!hitstopActive) return;
        hitstopActive = false;
        if (GameManager.AllowsGameplay && !HowToPlayGuideUI.IsOpen && Time.timeScale < 0.5f)
            Time.timeScale = 1f;
    }

    private void Update()
    {
        if (hitstopActive && (Time.unscaledTime >= hitstopUntil || !GameManager.AllowsGameplay || HowToPlayGuideUI.IsOpen))
            EndHitstop();
        if (!callout.enabled) return;
        calloutAge += Time.unscaledDeltaTime;
        if (view == null) view = Camera.main;
        if (calloutAge >= CalloutSeconds || view == null) { callout.enabled = false; return; }
        Vector3 screen = view.WorldToScreenPoint(calloutAt + Vector3.up * (0.4f * Mathf.Clamp01(calloutAge / 0.25f)));
        callout.rectTransform.position = new Vector3(Mathf.Round(screen.x), Mathf.Round(screen.y), 0f);
        callout.alpha = calloutAge < CalloutSeconds - 0.2f ? 1f : 0.5f;
    }
}
