using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A skill on the HUD: framed icon, a shade that drains while it cools down, a flash when it is ready, and its key.</summary>
public sealed class SkillSlot : MonoBehaviour
{
    public const float Width = 40f * GothicUIKit.UnitsPerPixel, Height = 52f * GothicUIKit.UnitsPerPixel;
    private const float FlashSeconds = 0.35f;
    private Image icon, shade, glow;
    private TextMeshProUGUI value;
    private Color accent;
    private bool ready;
    private float flashedAt = -10f;

    public static SkillSlot Create(string name, Transform parent, string key, Sprite sprite, Color accent, TMP_FontAsset font)
    {
        var kit = GothicUIKit.Load();
        const float p = GothicUIKit.UnitsPerPixel;
        var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
        ((RectTransform)obj.transform).sizeDelta = new Vector2(Width, Height);
        var slot = obj.AddComponent<SkillSlot>(); slot.accent = accent;
        Part("Frame", obj.transform, new Vector2(0f, 6f * p), Vector2.one * 40f * p, kit != null ? kit.slot : null, Color.white);
        slot.icon = Part("Icon", obj.transform, new Vector2(0f, 6f * p), Vector2.one * 32f * p, sprite, Color.white); slot.icon.preserveAspect = true;
        slot.shade = Part("Cooldown", obj.transform, new Vector2(0f, 6f * p), Vector2.one * 34f * p, kit != null ? kit.barFill : null, new Color(0.03f, 0.05f, 0.08f, 0.78f));
        slot.shade.type = Image.Type.Filled; slot.shade.fillMethod = Image.FillMethod.Vertical; slot.shade.fillOrigin = (int)Image.OriginVertical.Bottom;
        slot.glow = Part("Ready", obj.transform, new Vector2(0f, 6f * p), Vector2.one * 44f * p, kit != null ? kit.slotGlow : null, accent);
        slot.value = Text("Value", obj.transform, new Vector2(0f, 6f * p), new Vector2(Width, 24f), font, 24f, Color.white);
        float keyWidth = (key.Length > 2 ? 40f : 16f) * p;
        var cap = Part("Key", obj.transform, new Vector2(0f, -19f * p), new Vector2(keyWidth, 14f * p), kit != null ? kit.keycap : null, Color.white);
        Text("Key label", cap.transform, new Vector2(0f, 1.5f * p), new Vector2(keyWidth, 14f * p), font, 16f, new Color(1f, 0.91f, 0.66f)).text = key;
        return slot;
    }
    private static Image Part(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.sprite = sprite; image.color = color; image.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        return image;
    }
    private static TextMeshProUGUI Text(string name, Transform parent, Vector2 position, Vector2 size, TMP_FontAsset font, float fontSize, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize; text.color = color; text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.NoWrap; text.outlineWidth = 0.25f; text.outlineColor = new Color32(11, 14, 20, 255);
        text.rectTransform.anchoredPosition = position; text.rectTransform.sizeDelta = size; return text;
    }

    public void SetIcon(Sprite sprite) { if (icon.sprite != sprite) icon.sprite = sprite; }
    /// <summary>shaded: the part still to wait for, 1 = just used. The text is optional (seconds, percent, ammo).</summary>
    public void Show(float shaded, bool isReady, string text)
    {
        if (isReady && !ready) flashedAt = Time.unscaledTime;
        ready = isReady;
        shade.fillAmount = Mathf.Clamp01(shaded);
        icon.color = isReady ? Color.white : new Color(0.72f, 0.74f, 0.8f);
        if (value.text != text) value.text = text;
        float since = Time.unscaledTime - flashedAt;
        // Bright when it becomes ready, then two calm steps.
        Color ring = since < FlashSeconds ? Color.Lerp(Color.white, accent, Mathf.Floor(since / FlashSeconds * 4f) / 4f) : accent;
        ring.a = !isReady ? 0f : since < FlashSeconds ? 1f : Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.6f ? 0.85f : 0.6f;
        glow.color = ring;
    }
}
