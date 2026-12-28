using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The one bar used for health, experience and the boss: gold pixel frame, stepped fill, segment ticks and a pale
/// "just lost" part that waits a moment and then drains. Everything is laid out in whole art pixels.
/// </summary>
public sealed class PixelBar : MonoBehaviour
{
    private const float HoldSeconds = 0.4f, DrainPerSecond = 0.6f, FlashSeconds = 0.08f;
    public static readonly Color Health = new Color(0.86f, 0.26f, 0.24f), Experience = new Color(0.95f, 0.72f, 0.28f), Lost = new Color(0.62f, 0.38f, 0.28f);
    private RectTransform fill, trail, inside;
    private Image fillImage;
    private Color color;
    private float unit, value = 1f, shown = 1f, holdUntil, flashUntil;
    private int ticks = -1;
    private TextMeshProUGUI label;

    public float Value => value;
    public float Trail => shown;

    /// <summary>pixel: canvas units per art pixel. Size is in art pixels, the frame included.</summary>
    public static PixelBar Create(string name, Transform parent, Vector2Int size, float pixel, Color color)
    {
        var kit = GothicUIKit.Load();
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var bar = obj.AddComponent<PixelBar>(); bar.unit = pixel; bar.color = color;
        ((RectTransform)obj.transform).sizeDelta = (Vector2)size * pixel;
        var frame = obj.GetComponent<Image>(); frame.raycastTarget = false;
        bar.Skin(frame, kit != null ? kit.barFrame : null);
        bar.inside = new GameObject("Inside", typeof(RectTransform)).GetComponent<RectTransform>(); bar.inside.SetParent(obj.transform, false);
        Stretch(bar.inside, 3f * pixel);
        bar.trail = bar.Part("Lost", Lost, kit); bar.fill = bar.Part("Fill", color, kit); bar.fillImage = bar.fill.GetComponent<Image>();
        return bar;
    }
    private RectTransform Part(string name, Color tint, GothicUIKit kit)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(inside, false);
        var image = obj.GetComponent<Image>(); image.color = tint; image.raycastTarget = false; Skin(image, kit != null ? kit.barFill : null);
        var rect = (RectTransform)obj.transform; Stretch(rect, 0f); return rect;
    }
    // The sprites are made for a 1280x720 canvas (4/3 units per pixel); other canvases scale the borders.
    private void Skin(Image image, Sprite sprite)
    {
        image.sprite = sprite; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = GothicUIKit.UnitsPerPixel / unit;
    }
    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
    }

    public TextMeshProUGUI AddLabel(TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        var obj = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(transform, false);
        var text = obj.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = size; text.alignment = alignment; text.raycastTarget = false;
        text.color = new Color(1f, 0.97f, 0.9f); text.outlineWidth = 0.25f; text.outlineColor = new Color32(11, 14, 20, 255); text.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(text.rectTransform, 0f); text.rectTransform.offsetMin = new Vector2(6f * unit, 0f); text.rectTransform.offsetMax = new Vector2(-6f * unit, 0f);
        if (label == null) label = text;
        return text;
    }
    public void SetLabel(string text) { if (label != null && label.text != text) label.text = text; }

    /// <summary>Splits the bar into equal segments; one of them can be a brighter marker.</summary>
    public void SetSegments(int count, int marker = -1)
    {
        if (count == ticks) return;
        ticks = count;
        for (int i = inside.childCount - 1; i >= 0; i--) if (inside.GetChild(i).name == "Tick") Destroy(inside.GetChild(i).gameObject);
        for (int i = 1; i < count; i++)
        {
            var obj = new GameObject("Tick", typeof(RectTransform), typeof(Image)); obj.transform.SetParent(inside, false);
            var image = obj.GetComponent<Image>(); image.raycastTarget = false;
            image.color = i == marker ? new Color(1f, 0.91f, 0.66f, 1f) : new Color(0.04f, 0.05f, 0.08f, 0.55f);
            var rect = (RectTransform)obj.transform; rect.anchorMin = new Vector2((float)i / count, 0f); rect.anchorMax = new Vector2((float)i / count, 1f);
            rect.sizeDelta = new Vector2(unit * (i == marker ? 2f : 1f), 0f);
        }
    }
    public void SetColor(Color value) { color = value; }

    public void Set(float next, bool instant = false)
    {
        next = Mathf.Clamp01(next);
        if (next < value) { holdUntil = Time.unscaledTime + HoldSeconds; flashUntil = Time.unscaledTime + FlashSeconds; }
        value = next;
        if (instant || shown < value) shown = value;
        Apply();
    }
    private void Update()
    {
        if (shown > value && Time.unscaledTime >= holdUntil) shown = Mathf.MoveTowards(shown, value, Time.unscaledDeltaTime * DrainPerSecond);
        Apply();
    }
    private void Apply()
    {
        fill.anchorMax = new Vector2(value, 1f); trail.anchorMax = new Vector2(shown, 1f);
        if (fill.gameObject.activeSelf != value > 0f) fill.gameObject.SetActive(value > 0f);
        if (trail.gameObject.activeSelf != shown > value) trail.gameObject.SetActive(shown > value);
        fillImage.color = Time.unscaledTime < flashUntil ? Color.Lerp(color, Color.white, 0.3f) : color; // the text on it stays readable
    }
}
