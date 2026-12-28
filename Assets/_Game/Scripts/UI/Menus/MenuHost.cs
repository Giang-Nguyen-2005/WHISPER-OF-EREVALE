using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Canvas and navigation for a set of menu screens: a stack with Back, the shade behind it, key hints, the wallet, messages,
/// and keyboard focus that is put back whenever a click or a closing window loses it.
/// </summary>
public class MenuHost : MonoBehaviour
{
    private static readonly List<MenuHost> Hosts = new List<MenuHost>();
    private readonly Dictionary<Type, MenuScreen> screens = new Dictionary<Type, MenuScreen>();
    private readonly List<MenuScreen> stack = new List<MenuScreen>();
    private readonly List<(CanvasGroup group, MenuShade[] uses)> shades = new List<(CanvasGroup, MenuShade[])>();
    private Transform screenRoot;
    private CanvasGroup chrome, whole;
    private KeyHints hints;
    private GameObject wallet;
    private TextMeshProUGUI walletText, message;
    private float messageUntil, coinsShown;
    private int order;
    public FrontEndTheme Theme { get; private set; }
    public MenuScreen Current => stack.Count > 0 ? stack[stack.Count - 1] : null;
    public bool IsOpen => stack.Count > 0;
    /// <summary>Raised when Back leaves the last screen.</summary>
    public event Action Emptied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => Hosts.Clear();

    public static MenuHost Create(Transform parent, string name, int order, FrontEndTheme theme)
    {
        var root = CreateCanvas(parent, name, order);
        var host = root.AddComponent<MenuHost>();
        host.order = order; host.Theme = theme; host.Build();
        return host;
    }
    /// <summary>Every runtime canvas uses 1280x720 units and grows with wider or taller windows.</summary>
    public static GameObject CreateCanvas(Transform parent, string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(parent, false);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order; canvas.pixelPerfect = true;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280f, 720f); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return root;
    }
    private void OnEnable() => Hosts.Add(this);
    private void OnDisable() => Hosts.Remove(this);

    private void Build()
    {
        var art = MenuArt.Load(); float side = art.shadeSide.rect.width * GothicUIKit.UnitsPerPixel;
        void Shade(Vector2 anchor, float solid, float alpha, params MenuShade[] uses)
        {
            var root = MenuUi.Fill("Shade", transform); var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = group.interactable = false;
            bool left = anchor.x < 0.5f;
            if (solid > 0f)
            {
                var block = MenuUi.Paint(MenuUi.Rect("Solid", root, anchor, 0f, 0f, solid, 0f), null, new Color(MenuUi.Night.r, MenuUi.Night.g, MenuUi.Night.b, 235f / 255f * alpha)).rectTransform;
                block.anchorMin = new Vector2(anchor.x, 0f); block.anchorMax = new Vector2(anchor.x, 1f); block.sizeDelta = new Vector2(solid, 0f);
            }
            var image = MenuUi.Paint(MenuUi.Rect("Dither", root, MenuUi.Left, 0f, 0f, side, 0f), art.shadeSide, new Color(1f, 1f, 1f, alpha)); image.type = Image.Type.Tiled;
            var rect = image.rectTransform; rect.pivot = new Vector2(0f, 0.5f);
            rect.anchorMin = new Vector2(anchor.x, 0f); rect.anchorMax = new Vector2(anchor.x, 1f); rect.sizeDelta = new Vector2(side, 0f);
            rect.anchoredPosition = new Vector2(left ? solid : -solid, 0f); rect.localScale = new Vector3(left ? 1f : -1f, 1f, 1f);
            shades.Add((group, uses));
        }
        Shade(MenuUi.Left, 0f, 1f, MenuShade.Left, MenuShade.BothSides);
        Shade(MenuUi.Left, 320f, 1f, MenuShade.LeftWide);
        Shade(new Vector2(1f, 0.5f), 100f, 1f, MenuShade.BothSides);
        Shade(new Vector2(1f, 0.5f), 560f, 1f, MenuShade.Right);
        foreach (var (use, alpha) in new[] { (MenuShade.Full, 0.86f), (MenuShade.Opaque, 0.96f) })
        {
            var full = MenuUi.Fill(use + " shade", transform); MenuUi.Paint(full, null, new Color(MenuUi.Night.r, MenuUi.Night.g, MenuUi.Night.b, alpha));
            var group = full.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false;
            shades.Add((group, new[] { use }));
        }
        whole = gameObject.AddComponent<CanvasGroup>();

        screenRoot = MenuUi.Fill("Screens", transform);
        var top = MenuUi.Fill("Chrome", transform); chrome = top.gameObject.AddComponent<CanvasGroup>(); chrome.alpha = 0f; chrome.blocksRaycasts = false;
        hints = KeyHints.Create(top, MenuUi.BottomLeft, MenuUi.Margin, 28f);
        walletText = MenuUi.Coins("Wallet", top, MenuUi.TopRight, 0f, 40f, Theme); wallet = walletText.transform.parent.gameObject;
        message = MenuUi.Label("Message", top, MenuUi.BottomRight, MenuUi.Margin, 28f, 620f, 32f, MenuUi.Caption, MenuUi.Gold, "", TextAlignmentOptions.Right);
        coinsShown = PlayerProfile.Current.coins;
    }

    public T Get<T>() where T : MenuScreen
    {
        if (!screens.TryGetValue(typeof(T), out var screen)) screens[typeof(T)] = screen = MenuScreen.Create<T>(this, screenRoot);
        return (T)screen;
    }
    /// <summary>Opens a screen on top; Back returns to the one below.</summary>
    public void Open(MenuScreen screen)
    {
        if (Current == screen) return;
        // Remember the item that led here, for the way back.
        var chosen = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (Current != null && chosen != null && chosen.transform.IsChildOf(Current.transform)) Current.LastFocus = chosen;
        if (Current != null) Current.Close();
        stack.Remove(screen); stack.Add(screen); Enter(screen, false);
    }
    /// <summary>Opens a screen as the only one, for example when the run state changes.</summary>
    public void OpenOnly(MenuScreen screen)
    {
        if (Current != null && Current != screen) Current.Close();
        stack.Clear(); stack.Add(screen); Enter(screen, false);
    }
    public void Back()
    {
        if (Current == null) return;
        MenuSound.Back(); Current.Close(); stack.RemoveAt(stack.Count - 1);
        if (Current != null) Enter(Current, true); else Emptied?.Invoke();
    }
    public void CloseAll()
    {
        if (Current != null) Current.Close();
        stack.Clear();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
    public void Confirm(string title, string body, string yes, Action action)
    {
        Get<ConfirmScreen>().Ask(title, body, yes, action); Open(Get<ConfirmScreen>());
    }
    public void Notify(string text) { message.text = text; messageUntil = Time.unscaledTime + 3.5f; }
    public void RefreshHints() { if (Current != null) hints.Show(Current.Hints); }
    public void Focus(GameObject target)
    {
        if (Current == null || target == null) return;
        Current.LastFocus = target; EventSystem.current?.SetSelectedGameObject(target);
    }

    private void Enter(MenuScreen screen, bool returning)
    {
        MenuSound.Hush(); screen.Open(returning); RefreshHints();
        EventSystem.current?.SetSelectedGameObject(null);
        EventSystem.current?.SetSelectedGameObject(screen.LastFocus);
    }
    private void Update()
    {
        var current = Current; float step = Time.unscaledDeltaTime / 0.2f;
        var wanted = current != null ? current.Shade : MenuShade.None;
        foreach (var (group, uses) in shades) group.alpha = Mathf.MoveTowards(group.alpha, uses.Contains(wanted) ? 1f : 0f, step);
        chrome.alpha = Mathf.MoveTowards(chrome.alpha, current != null ? 1f : 0f, step);
        wallet.SetActive(current != null && current.ShowsWallet);
        message.color = new Color(MenuUi.Gold.r, MenuUi.Gold.g, MenuUi.Gold.b, Mathf.Clamp01((messageUntil - Time.unscaledTime) / 0.5f));
        float coins = PlayerProfile.Current.coins;
        coinsShown = Mathf.MoveTowards(coinsShown, coins, Mathf.Max(60f, Mathf.Abs(coins - coinsShown) * 6f) * Time.unscaledDeltaTime);
        string text = Mathf.RoundToInt(coinsShown).ToString(); if (walletText.text != text) walletText.text = text;
        // The guide can open over another menu, which then steps aside completely.
        bool covered = Hosts.Any(h => h != this && h.IsOpen && h.order > order);
        whole.alpha = Mathf.MoveTowards(whole.alpha, covered ? 0f : 1f, step); whole.blocksRaycasts = !covered;
        if (current != null && !covered) KeepFocus(current);
    }
    private static void KeepFocus(MenuScreen current)
    {
        var events = EventSystem.current; if (events == null) return;
        var selected = events.currentSelectedGameObject;
        if (selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(current.transform)) current.LastFocus = selected;
        else if (current.LastFocus != null && current.LastFocus.activeInHierarchy) { MenuSound.Hush(); events.SetSelectedGameObject(current.LastFocus); }
        // The stages use the Input System module, where Space is not a confirm key; the camp's module already has it.
        if (selected != null && !(events.currentInputModule is StandaloneInputModule) && Input.GetKeyDown(KeyCode.Space))
            ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
    }
}
