using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Gothic Relic HD-2D card skin with exact 320:448 aspect lock, back-layered aura,
// unscaled-time hover lift, and immediate 1-click selection.
[DisallowMultipleComponent]
public class UpgradeCardSkin : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform root, visualRoot;
    private Image aura, cardBg, frame, leftEdge, rightEdge, emblem, focus;
    private TextMeshProUGUI rarityLabel, tagLabel, synergyLabel;
    private Image tagPlate;
    private Image[] pips;
    private static readonly Color NewColor = new Color(0.45f, 0.92f, 0.62f), EvolveColor = new Color(1f, 0.80f, 0.32f), SynergyColor = new Color(0.55f, 0.95f, 0.94f);
    // Native card units, like the regions of the theme.
    private static readonly Rect TagRegion = new Rect(122, 47, 76, 22), PipRegion = new Rect(110, 206, 100, 10), SynergyRegion = new Rect(48, 358, 224, 40);
    private const float SynergyFontSize = 13f;
    private bool built, hovered, selected, useSculpted;
    private Color accentColor = Color.white;
    private float currentScale = 1f;
    public UpgradeCardRarity Rarity { get; private set; }

    public TextMeshProUGUI Apply(UpgradeCardTheme theme, UpgradeData data, int nextLevel, Image icon, TextMeshProUGUI title, TextMeshProUGUI description, TextMeshProUGUI level, string synergy = null)
    {
        if (!built) level = Build(theme, icon, title, description, level);
        Rarity = theme.GetRarity(data.upgradeID, nextLevel);
        var variant = theme.GetVariant(Rarity);
        useSculpted = theme.useSculptedFullFrame && variant.background != null;
        accentColor = variant.accentColor.a > 0.01f ? variant.accentColor : variant.textColor;

        // Keep root Image as invisible raycast target so child "Card aura" truly renders BEHIND CardBG!
        var hitTarget = GetComponent<Image>();
        hitTarget.sprite = null;
        hitTarget.color = new Color(1f, 1f, 1f, 0f);
        hitTarget.raycastTarget = true;

        var fitter = visualRoot.GetComponent<AspectRatioFitter>();
        if (fitter != null)
        {
            fitter.enabled = useSculpted;
            fitter.aspectRatio = theme.nativeSize.x / Mathf.Max(1f, theme.nativeSize.y);
        }

        cardBg.sprite = useSculpted ? variant.background : theme.background;
        cardBg.type = useSculpted ? Image.Type.Simple : Image.Type.Sliced;
        cardBg.preserveAspect = false;
        cardBg.color = Color.white;

        frame.sprite = variant.frame;
        frame.type = useSculpted ? Image.Type.Simple : Image.Type.Sliced;
        frame.preserveAspect = false;
        frame.color = Color.white;

        bool showLegacyOrnaments = !useSculpted;
        leftEdge.enabled = rightEdge.enabled = showLegacyOrnaments && variant.edgeOrnament != null;
        if (leftEdge.enabled)
        {
            leftEdge.sprite = rightEdge.sprite = variant.edgeOrnament;
            leftEdge.type = rightEdge.type = Image.Type.Simple;
            Edge(leftEdge.rectTransform, false, theme.ornamentSize);
            Edge(rightEdge.rectTransform, true, theme.ornamentSize);
        }
        emblem.enabled = showLegacyOrnaments && variant.emblem != null;
        if (emblem.enabled)
        {
            emblem.sprite = variant.emblem;
            emblem.type = Image.Type.Simple;
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0.5f, 0);
            emblem.rectTransform.pivot = new Vector2(0.5f, 0);
            emblem.rectTransform.sizeDelta = theme.emblemSize;
            emblem.rectTransform.anchoredPosition = new Vector2(0, theme.emblemBottomMargin);
        }

        if (aura != null)
        {
            aura.sprite = theme.glowHalo;
            aura.enabled = theme.glowHalo != null && (Rarity >= UpgradeCardRarity.Rare);
            UpdateAura(0f);
        }

        if (focus != null)
        {
            focus.sprite = theme.focus;
            focus.type = theme.focus != null && theme.focus.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            focus.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f);
            focus.enabled = false;
        }

        hovered = selected = false;
        currentScale = 1f;
        visualRoot.localScale = Vector3.one;

        Region(icon.rectTransform, theme.iconRegion, theme.nativeSize);
        icon.preserveAspect = true;
        Region(title.rectTransform, theme.titleRegion, theme.nativeSize);
        bool hasSynergy = !string.IsNullOrEmpty(synergy);
        Rect textRegion = theme.descriptionRegion;
        if (hasSynergy) textRegion.yMax = SynergyRegion.yMin - 2f;
        Region(description.rectTransform, textRegion, theme.nativeSize);
        Region(level.rectTransform, theme.levelRegion, theme.nativeSize);
        Region(rarityLabel.rectTransform, theme.rarityRegion, theme.nativeSize);

        float w = visualRoot.rect.width > 10f ? visualRoot.rect.width : root.rect.width;
        float h = visualRoot.rect.height > 10f ? visualRoot.rect.height : root.rect.height;
        float scale = Mathf.Min(w / theme.nativeSize.x, h / theme.nativeSize.y);
        if (scale <= 0.01f) scale = 1f;
        Color tColor = variant.titleColor.a > 0.01f ? variant.titleColor : theme.titleColor;
        Text(title, theme.font, tColor, theme.titleFontSize * scale, TextAlignmentOptions.Center);
        Text(description, theme.font, theme.descriptionColor, theme.descriptionFontSize * scale, TextAlignmentOptions.TopLeft);
        Text(level, theme.font, theme.levelColor, theme.labelFontSize * scale, TextAlignmentOptions.MidlineRight);
        Text(rarityLabel, theme.font, variant.textColor, theme.labelFontSize * scale, TextAlignmentOptions.MidlineLeft);
        rarityLabel.text = Rarity.ToString();

        bool isNew = nextLevel == 1, last = nextLevel >= data.maxLevel && data.maxLevel > 1;
        tagPlate.enabled = tagLabel.enabled = isNew || last;
        if (tagPlate.enabled)
        {
            Color tag = isNew ? NewColor : EvolveColor;
            var kit = GothicUIKit.Load(); tagPlate.sprite = kit != null ? kit.pill : null; tagPlate.type = Image.Type.Sliced; tagPlate.color = kit != null ? Color.white : new Color(0.07f, 0.10f, 0.14f);
            Region(tagPlate.rectTransform, TagRegion, theme.nativeSize);
            Region(tagLabel.rectTransform, TagRegion, theme.nativeSize);
            Text(tagLabel, theme.font, tag, theme.labelFontSize * scale, TextAlignmentOptions.Center);
            tagLabel.text = isNew ? "NEW" : data.evolves ? "EVOLVES" : "MAX";
        }
        synergyLabel.enabled = hasSynergy;
        if (hasSynergy)
        {
            Region(synergyLabel.rectTransform, SynergyRegion, theme.nativeSize);
            Text(synergyLabel, theme.font, SynergyColor, SynergyFontSize * scale, TextAlignmentOptions.BottomLeft);
            synergyLabel.text = synergy;
        }
        LayoutPips(theme, data.maxLevel, nextLevel);
        return level;
    }

    // Owned levels in the card's colour, the level on offer in bright gold, the rest empty.
    private void LayoutPips(UpgradeCardTheme theme, int levels, int nextLevel)
    {
        bool show = levels > 1 && levels <= pips.Length;
        float size = PipRegion.height, gap = show ? (PipRegion.width - levels * size) / (levels - 1) : 0f;
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i].enabled = show && i < levels;
            if (!pips[i].enabled) continue;
            Region(pips[i].rectTransform, new Rect(PipRegion.x + i * (size + gap), PipRegion.y, size, size), theme.nativeSize);
            pips[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            pips[i].color = i < nextLevel - 1 ? accentColor : i == nextLevel - 1 ? EvolveColor : new Color(1f, 1f, 1f, 0.16f);
        }
    }

    private TextMeshProUGUI Build(UpgradeCardTheme theme, Image icon, TextMeshProUGUI title, TextMeshProUGUI description, TextMeshProUGUI level)
    {
        root = (RectTransform)transform;
        var old = new Transform[transform.childCount];
        for (int i = 0; i < old.Length; i++) old[i] = transform.GetChild(i);

        var visGo = new GameObject("Card visual", typeof(RectTransform), typeof(AspectRatioFitter));
        visGo.layer = gameObject.layer;
        visGo.transform.SetParent(root, false);
        visualRoot = (RectTransform)visGo.transform;
        visualRoot.anchorMin = Vector2.zero;
        visualRoot.anchorMax = Vector2.one;
        visualRoot.offsetMin = visualRoot.offsetMax = Vector2.zero;
        var fitter = visGo.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = theme.nativeSize.x / Mathf.Max(1f, theme.nativeSize.y);

        icon.transform.SetParent(visualRoot, false);
        title.transform.SetParent(visualRoot, false);
        description.transform.SetParent(visualRoot, false);
        if (level != null) level.transform.SetParent(visualRoot, false);
        else level = Label(visualRoot, "Card level");
        foreach (var child in old)
            if (child != icon.transform && child != title.transform && child != description.transform && child != level.transform)
                child.gameObject.SetActive(false);

        var animator = GetComponent<Animator>();
        if (animator != null) animator.enabled = false;
        root.localScale = Vector3.one;
        root.localRotation = Quaternion.identity;
        var button = GetComponent<Button>();
        if (button != null) button.transition = Selectable.Transition.None;

        // Layer 1: Soft back-aura (TRULY behind Card background!)
        aura = MakeImage(visualRoot, "Card aura");
        aura.rectTransform.anchorMin = new Vector2(-0.14f, -0.08f);
        aura.rectTransform.anchorMax = new Vector2(1.14f, 1.06f);
        aura.rectTransform.offsetMin = aura.rectTransform.offsetMax = Vector2.zero;

        // Layer 2: Per-rarity Card background (CardBG_<Rarity>)
        cardBg = MakeImage(visualRoot, "Card background");

        // Layer 4: Sculpted Card frame (CardFrame_<Rarity>)
        frame = MakeImage(visualRoot, "Card frame");
        leftEdge = MakeImage(visualRoot, "Left edge ornament");
        rightEdge = MakeImage(visualRoot, "Right edge ornament");

        // Layer 5: Content (Icon, Title, Description, Level, Rarity label)
        icon.transform.SetAsLastSibling();
        title.transform.SetAsLastSibling();
        description.transform.SetAsLastSibling();
        level.transform.SetAsLastSibling();
        rarityLabel = Label(visualRoot, "Card rarity");
        emblem = MakeImage(visualRoot, "Rarity emblem");
        tagPlate = MakeImage(visualRoot, "Card tag plate");
        tagLabel = Label(visualRoot, "Card tag");
        synergyLabel = Label(visualRoot, "Card synergy");
        pips = new Image[5];
        for (int i = 0; i < pips.Length; i++) pips[i] = MakeImage(visualRoot, "Level pip " + (i + 1));

        // Layer 6: Focus highlight overlay
        focus = MakeImage(visualRoot, "Card focus");
        focus.enabled = false;
        built = true;
        return level;
    }

    private void Update()
    {
        if (!built) return;
        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        float t = Time.unscaledTime;

        bool active = hovered || selected;
        float targetScale = active ? 1.045f : 1f;
        currentScale = Mathf.MoveTowards(currentScale, targetScale, dt * 0.45f);
        visualRoot.localScale = Vector3.one * currentScale;

        UpdateAura(t);
    }

    private void UpdateAura(float t)
    {
        if (aura == null || !aura.enabled) return;
        bool active = hovered || selected;
        float baseAlpha = Rarity == UpgradeCardRarity.Legendary ? 0.55f : Rarity == UpgradeCardRarity.Epic ? 0.42f : 0.24f;
        float pulse = 0.86f + 0.14f * Mathf.Sin(t * (Rarity == UpgradeCardRarity.Legendary ? 3.0f : 2.2f) + GetInstanceID() * 0.1f);
        float a = Mathf.Clamp01(baseAlpha * pulse + (active ? 0.25f : 0f));
        aura.color = new Color(accentColor.r, accentColor.g, accentColor.b, a);
    }

    private void SyncFocus()
    {
        if (focus != null) focus.enabled = hovered || selected;
    }

    private Image MakeImage(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = Color.white;
        var r = image.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return image;
    }

    private TextMeshProUGUI Label(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        return go.GetComponent<TextMeshProUGUI>();
    }

    private static void Region(RectTransform rect, Rect region, Vector2 native)
    {
        rect.anchorMin = new Vector2(region.x / native.x, 1f - region.yMax / native.y);
        rect.anchorMax = new Vector2(region.xMax / native.x, 1f - region.y / native.y);
        rect.pivot = Vector2.one * 0.5f;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void Edge(RectTransform rect, bool right, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(right ? 1 : 0, 0.5f);
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2((right ? -1 : 1) * size.x * 0.5f, 0);
        rect.localScale = new Vector3(right ? -1 : 1, 1, 1);
    }

    private static void Text(TextMeshProUGUI text, TMP_FontAsset font, Color color, float size, TextAlignmentOptions alignment)
    {
        LocalizedText.Bind(text);
        if (font != null) text.GetComponent<LocalizedText>().SetSourceFont(font);
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Min(size, Mathf.Max(14f, size * 0.7f));
        text.alignment = alignment;
        text.margin = Vector4.zero;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
    }

    public void OnSelect(BaseEventData data) { selected = true; SyncFocus(); }
    public void OnDeselect(BaseEventData data) { selected = false; SyncFocus(); }
    public void OnPointerEnter(PointerEventData data) { hovered = true; MenuSound.Move(); SyncFocus(); }
    public void OnPointerExit(PointerEventData data) { hovered = false; SyncFocus(); }

    private void OnDisable()
    {
        hovered = selected = false;
        currentScale = 1f;
        if (visualRoot != null) visualRoot.localScale = Vector3.one;
        if (focus != null) focus.enabled = false;
    }
}
