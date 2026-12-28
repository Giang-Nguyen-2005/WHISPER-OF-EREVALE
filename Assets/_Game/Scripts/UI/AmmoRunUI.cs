using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AmmoLoadout))]
public class AmmoRunUI : MonoBehaviour
{
    // Same dark glass as the combat hotbar slots, so every HUD panel reads as one family.
    private static readonly Color PanelColor = new Color(0.04f, 0.06f, 0.08f, 0.90f);
    private const float Padding = 10f, SynergyWidth = 78f, AmmoSize = 32f * GothicUIKit.UnitsPerPixel;

    private AmmoLoadout loadout;
    private SmiteController smite;
    private RectTransform panel;
    private SurvivalRunUI runUI;
    private TextMeshProUGUI details;
    private readonly Image[] ammo = new Image[3], synergy = new Image[4];
    private readonly TextMeshProUGUI[] synergyLabels = new TextMeshProUGUI[4];
    private TMP_FontAsset font;
    private readonly bool[] unlocked = new bool[4];
    private (bool show, AmmoLoadout.AmmoKind kind, int mask, int pins, int stored)? layoutKey;

    private void Start()
    {
        loadout = GetComponent<AmmoLoadout>(); smite = GetComponent<SmiteController>();
        font = GameLocalization.VietnameseFont != null ? GameLocalization.VietnameseFont : TMP_Settings.defaultFontAsset;
        var canvas = new GameObject("Ammo and Synergy HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(transform, false); canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 195;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;

        var panelObject = new GameObject("Ammo Status", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(canvas.transform, false);
        panel = (RectTransform)panelObject.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        runUI = FindFirstObjectByType<SurvivalRunUI>();
        var background = panelObject.GetComponent<Image>(); var kit = GothicUIKit.Load(); background.sprite = kit != null ? kit.pill : null; background.type = Image.Type.Sliced; if (kit == null) background.color = PanelColor; background.raycastTarget = false;
        for (int i = 0; i < 3; i++) ammo[i] = Icon("Ammo Icon", kit != null && kit.ammoIcons != null && kit.ammoIcons.Length > i && kit.ammoIcons[i] != null ? kit.ammoIcons[i] : loadout.ammoIcons[i]);
        details = Label("Counters", 14);
        string[] names = { "FROST", "CIRCUIT", "ORBIT", "STEAM" };
        for (int i = 0; i < 4; i++)
        {
            synergy[i] = Icon(names[i], loadout.synergyIcons[i]);
            synergyLabels[i] = Label(names[i] + " Label", 12);
            synergyLabels[i].alignment = TextAlignmentOptions.Top;
            synergyLabels[i].text = names[i];
        }
        panel.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (panel == null) return;
        bool playing = GameManager.Instance != null && GameManager.Instance.State == RunState.Playing;
        var skills = loadout.Skills;
        // Only what is actually in play is drawn: an all-zero readout is just noise on screen.
        bool showAmmo = !PlayerProfile.SimpleControls || loadout.Kind != AmmoLoadout.AmmoKind.Ricochet;
        int pins = loadout.PinCount, stored = loadout.CapturedCount;
        unlocked[0] = skills != null && skills.SnowLevel > 0;
        unlocked[1] = smite != null && smite.isUnlocked && loadout.Kind == AmmoLoadout.AmmoKind.Pin;
        unlocked[2] = skills != null && skills.GravityLevel > 0;
        unlocked[3] = unlocked[0] && skills.FlameLevel >= 3;
        int mask = 0, synergyCount = 0;
        for (int i = 0; i < unlocked.Length; i++)
        {
            if (!unlocked[i]) continue;
            mask |= 1 << i;
            synergyCount++;
        }

        bool visible = playing && (showAmmo || pins > 0 || stored > 0 || synergyCount > 0);
        if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
        if (!visible) return;
        // Stacked under the pause button and the elemental panel, which grows with the number of skills.
        panel.anchoredPosition = new Vector2(16f, (runUI != null ? runUI.LeftColumnBottom : -43f) - 8f);

        var key = (showAmmo, loadout.Kind, mask, pins, stored);
        if (layoutKey.HasValue && layoutKey.Value == key) return;
        layoutKey = key;
        string counters = (pins > 0 ? $"PINNED {pins}" : "") + (pins > 0 && stored > 0 ? "  |  " : "") + (stored > 0 ? $"STORED {stored}/12" : "");
        if (details.text != counters) details.text = counters;
        Layout(showAmmo, counters.Length > 0, unlocked, synergyCount);
    }

    // Stack the visible rows top to bottom and shrink the backing panel to fit them.
    private void Layout(bool showAmmo, bool showCounters, bool[] unlocked, int synergyCount)
    {
        float y = -Padding, width = 0f;
        for (int i = 0; i < 3; i++)
        {
            // Only the loaded kind: cards change it, there is nothing to toggle.
            bool loaded = showAmmo && i == (int)loadout.Kind;
            ammo[i].gameObject.SetActive(loaded);
            if (loaded) Place(ammo[i].rectTransform, new Vector2(Padding, y), Vector2.one * AmmoSize);
        }
        if (showAmmo) { y -= AmmoSize + 6f; width = Mathf.Max(width, AmmoSize); }

        details.gameObject.SetActive(showCounters);
        if (showCounters)
        {
            float textWidth = Mathf.Ceil(details.GetPreferredValues(details.text).x) + 4f;
            Place(details.rectTransform, new Vector2(Padding, y), new Vector2(textWidth, 20f));
            y -= 24f; width = Mathf.Max(width, textWidth);
        }

        int column = 0;
        for (int i = 0; i < 4; i++)
        {
            synergy[i].gameObject.SetActive(unlocked[i]);
            synergyLabels[i].gameObject.SetActive(unlocked[i]);
            if (!unlocked[i]) continue;
            float x = Padding + column * SynergyWidth;
            Place(synergy[i].rectTransform, new Vector2(x + (SynergyWidth - 24f) * 0.5f, y), Vector2.one * 24f);
            Place(synergyLabels[i].rectTransform, new Vector2(x, y - 26f), new Vector2(SynergyWidth, 18f));
            column++;
        }
        if (synergyCount > 0) { y -= 46f; width = Mathf.Max(width, synergyCount * SynergyWidth); }

        panel.sizeDelta = new Vector2(width + Padding * 2f, -y + Padding - 4f);
    }

    private TextMeshProUGUI Label(string name, int fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(panel, false);
        var text = obj.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize; 
        text.color = new Color(1f, 0.86f, 0.58f); text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        // Thin dark outline, as on the hotbar labels, keeps the text readable over bright ground.
        text.outlineWidth = 0.18f; text.outlineColor = new Color32(10, 12, 16, 220);
        LocalizedText.Bind(text); return text;
    }

    private Image Icon(string name, Sprite sprite)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(panel, false);
        var image = obj.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }

    private void OnDisable() { if (panel != null) panel.gameObject.SetActive(false); }
}
