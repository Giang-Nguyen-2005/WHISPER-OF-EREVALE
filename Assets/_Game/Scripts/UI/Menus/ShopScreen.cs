using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Six permanent upgrades beside the merchant. Click or move to a tile to read it; Enter or the gold button buys.</summary>
public class ShopScreen : MenuScreen
{
    private class Tile { public Selectable target; public Image icon, chosen, coin, check; public Image[] pips; public TextMeshProUGUI price; }
    private const float X = 24f, Width = 248f, Height = 164f, Gap = 16f;
    private readonly Tile[] tiles = new Tile[UpgradeShop.Count];
    private int selected;
    private float readyAt;
    private TextMeshProUGUI title, effect, now, next, buyLabel, state;
    private Image arrow;
    private Button buy;
    /// <summary>Raised after a purchase was saved.</summary>
    public Action Bought;

    public override MenuShade Shade => MenuShade.Right;
    public override bool ShowsWallet => true;
    public override (string, string)[] Hints => new[] { ("Enter", "Buy"), ("Esc", "Back") };
    protected override Selectable FirstFocus => tiles[selected].target;

    public void PrepareVisit()
    {
        // The submit that opened the shop must never buy the first rank.
        readyAt = Time.unscaledTime + 0.25f;
        if (UpgradeShop.State(selected) == UpgradeShop.Offer.Affordable) return;
        for (int i = 0; i < UpgradeShop.Count; i++)
            if (UpgradeShop.State(i) == UpgradeShop.Offer.Affordable) { selected = i; break; }
    }

    protected override void Build()
    {
        var area = MenuUi.Rect("Shop", Root, MenuUi.TopRight, MenuUi.Margin, 0f, Width * 3f + Gap * 2f, 680f);
        MenuUi.Header(area, 0f, "Merchant");
        for (int i = 0; i < tiles.Length; i++) tiles[i] = BuildTile(area, i);
        for (int i = 0; i < tiles.Length; i++)
            MenuUi.Link(tiles[i].target, i >= 3 ? tiles[i - 3].target : null, i < 3 ? tiles[i + 3].target : null, i % 3 > 0 ? tiles[i - 1].target : null, i % 3 < 2 ? tiles[i + 1].target : null);
        float y = 120f + Height * 2f + Gap + 28f;
        title = MenuUi.Label("Name", area, MenuUi.TopLeft, 0f, y, 480f, 40f, MenuUi.Heading, MenuUi.Bright);
        effect = MenuUi.Label("Effect", area, MenuUi.TopLeft, 0f, y + 44f, 480f, 24f, MenuUi.Caption, MenuUi.Muted);
        now = MenuUi.Label("Now", area, MenuUi.TopLeft, 0f, y + 72f, 120f, 40f, MenuUi.Heading, MenuUi.Text, "", TextAlignmentOptions.Left);
        arrow = MenuUi.Picture("Arrow", area, MenuUi.TopLeft, 124f, y + 83f, Art.arrow);
        next = MenuUi.Label("Next", area, MenuUi.TopLeft, 152f, y + 72f, 160f, 40f, MenuUi.Heading, MenuUi.Echo, "", TextAlignmentOptions.Left);
        buy = MenuUi.ActionButton("Buy", area, MenuUi.TopRight, 0f, y + 8f, Width, "Buy", () => Purchase(selected), true);
        buyLabel = buy.GetComponentInChildren<TextMeshProUGUI>();
        state = MenuUi.Label("State", area, MenuUi.TopRight, 0f, y + 64f, Width, 48f, MenuUi.Caption, MenuUi.Muted, "", TextAlignmentOptions.Top);
    }

    private Tile BuildTile(Transform area, int index)
    {
        var tile = new Tile();
        var rect = MenuUi.Rect(UpgradeShop.Name(index), area, MenuUi.TopLeft, index % 3 * (Width + Gap), 120f + index / 3 * (Height + Gap), Width, Height);
        var back = MenuUi.Paint(rect, Art.tile); back.raycastTarget = true;
        tile.target = rect.gameObject.AddComponent<Selectable>(); tile.target.transition = Selectable.Transition.None; tile.target.targetGraphic = back;
        tile.chosen = MenuUi.Paint(MenuUi.Fill("Chosen", rect), Art.tileChosen); tile.chosen.fillCenter = false;
        var ring = MenuUi.Paint(MenuUi.Fill("Focus", rect), Art.tileFocus); ring.fillCenter = false;
        tile.icon = MenuUi.Picture("Icon", rect, MenuUi.TopLeft, 16f, 14f, Art.shopIcons[index], 1.5f);
        tile.pips = new Image[PlayerProfile.MaxRank];
        for (int p = 0; p < tile.pips.Length; p++) tile.pips[p] = MenuUi.Picture("Pip", rect, MenuUi.TopRight, 16f + (tile.pips.Length - 1 - p) * 18f, 20f, Art.pipOff, 1f);
        MenuUi.Label("Name", rect, MenuUi.TopLeft, 16f, 84f, Width - 32f, 32f, MenuUi.Body, MenuUi.Text, UpgradeShop.Name(index), TextAlignmentOptions.Left);
        tile.price = MenuUi.Coins("Price", rect, MenuUi.BottomLeft, 16f, 10f, Host.Theme);
        tile.coin = tile.price.transform.parent.GetComponentInChildren<Image>();
        tile.check = MenuUi.Picture("Maxed", rect, MenuUi.BottomLeft, 16f, 16f, Art.check);
        var focus = rect.gameObject.AddComponent<MenuFocus>(); focus.followsMouse = false; focus.Frame(ring);
        focus.Focused += () => { selected = index; Refresh(); };
        focus.Submitted += () => Purchase(index);
        return tile;
    }

    private void Purchase(int index)
    {
        if (Time.unscaledTime < readyAt) return;
        readyAt = Time.unscaledTime + 0.3f;
        if (!UpgradeShop.Buy(index, out string error)) { MenuSound.Deny(); Host.Notify(error); return; }
        tiles[index].icon.transform.localScale = Vector3.one * 1.25f;
        Refresh();
        if (!buy.interactable) Host.Focus(tiles[index].target.gameObject);
        Bought?.Invoke();
    }

    protected override void Refresh()
    {
        for (int i = 0; i < tiles.Length; i++)
        {
            var tile = tiles[i]; var offer = UpgradeShop.State(i); int rank = UpgradeShop.Rank(i);
            for (int p = 0; p < tile.pips.Length; p++) tile.pips[p].sprite = p < rank ? Art.pipOn : Art.pipOff;
            bool maxed = offer == UpgradeShop.Offer.Maxed;
            tile.chosen.enabled = i == selected; tile.check.enabled = maxed; tile.coin.enabled = !maxed;
            tile.price.text = maxed ? "Maxed" : UpgradeShop.Price(i).ToString();
            tile.price.color = maxed ? MenuUi.Good : offer == UpgradeShop.Offer.Affordable ? MenuUi.Gold : MenuUi.Dim;
            tile.coin.color = offer == UpgradeShop.Offer.TooExpensive ? new Color(1f, 1f, 1f, 0.4f) : Color.white;
        }
        var current = UpgradeShop.State(selected); int now_ = UpgradeShop.Rank(selected); bool full = current == UpgradeShop.Offer.Maxed;
        title.text = UpgradeShop.Name(selected); effect.text = UpgradeShop.Effect(selected);
        now.text = UpgradeShop.Bonus(selected, now_); next.text = full ? "" : UpgradeShop.Bonus(selected, now_ + 1); arrow.enabled = !full;
        float end = Mathf.Ceil(now.GetPreferredValues(now.text).x);
        arrow.rectTransform.anchoredPosition = new Vector2(end + 16f, arrow.rectTransform.anchoredPosition.y); next.rectTransform.anchoredPosition = new Vector2(end + 44f, next.rectTransform.anchoredPosition.y);
        buy.interactable = current == UpgradeShop.Offer.Affordable; buyLabel.text = full ? "Maxed" : "Buy"; buyLabel.color = buy.interactable ? MenuUi.Ink : MenuUi.Muted;
        state.text = full ? "Nothing more to learn here." : current == UpgradeShop.Offer.TooExpensive ? "Gold still needed: " + (UpgradeShop.Price(selected) - PlayerProfile.Current.coins) : "Works from the next run.";
        state.color = current == UpgradeShop.Offer.TooExpensive ? MenuUi.Bad : MenuUi.Muted;
        for (int i = 3; i < tiles.Length; i++)
        {
            var navigation = tiles[i].target.navigation;
            navigation.selectOnDown = UpgradeShop.State(i) == UpgradeShop.Offer.Affordable ? buy : null;
            tiles[i].target.navigation = navigation;
        }
        MenuUi.Link(buy, up: tiles[3 + selected % 3].target, left: tiles[selected].target);
    }
    private void Update()
    {
        foreach (var tile in tiles) if (tile != null) tile.icon.transform.localScale = Vector3.Lerp(tile.icon.transform.localScale, Vector3.one, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
    }
}
