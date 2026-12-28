using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Colours, type sizes and small builders shared by every menu screen. Positions are canvas units inward from an anchor.</summary>
public static class MenuUi
{
    // Cyan is focus, gold is a reward or the one main action. Everything else stays quiet.
    public static readonly Color Text = Hex(0xE4E1D6), Bright = Hex(0xFFFFFF), Muted = Hex(0x9AA8B5), Dim = Hex(0x66747F);
    public static readonly Color Echo = Hex(0x97F2F5), Gold = Hex(0xFFD98A), Ink = Hex(0x1C140D), Night = Hex(0x0A0F17), Good = Hex(0x8FE39A), Bad = Hex(0xFF8F78);
    public const float Title = 40f, Heading = 32f, Body = 24f, Caption = 16f;
    public const float Margin = 64f;
    public static readonly Vector2 TopLeft = new Vector2(0f, 1f), Top = new Vector2(0.5f, 1f), TopRight = Vector2.one, Left = new Vector2(0f, 0.5f), Center = Vector2.one * 0.5f,
        BottomLeft = Vector2.zero, Bottom = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f);

    private static Color Hex(int rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, float x, float y, float width, float height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = new Vector2(anchor.x > 0.9f ? -x : x, anchor.y > 0.9f ? -y : y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    public static RectTransform Fill(string name, Transform parent, float inset = 0f)
    {
        var rect = Rect(name, parent, Center, 0f, 0f, 0f, 0f);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
        return rect;
    }

    public static Image Paint(RectTransform rect, Sprite sprite, Color? color = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite; image.color = color ?? Color.white; image.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        return image;
    }

    /// <summary>A picture at a whole number of screen pixels per art pixel at 1080p (scale 1 is two).</summary>
    public static Image Picture(string name, Transform parent, Vector2 anchor, float x, float y, Sprite sprite, float scale = 1f)
    {
        Vector2 size = sprite != null ? sprite.rect.size * GothicUIKit.UnitsPerPixel * scale : Vector2.zero;
        return Paint(Rect(name, parent, anchor, x, y, size.x, size.y), sprite);
    }

    public static TextMeshProUGUI Label(string name, Transform parent, Vector2 anchor, float x, float y, float width, float height, float size, Color color, string text = "",
        TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        var label = Rect(name, parent, anchor, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = GameLocalization.VietnameseFont; label.fontSize = size; label.color = color; label.alignment = align;
        label.textWrappingMode = TextWrappingModes.Normal; label.raycastTarget = false; label.text = text;
        LocalizedText.Bind(label);
        return label;
    }

    /// <summary>Screen title with the thin breaking rule below it.</summary>
    public static TextMeshProUGUI Header(Transform parent, float x, string text)
    {
        Picture("Rule", parent, TopLeft, x, 88f, MenuArt.Load().rule);
        return Label("Title", parent, TopLeft, x, 36f, 640f, 48f, Title, Text, text, TextAlignmentOptions.Left);
    }

    /// <summary>A frameless line of a list: the lance points at it, the text brightens and slides a little.</summary>
    public static Button ListItem(string name, Transform parent, float x, float y, float width, string text, UnityEngine.Events.UnityAction action, bool main = false)
    {
        var rect = Rect(name, parent, TopLeft, x, y, width, 44f);
        var button = rect.gameObject.AddComponent<Button>();
        Clickable(button, rect);
        var label = Label("Label", rect, TopLeft, 0f, 0f, width, 44f, main ? Heading : Body, main ? Gold : Text, text, TextAlignmentOptions.Left);
        rect.gameObject.AddComponent<MenuFocus>().Lance(label, main ? Gold : Text);
        button.onClick.AddListener(action);
        return button;
    }

    /// <summary>Framed button for a decision. Only one per screen is gold.</summary>
    public static Button ActionButton(string name, Transform parent, Vector2 anchor, float x, float y, float width, string text, UnityEngine.Events.UnityAction action, bool main)
    {
        var rect = Rect(name, parent, anchor, x, y, width, 48f);
        var image = Paint(rect, GothicUIKit.Load().buttonIdle); image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        GothicUIKit.Style(button, main);
        Label("Label", rect, Center, 0f, 1f, width - 24f, 40f, Body, main ? Ink : Text, text, TextAlignmentOptions.Center);
        var ring = Paint(Fill("Focus", rect, -5f), MenuArt.Load().tileFocus); ring.fillCenter = false;
        rect.gameObject.AddComponent<MenuFocus>().Frame(ring);
        button.onClick.AddListener(action);
        return button;
    }

    /// <summary>Coin and number. Used for prices, rewards and the wallet.</summary>
    public static TextMeshProUGUI Coins(string name, Transform parent, Vector2 anchor, float x, float y, FrontEndTheme theme, float size = Body)
    {
        var row = Rect(name, parent, anchor, x, y, 150f, 32f);
        var coin = Paint(Rect("Coin", row, Left, 0f, 0f, 24f, 24f), theme.coin); coin.preserveAspect = true;
        return Label("Amount", row, Left, 32f, 0f, 118f, 32f, size, Gold, "", TextAlignmentOptions.Left);
    }

    /// <summary>An invisible hit area; the look comes from MenuFocus.</summary>
    public static void Clickable(Selectable target, RectTransform rect)
    {
        var hit = Paint(rect, null, Color.clear); hit.raycastTarget = true;
        target.targetGraphic = hit; target.transition = Selectable.Transition.None;
    }

    /// <summary>Up and down through a list; the ends wrap around. Left and right are free for values and pages.</summary>
    public static void Column(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
            items[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = items[(i + items.Length - 1) % items.Length], selectOnDown = items[(i + 1) % items.Length] };
    }

    public static void Row(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
            items[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? items[i - 1] : null, selectOnRight = i < items.Length - 1 ? items[i + 1] : null };
    }

    public static void Link(Selectable from, Selectable up = null, Selectable down = null, Selectable left = null, Selectable right = null)
    {
        var nav = from.navigation; nav.mode = Navigation.Mode.Explicit;
        if (up != null) nav.selectOnUp = up;
        if (down != null) nav.selectOnDown = down;
        if (left != null) nav.selectOnLeft = left;
        if (right != null) nav.selectOnRight = right;
        from.navigation = nav;
    }
}
