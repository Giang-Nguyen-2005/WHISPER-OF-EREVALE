using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AmmoLoadout))]
public class AmmoRunUI : MonoBehaviour
{
    private AmmoLoadout loadout;
    private GunWeapon gun;
    private SmiteController smite;
    private GameObject panel;
    private TextMeshProUGUI status, details;
    private readonly Image[] ammo = new Image[3], synergy = new Image[4];
    private TMP_FontAsset font;
    private void Start()
    {
        loadout = GetComponent<AmmoLoadout>(); gun = GetComponent<PlayerCombat>().gunWeapon as GunWeapon; smite = GetComponent<SmiteController>();
        var front = FindFirstObjectByType<FrontEndUI>();
        font = front != null && front.theme != null ? front.theme.font : TMP_Settings.defaultFontAsset;
        var canvas = new GameObject("Ammo and Synergy HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(transform, false); canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 195;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        panel = new GameObject("Ammo Status", typeof(RectTransform)); panel.transform.SetParent(canvas.transform, false);
        var rect = (RectTransform)panel.transform; rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = new Vector2(20, -225); rect.sizeDelta = new Vector2(385, 135);
        status = Label("Magazine", new Vector2(0, 0), new Vector2(385, 23), 18);
        details = Label("Counters", new Vector2(0, -51), new Vector2(385, 22), 15);
        for (int i = 0; i < 3; i++) ammo[i] = Icon("Ammo Icon", loadout.ammoIcons[i], new Vector2(i * 38, -27));
        string[] names = { "FROST", "CIRCUIT", "ORBIT", "STEAM" };
        for (int i = 0; i < 4; i++)
        {
            synergy[i] = Icon(names[i], loadout.synergyIcons[i], new Vector2(i * 80, -78));
            Label(names[i] + " Label", new Vector2(i * 80, -106), new Vector2(78, 20), 13).text = names[i];
        }
        panel.SetActive(false);
    }
    private void Update()
    {
        bool visible = GameManager.Instance != null && GameManager.Instance.State == RunState.Playing;
        panel.SetActive(visible); if (!visible) return;
        status.text = $"Q  {loadout.DisplayName}  {gun.CurrentAmmo}/{gun.MagazineSize}" + (gun.IsReloading ? "  RELOADING" : "  |  F RELOAD");
        details.text = $"PINNED {loadout.PinCount}  |  STORED {loadout.CapturedCount}/12";
        for (int i = 0; i < 3; i++) ammo[i].color = i == (int)loadout.Kind ? Color.white : new Color(1, 1, 1, 0.35f);
        var skills = loadout.Skills;
        synergy[0].color = Availability(skills.SnowLevel > 0);
        synergy[1].color = Availability(smite != null && smite.isUnlocked);
        synergy[2].color = Availability(skills.GravityLevel > 0);
        synergy[3].color = Availability(skills.SnowLevel > 0 && skills.FlameLevel >= 3);
    }
    private static Color Availability(bool unlocked) => unlocked ? Color.white : new Color(1, 1, 1, 0.25f);
    private TextMeshProUGUI Label(string name, Vector2 position, Vector2 size, int fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(panel.transform, false);
        Place((RectTransform)obj.transform, position, size);
        var text = obj.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize;
        text.color = new Color(1f, 0.86f, 0.58f); text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false; LocalizedText.Bind(text); return text;
    }
    private Image Icon(string name, Sprite sprite, Vector2 position)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(panel.transform, false);
        Place((RectTransform)obj.transform, position, Vector2.one * 24f);
        var image = obj.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image;
    }
    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }
    private void OnDisable() { if (panel != null) panel.SetActive(false); }
}
