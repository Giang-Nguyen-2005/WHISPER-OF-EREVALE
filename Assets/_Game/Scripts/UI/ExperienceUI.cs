using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExperienceUI : MonoBehaviour
{
    [SerializeField] private Slider expSlider;
    [SerializeField] private TextMeshProUGUI levelText;
    private float targetProgress;
    private RectTransform levelPlate;
    private float plateWidth = -1f;

    private PixelBar bar;
    private void Awake() { StyleLevelText(); bar = Replace(transform, new Vector2Int(320, 14), PixelBar.Experience); bar.SetSegments(10); bar.Set(0f, true); }

    // The scene sliders keep their place and data; the shared pixel bar is what is drawn. The HUD canvas is 1920x1080.
    public static PixelBar Replace(Transform slider, Vector2Int size, Color color)
    {
        var old = slider.gameObject.GetComponent<CanvasGroup>(); if (old == null) old = slider.gameObject.AddComponent<CanvasGroup>();
        old.alpha = 0f; old.blocksRaycasts = false;
        var source = (RectTransform)slider;
        var bar = PixelBar.Create(slider.name + " Bar", source.parent, size, 2f, color);
        var rect = (RectTransform)bar.transform; rect.anchorMin = rect.anchorMax = source.anchorMin; rect.anchoredPosition = source.anchoredPosition;
        rect.SetSiblingIndex(source.GetSiblingIndex() + 1);
        return bar;
    }

    // The scene label sits inside the stretched (4x3) bar, which squashes the glyphs and
    // leaves it in a different font. Move it beside the bar at a uniform scale and give it
    // the same font, colour and outline as the rest of the runtime HUD.
    private void StyleLevelText()
    {
        if (levelText == null) return;
        var bar = (RectTransform)transform;
        var label = levelText.rectTransform;
        if (bar.parent != null && label.parent == bar)
        {
            label.SetParent(bar.parent, false);
            label.localScale = Vector3.one;
            label.anchorMin = label.anchorMax = bar.anchorMin;
            label.pivot = new Vector2(1f, 0.5f);
            float halfWidth = 320f;
            label.anchoredPosition = bar.anchoredPosition + new Vector2(-halfWidth - 20f, 0f);
            label.sizeDelta = new Vector2(150f, 44f);
        }
        if (GameLocalization.VietnameseFont != null) levelText.font = GameLocalization.VietnameseFont;
        levelText.fontSize = 24f;
        levelText.fontStyle = FontStyles.Normal;
        levelText.alignment = TextAlignmentOptions.MidlineRight;
        levelText.color = new Color(1f, 0.85f, 0.52f);
        levelText.outlineWidth = 0.18f;
        levelText.outlineColor = new Color32(10, 12, 16, 220);
        levelText.textWrappingMode = TextWrappingModes.NoWrap;
        levelText.raycastTarget = false;
        if (string.IsNullOrWhiteSpace(levelText.text)) levelText.text = "LV. 1";

        // Gold on snow is unreadable without a dark plate behind it.
        var plate = new GameObject("Level Plate", typeof(RectTransform), typeof(Image));
        levelPlate = (RectTransform)plate.transform;
        levelPlate.SetParent(label.parent, false);
        levelPlate.SetSiblingIndex(label.GetSiblingIndex());
        levelPlate.anchorMin = levelPlate.anchorMax = label.anchorMin;
        levelPlate.pivot = label.pivot;
        levelPlate.anchoredPosition = label.anchoredPosition + new Vector2(14f, 0f);
        var image = plate.GetComponent<Image>();
        var kit = GothicUIKit.Load(); image.sprite = kit != null ? kit.pill : null; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = GothicUIKit.UnitsPerPixel / 2f;
        image.raycastTarget = false;
    }

    private void OnEnable()
    {
        PlayerEvents.OnExperienceChanged += UpdateExpBar;
        PlayerEvents.OnLevelUp += UpdateLevelText;
    }

    private void OnDisable()
    {
        
        PlayerEvents.OnExperienceChanged -= UpdateExpBar;
        PlayerEvents.OnLevelUp -= UpdateLevelText;
    }

    private void UpdateExpBar(int currentExp, int maxExp)
    {
        targetProgress = (float)currentExp / maxExp;
    }

    private void UpdateLevelText(int currentLevel)
    {
        if (levelText != null)
        {
            levelText.text = "LV. " + currentLevel;
        }
    }
    void Update()
    {
        if (levelPlate != null && !Mathf.Approximately(plateWidth, levelText.preferredWidth))
        {
            plateWidth = levelText.preferredWidth;
            levelPlate.sizeDelta = new Vector2(plateWidth + 28f, 40f);
        }
        if (!Mathf.Approximately(bar.Value, expSlider.value)) bar.Set(expSlider.value, true);
        expSlider.value = Mathf.Lerp(expSlider.value, targetProgress, Time.deltaTime *5f);
    }

}
