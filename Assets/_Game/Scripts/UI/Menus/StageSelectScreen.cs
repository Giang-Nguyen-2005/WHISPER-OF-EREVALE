using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The journey as four pictures on one road. The chosen stage explains itself below them.</summary>
public class StageSelectScreen : MenuScreen
{
    private class Panel { public Selectable tile; public Image picture, boss, chosen, state; public TextMeshProUGUI name; public Image[] pips; public Image road; }
    private static readonly string[] Special = { "The first hunt. It slams the ground: step out of the red circle.", "Venom pools stay on the ground. Stop its brood early.",
        "Thrown blades fly back. Leave the ice ring before it closes.", "Stars fall in patterns. Survive the total eclipse." };
    private const float Width = 200f * GothicUIKit.UnitsPerPixel, Height = 232f * GothicUIKit.UnitsPerPixel, Gap = 28f, PanelTop = 116f;
    private CampaignCatalog catalog;
    private Action<int> enter;
    private Panel[] panels;
    private int selected;
    private TextMeshProUGUI title, boss, special, reward, rewardCaption, startLabel;
    private Button start;

    public StageSelectScreen With(CampaignCatalog campaign, Action<int> onEnter) { catalog = campaign; enter = onEnter; return this; }
    public override MenuShade Shade => MenuShade.Full;
    public override bool ShowsWallet => true;
    public override (string, string)[] Hints => new[] { ("A D", "Choose"), ("Enter", "Set out"), ("Esc", "Back") };
    protected override Selectable FirstFocus => panels[selected].tile;
    private bool Unlocked(int index) => catalog.Unlocked(index);
    private bool Cleared(int index) => PlayerProfile.Current.clearedStages.Contains(catalog.stages[index].id);
    public static string BossName(CampaignCatalog.Stage stage) => Regex.Replace(stage.bossTag.Replace("Boss_", ""), "(?<=[a-z])(?=[A-Z])", " ");

    protected override void Build()
    {
        MenuUi.Header(Root, MenuUi.Margin, "Choose a stage");
        // Centred as one block, so wider windows get more world at the sides, not wider gaps.
        var row = MenuUi.Rect("Journey", Root, MenuUi.Top, 0f, PanelTop, Width * 4f + Gap * 3f, 520f);
        panels = new Panel[catalog.stages.Length];
        for (int i = 0; i < panels.Length; i++) panels[i] = BuildPanel(row, i);
        float y = Height + 28f;
        title = MenuUi.Label("Name", row, MenuUi.TopLeft, 0f, y, 620f, 40f, MenuUi.Heading, MenuUi.Bright);
        boss = MenuUi.Label("Boss", row, MenuUi.TopLeft, 0f, y + 44f, 620f, 24f, MenuUi.Caption, MenuUi.Echo);
        special = MenuUi.Label("Special", row, MenuUi.TopLeft, 0f, y + 74f, 620f, 72f, MenuUi.Body, MenuUi.Text);
        rewardCaption = MenuUi.Label("Reward caption", row, MenuUi.TopRight, 296f, y + 4f, 190f, 24f, MenuUi.Caption, MenuUi.Muted, "Victory reward");
        reward = MenuUi.Coins("Reward", row, MenuUi.TopRight, 336f, y + 34f, Host.Theme);
        start = MenuUi.ActionButton("Start", row, MenuUi.TopRight, 0f, y + 16f, 266f, "Start", () => enter(selected), true);
        startLabel = start.GetComponentInChildren<TextMeshProUGUI>();
        var tiles = new Selectable[panels.Length]; for (int i = 0; i < tiles.Length; i++) tiles[i] = panels[i].tile;
        MenuUi.Row(tiles);
        foreach (var tile in tiles) MenuUi.Link(tile, down: start);
        for (int i = 0; i < panels.Length; i++) if (Unlocked(i) && !Cleared(i)) selected = i; // the next unbeaten stage
    }

    private Panel BuildPanel(Transform row, int index)
    {
        var stage = catalog.stages[index]; var panel = new Panel();
        var rect = MenuUi.Rect(stage.id, row, MenuUi.TopLeft, index * (Width + Gap), 0f, Width, Height);
        panel.picture = MenuUi.Paint(rect, Art.stagePictures[index]); panel.picture.raycastTarget = true;
        panel.tile = rect.gameObject.AddComponent<Selectable>(); panel.tile.transition = Selectable.Transition.None; panel.tile.targetGraphic = panel.picture;
        panel.boss = MenuUi.Picture("Boss", rect, MenuUi.Top, 0f, 44f, stage.portrait);
        var edge = MenuUi.Paint(MenuUi.Fill("Edge", rect, -4f), Art.tile); edge.fillCenter = false;
        panel.chosen = MenuUi.Paint(MenuUi.Fill("Chosen", rect, -4f), Art.tileChosen); panel.chosen.fillCenter = false;
        var ring = MenuUi.Paint(MenuUi.Fill("Focus", rect, -4f), Art.tileFocus); ring.fillCenter = false;
        panel.name = MenuUi.Label("Name", rect, MenuUi.BottomLeft, 16f, 40f, Width - 32f, 32f, MenuUi.Body, MenuUi.Text, stage.title, TextAlignmentOptions.Left);
        panel.pips = new Image[catalog.stages.Length];
        for (int p = 0; p < panel.pips.Length; p++) panel.pips[p] = MenuUi.Picture("Pip", rect, MenuUi.BottomLeft, 16f + p * 16f, 20f, p <= index ? Art.pipOn : Art.pipOff);
        panel.state = MenuUi.Picture("State", rect, MenuUi.BottomRight, 16f, 16f, Art.check);
        if (index > 0)
        {
            panel.road = MenuUi.Paint(MenuUi.Rect("Road", row, MenuUi.TopLeft, index * (Width + Gap) - Gap + 2f, Height * 0.5f, 24f, 4f), Art.roadOn);
            panel.road.type = Image.Type.Tiled;
        }
        var focus = rect.gameObject.AddComponent<MenuFocus>(); focus.followsMouse = false; focus.Frame(ring);
        focus.Focused += () => Choose(index);
        focus.Submitted += () => Submit(index);
        return panel;
    }
    private void Submit(int index)
    {
        if (Unlocked(index)) { MenuSound.Confirm(); enter(index); }
        else { MenuSound.Deny(); Host.Notify("Beat the stage before this one first."); }
    }
    public void Choose(int index) { selected = index; ShowDetails(); }

    protected override void Refresh()
    {
        // Browsing a locked stage should not strand the next visit on a disabled Start.
        if (!Unlocked(selected))
        {
            selected = 0;
            for (int i = 1; i < panels.Length; i++)
                if (Unlocked(i)) selected = i;
        }
        for (int i = 0; i < panels.Length; i++)
        {
            bool open = Unlocked(i), beaten = Cleared(i); var panel = panels[i];
            panel.picture.color = open ? Color.white : new Color(0.34f, 0.38f, 0.46f);
            // The boss is only an outline until it has been beaten once.
            panel.boss.color = beaten ? Color.white : open ? new Color(0.06f, 0.07f, 0.11f) : new Color(0.03f, 0.04f, 0.06f, 0.85f);
            panel.name.color = open ? MenuUi.Bright : MenuUi.Muted;
            panel.state.sprite = beaten ? Art.check : Art.lockIcon; panel.state.enabled = beaten || !open;
            panel.state.rectTransform.sizeDelta = panel.state.sprite.rect.size * GothicUIKit.UnitsPerPixel;
            if (panel.road != null) panel.road.sprite = open ? Art.roadOn : Art.roadOff;
        }
        ShowDetails();
    }
    private void ShowDetails()
    {
        if (panels == null) return;
        var stage = catalog.stages[selected]; bool open = Unlocked(selected);
        for (int i = 0; i < panels.Length; i++) panels[i].chosen.enabled = i == selected;
        title.text = stage.title; boss.text = "Boss: " + BossName(stage);
        special.text = open ? Special[Mathf.Min(selected, Special.Length - 1)] : "Locked. Beat " + BossName(catalog.stages[selected - 1]) + " to open the way.";
        special.color = open ? MenuUi.Text : MenuUi.Muted;
        reward.text = "+" + (PlayerProfile.RewardAmount(0, 0f, true) + stage.victoryGoldBonus);
        start.interactable = open; startLabel.text = open ? "Start" : "Locked"; startLabel.color = open ? MenuUi.Ink : MenuUi.Muted;
        var navigation = panels[selected].tile.navigation;
        navigation.selectOnDown = open ? start : null;
        panels[selected].tile.navigation = navigation;
        MenuUi.Link(start, up: panels[selected].tile);
    }
}
