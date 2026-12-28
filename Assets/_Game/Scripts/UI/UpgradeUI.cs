using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI levelBadgeText; // Thêm ô text hiển thị Level

    private UpgradeData upgradeData;
    private LevelUpManager manager;

    // Cập nhật hàm Setup để nhận thêm tham số level
    public void Setup(UpgradeData data, LevelUpManager levelUpManager, int nextLevel)
    {
        if (levelBadgeText == null)
        {
            var badge = transform.Find("LevelBadge");
            if (badge != null) levelBadgeText = badge.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        LocalizedText.Bind(nameText); LocalizedText.Bind(descriptionText); LocalizedText.Bind(levelBadgeText);
        var theme = UpgradeCardTheme.Current;
        if (theme != null)
        {
            var skin = GetComponent<UpgradeCardSkin>() ?? gameObject.AddComponent<UpgradeCardSkin>();
            string synergy = levelUpManager != null ? UpgradeSynergies.LineFor(data.upgradeID, nextLevel, levelUpManager.GetActiveLevel) : null;
            levelBadgeText = skin.Apply(theme, data, nextLevel, iconImage, nameText, descriptionText, levelBadgeText, synergy);
        }
        else ConfigureTextLayout();
        upgradeData = data;
        manager = levelUpManager;

        if (iconImage != null) { iconImage.sprite = data.icon; iconImage.preserveAspect = true; }
        nameText.text = data.upgradeName + (levelBadgeText == null ? "\nLv." + nextLevel : "");
        
        // Hiển thị mô tả tương ứng với Level tiếp theo
        descriptionText.text = data.GetDescriptionForLevel(nextLevel);
        
        // One-time cards have no levels to count.
        if (levelBadgeText != null) levelBadgeText.text = data.maxLevel > 1 ? $"{nextLevel}/{data.maxLevel}" : "";
    }

    private void ConfigureTextLayout()
    {
        // Reserve the lower half of the card for text, below the icon.
        if (nameText.transform.parent == descriptionText.transform.parent && nameText.transform.parent != transform)
        {
            var group = (RectTransform)nameText.transform.parent;
            // The legacy VerticalLayoutGroup drives the children back to fixed
            // anchors; let the card's reserved text regions control their size.
            var layout = group.GetComponent<LayoutGroup>();
            if (layout != null) layout.enabled = false;
            FitRect(group, new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.54f));
            FitRect(nameText.rectTransform, new Vector2(0, 0.77f), Vector2.one);
            FitRect(descriptionText.rectTransform, Vector2.zero, new Vector2(1, 0.72f));
        }
        FitText(nameText, 18f, 28f, TextAlignmentOptions.Center);
        FitText(descriptionText, 18f, 25f, TextAlignmentOptions.TopLeft);
        if (levelBadgeText != null)
        {
            FitRect(levelBadgeText.rectTransform, Vector2.zero, Vector2.one);
            levelBadgeText.margin = new Vector4(6, 6, 6, 6);
            FitText(levelBadgeText, 18f, 32f, TextAlignmentOptions.Center);
        }
    }
    private static void FitRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.pivot = Vector2.one * 0.5f;
        rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one;
    }
    private static void FitText(TextMeshProUGUI text, float min, float max, TextAlignmentOptions alignment)
    {
        text.enableAutoSizing = true; text.fontSizeMin = min; text.fontSizeMax = max;
        text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = alignment; text.raycastTarget = false;
    }

    public void OnClickUpgrade()
    {
        if (upgradeData != null && manager != null) manager.SelectUpgrade(upgradeData);
    }
}
