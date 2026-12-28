using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A row of key caps with short captions, laid out from the measured text so it fits in both languages.</summary>
public class KeyHints : MonoBehaviour
{
    private readonly (string key, string caption)[] none = new (string, string)[0];
    private (string key, string caption)[] shown;
    private float size;
    private bool centred, dirty;

    public static KeyHints Create(Transform parent, Vector2 anchor, float x, float y, bool centred = false, float size = MenuUi.Caption)
    {
        var hints = MenuUi.Rect("Key hints", parent, anchor, x, y, 800f, 32f).gameObject.AddComponent<KeyHints>();
        hints.centred = centred; hints.size = size; hints.shown = hints.none;
        return hints;
    }
    public void Show(params (string key, string caption)[] hints)
    {
        hints = hints ?? none;
        bool same = hints.Length == shown.Length;
        for (int i = 0; same && i < hints.Length; i++) same = hints[i] == shown[i];
        if (same) return;
        shown = hints; Rebuild();
    }
    private void OnEnable() => GameLocalization.Changed += MarkDirty;
    private void OnDisable() => GameLocalization.Changed -= MarkDirty;
    private void MarkDirty() => dirty = true;
    private void LateUpdate() { if (dirty) Rebuild(); }

    private void Rebuild()
    {
        dirty = false;
        foreach (Transform child in transform) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        float x = 0f;
        foreach (var (key, caption) in shown)
        {
            var cap = MenuUi.Paint(MenuUi.Rect(key, transform, MenuUi.Left, x, 0f, 32f, 28f), GothicUIKit.Load().keycap);
            var letter = MenuUi.Label("Key", cap.transform, MenuUi.Center, 0f, 1f, 120f, 24f, MenuUi.Caption, MenuUi.Text, key, TextAlignmentOptions.Center);
            float width = Mathf.Max(32f, Mathf.Ceil(letter.GetPreferredValues(letter.text).x) + 18f);
            cap.rectTransform.sizeDelta = new Vector2(width, 28f); letter.rectTransform.sizeDelta = new Vector2(width, 24f);
            x += width + 10f;
            var text = MenuUi.Label("Caption", transform, MenuUi.Left, x, 0f, 480f, 32f, size, size > MenuUi.Caption ? MenuUi.Text : MenuUi.Muted, caption, TextAlignmentOptions.Left);
            x += Mathf.Ceil(text.GetPreferredValues(text.text).x) + 28f;
        }
        if (centred) ((RectTransform)transform).sizeDelta = new Vector2(Mathf.Max(0f, x - 28f), 32f);
    }
}
