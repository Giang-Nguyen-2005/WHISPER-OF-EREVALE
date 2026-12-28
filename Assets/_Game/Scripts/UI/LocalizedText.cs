using TMPro;
using UnityEngine;

// Keep the English source separately: switching languages is reversible and
// numeric HUD updates are translated only when their source actually changes.
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public class LocalizedText : MonoBehaviour
{
    private TMP_Text label;
    private TMP_FontAsset originalFont;
    private string source, output;
    private bool initialized;
    public static void Bind(TMP_Text text)
    {
        if (text == null || text.GetComponent<LocalizedText>() != null) return;
        text.gameObject.AddComponent<LocalizedText>().Refresh();
    }
    /// <summary>The pixel font is sharp at whole multiples of its grid: 16, 24, 32... on a 1280x720 canvas.</summary>
    public static float PixelSize(float size) => size < 20.5f ? 16f : size < 28.5f ? 24f : size < 36.5f ? 32f : size < 44.5f ? 40f : Mathf.Round(size / 8f) * 8f;
    public void SetSourceFont(TMP_FontAsset font)
    {
        Initialize(); originalFont = font; Refresh();
    }
    private void Initialize()
    {
        if (initialized) return;
        label = GetComponent<TMP_Text>(); originalFont = label.font;
        float size = PixelSize(label.enableAutoSizing ? label.fontSizeMax : label.fontSize);
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Min(label.fontSizeMin, size * 0.7f); label.fontSizeMax = size;
        source = label.text; initialized = true;
    }
    private void OnEnable() { GameLocalization.Changed += Refresh; Refresh(); }
    private void OnDisable() { GameLocalization.Changed -= Refresh; }
    private void LateUpdate()
    {
        if (label.text == output) return;
        if (label.text != source) { source = label.text; output = GameLocalization.Translate(source); }
        label.text = output;
    }
    private void Refresh()
    {
        Initialize();
        if (label.text != output) source = label.text;
        var vietnamese = GameLocalization.VietnameseFont;
        label.font = GameLocalization.IsVietnamese && vietnamese != null ? vietnamese : originalFont;
        output = GameLocalization.Translate(source); label.text = output;
    }
}
