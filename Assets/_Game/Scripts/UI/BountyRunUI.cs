using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BountyDirector))]
public class BountyRunUI : MonoBehaviour
{
    private GameManager game;
    private BountyDirector director;
    private Transform player;
    private GameObject card, healthBar;
    private RectTransform arrow, healthFill;
    private TextMeshProUGUI title, status, details;
    private TMP_FontAsset font;
    private (BountyPhase phase, int seconds, int metres, bool exposed, string title, string message)? lastStatus;
    private static readonly Color Ink = new Color(1f, 0.87f, 0.58f);

    private void Start()
    {
        game = GetComponent<GameManager>(); director = GetComponent<BountyDirector>();
        var owner = FindFirstObjectByType<PlayerManager>(); player = owner != null ? owner.transform : null;
        var front = GetComponent<FrontEndUI>(); var theme = front != null ? front.theme : null;
        font = theme != null ? theme.font : TMP_Settings.defaultFontAsset;
        var canvas = new GameObject("Optional Hunt HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(transform, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 190;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        card = Box("Hunt Card", canvas.transform, new Vector2(-18, 115), new Vector2(320, 154), Color.white);
        var rect = (RectTransform)card.transform; rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f); rect.pivot = new Vector2(1f, 0f);
        var skin = card.GetComponent<Image>(); var kit = GothicUIKit.Load(); skin.sprite = kit != null ? kit.pill : null; skin.type = Image.Type.Sliced;
        if (kit == null) skin.color = new Color(0.07f, 0.10f, 0.14f);
        title = Label("Hunt Title", new Vector2(16, -14), new Vector2(255, 24), 18);
        status = Label("Hunt Progress", new Vector2(16, -43), new Vector2(280, 22), 16);
        details = Label("Hunt Instructions", new Vector2(16, -89), new Vector2(288, 52), 15);
        healthBar = Box("Target Health", card.transform, new Vector2(16, -73), new Vector2(288, 6), new Color(0.04f, 0.05f, 0.08f));
        var bar = (RectTransform)healthBar.transform; bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f); bar.pivot = new Vector2(0f, 1f);
        var fill = Box("Health Fill", healthBar.transform, Vector2.zero, Vector2.zero, PixelBar.Health);
        healthFill = (RectTransform)fill.transform; healthFill.anchorMin = Vector2.zero; healthFill.anchorMax = Vector2.one;
        healthFill.offsetMin = healthFill.offsetMax = Vector2.zero;
        var pointer = new GameObject("Target Direction", typeof(RectTransform)); pointer.transform.SetParent(card.transform, false);
        arrow = (RectTransform)pointer.transform; arrow.anchorMin = arrow.anchorMax = new Vector2(1f, 1f);
        arrow.anchoredPosition = new Vector2(-24, -24); arrow.sizeDelta = Vector2.one * 24f;
        var upper = Box("Arrow Upper", arrow, new Vector2(-2, 5), new Vector2(17, 3), Ink);
        var lower = Box("Arrow Lower", arrow, new Vector2(-2, -5), new Vector2(17, 3), Ink);
        upper.transform.localRotation = Quaternion.Euler(0, 0, -45f); lower.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        card.SetActive(false);
    }
    private void Update()
    {
        bool visible = game != null && game.State == RunState.Playing && director.Phase != BountyPhase.Idle;
        if (card.activeSelf != visible) card.SetActive(visible);
        if (!visible) { lastStatus = null; return; }
        title.text = director.Phase == BountyPhase.Cache ? "SUPPLY CACHE" : director.Phase == BountyPhase.Resolved ? "HUNT RESULT" : director.Title;
        var target = director.Target;
        bool hunting = director.Phase == BountyPhase.Hunting && target != null;
        if (healthBar.activeSelf != hunting) healthBar.SetActive(hunting);
        if (hunting) healthFill.anchorMax = new Vector2(target.HealthFraction, 1f);
        float distance = director.HasLocation ? director.Distance : 0f;
        bool showArrow = player != null && distance > 1.6f;
        if (arrow.gameObject.activeSelf != showArrow) arrow.gameObject.SetActive(showArrow);
        var view = showArrow ? Camera.main : null;
        if (view != null)
        {
            Vector2 direction = view.WorldToScreenPoint(director.Location) - view.WorldToScreenPoint(player.position);
            arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        int seconds = Mathf.CeilToInt(director.Remaining);
        int metres = Mathf.FloorToInt(distance + 0.5f);
        bool exposed = hunting && target.Exposed;
        var key = (director.Phase, seconds, metres, exposed, director.Title, director.Message);
        if (lastStatus.HasValue && lastStatus.Value == key) return;
        lastStatus = key;
        switch (director.Phase)
        {
            case BountyPhase.Warning:
                status.text = $"OPTIONAL HUNT IN {seconds}s  |  {metres}m";
                details.text = "Defeat the sentinel within 30s.\nReward: " + director.RewardLabel;
                break;
            case BountyPhase.Hunting:
                status.text = $"{seconds}s LEFT  |  {metres}m  |  {(exposed ? "EXPOSED +20%" : "HUNTING")}";
                details.text = "Dodge the red pulse, then strike.\nReward: " + director.RewardLabel;
                break;
            case BountyPhase.Cache:
                status.text = $"MOVE TO CACHE  {metres}m  |  {seconds}s";
                details.text = director.RewardLabel + "\nSupplies expire if left behind.";
                break;
            case BountyPhase.Resolved:
                status.text = $"HUNTS {director.CompletedHunts}/{director.TotalHunts}  |  CACHES {director.CachesClaimed}/{director.TotalHunts}";
                details.text = director.Message;
                break;
        }
    }
    private TextMeshProUGUI Label(string name, Vector2 position, Vector2 size, float fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(card.transform, false);
        var rect = (RectTransform)obj.transform; rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var text = obj.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize;
        text.color = Ink; text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false;
        LocalizedText.Bind(text);
        return text;
    }
    private static GameObject Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return obj;
    }
    private void OnDisable() { if (card != null) card.SetActive(false); }
}
