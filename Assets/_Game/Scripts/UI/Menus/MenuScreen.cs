using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>How much of the world a screen covers. The host fades between them, so moving between screens never flashes.</summary>
public enum MenuShade { None, Left, LeftWide, Right, BothSides, Full, Opaque }

/// <summary>
/// One menu screen. Build() creates it once, Refresh() runs every time it opens. The host owns opening, closing and Esc;
/// a screen only says what it shows, what gets focus first and what the player chose.
/// </summary>
public abstract class MenuScreen : MonoBehaviour
{
    private const float OpenSeconds = 0.18f, CloseSeconds = 0.12f, Travel = 12f;
    private CanvasGroup group;
    private bool built;
    protected MenuHost Host { get; private set; }
    protected RectTransform Root { get; private set; }
    protected static MenuArt Art => MenuArt.Load();
    internal GameObject LastFocus;

    public virtual MenuShade Shade => MenuShade.Left;
    public virtual bool ShowsWallet => false;
    public virtual (string key, string caption)[] Hints => new[] { ("Enter", "Select"), ("Esc", "Back") };
    protected abstract void Build();
    protected virtual void Refresh() { }
    protected virtual void Closed() { }
    protected abstract Selectable FirstFocus { get; }
    public virtual void Back() => Host.Back();

    internal static T Create<T>(MenuHost host, Transform parent) where T : MenuScreen
    {
        var root = MenuUi.Fill(typeof(T).Name, parent);
        var screen = root.gameObject.AddComponent<T>();
        screen.Host = host; screen.Root = root; screen.group = root.gameObject.AddComponent<CanvasGroup>();
        root.gameObject.SetActive(false);
        return screen;
    }
    internal void Open(bool returning)
    {
        gameObject.SetActive(true);
        if (!built) { built = true; Build(); }
        Refresh();
        if (!returning || LastFocus == null) LastFocus = FirstFocus != null ? FirstFocus.gameObject : null;
        Host.StartCoroutine(Fade(true));
    }
    internal void Close() { if (gameObject.activeSelf) { Closed(); Host.StartCoroutine(Fade(false)); } }

    private int fade;
    private IEnumerator Fade(bool opening)
    {
        int mine = ++fade;
        group.interactable = group.blocksRaycasts = opening;
        float seconds = opening ? OpenSeconds : CloseSeconds, from = group.alpha, to = opening ? 1f : 0f;
        if (opening) from = 0f;
        for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
        {
            float t = 1f - Mathf.Pow(1f - time / seconds, 2f);
            group.alpha = Mathf.Lerp(from, to, t);
            Root.anchoredPosition = opening ? new Vector2(Mathf.Round(-Travel * (1f - t)), 0f) : Vector2.zero;
            yield return null;
            if (mine != fade) yield break;
        }
        group.alpha = to; Root.anchoredPosition = Vector2.zero;
        if (!opening) gameObject.SetActive(false);
    }
}
