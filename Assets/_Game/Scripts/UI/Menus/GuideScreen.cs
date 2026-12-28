using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Five short pages: one picture of play and at most two sentences.</summary>
public class GuideScreen : MenuScreen
{
    private static readonly (string title, string text, string key, string action)[] Pages =
    {
        ("Move and shoot", "Keep moving. The weapon finds the nearest enemy and fires by itself.", "W A S D", "Move"),
        ("Dash lance", "Dash through a marked enemy to blow the mark up. Nothing can hurt you during the dash.", "Space", "Dash lance"),
        ("Grow stronger", "Gems raise your level: pick one of three cards. When mana is full, start the Awakening.", "R", "Awakening, with full mana"),
        ("Red means danger", "Leave the red area before it fills. The boss arrives after three minutes.", "Space", "Dash lance"),
        ("Back at camp", "Every finished run pays gold. The merchant turns it into upgrades that stay.", "E", "Talk to the merchant"),
    };
    private const float Width = 400f * GothicUIKit.UnitsPerPixel * 1.25f;
    private Image picture;
    private TextMeshProUGUI title, text;
    private readonly Image[] dots = new Image[Pages.Length];
    private KeyHints key;
    private Button next;
    private TextMeshProUGUI nextLabel;
    private int page;
    public Action Finished;
    public static int PageCount => Pages.Length;

    public override MenuShade Shade => MenuShade.Opaque;
    public override (string, string)[] Hints => new[] { ("A D", "Turn the page"), ("Esc", "Close") };
    protected override Selectable FirstFocus => next;
    public override void Back() { MenuSound.Back(); Finished?.Invoke(); }

    protected override void Build()
    {
        var block = MenuUi.Rect("Pages", Root, MenuUi.Center, 0f, 10f, 1152f, 560f);
        picture = MenuUi.Picture("Picture", block, MenuUi.TopLeft, 0f, 90f, Art.guidePictures[0], 1.25f);
        var edge = MenuUi.Paint(MenuUi.Fill("Edge", picture.transform, -4f), Art.tile); edge.fillCenter = false;
        float x = Width + 48f, width = 1152f - x;
        title = MenuUi.Label("Title", block, MenuUi.TopLeft, x, 90f, width, 48f, MenuUi.Title, MenuUi.Bright);
        MenuUi.Picture("Rule", block, MenuUi.TopLeft, x, 142f, Art.rule);
        text = MenuUi.Label("Text", block, MenuUi.TopLeft, x, 164f, width, 150f, MenuUi.Body, MenuUi.Text); text.lineSpacing = 8f;
        key = KeyHints.Create(block, MenuUi.TopLeft, x, 330f);
        for (int i = 0; i < dots.Length; i++) dots[i] = MenuUi.Picture("Page", block, MenuUi.TopLeft, x + i * 20f, 404f, Art.pipOff);
        next = MenuUi.ActionButton("Next", block, MenuUi.TopRight, 0f, 388f, 220f, "Next", () => { if (page == Pages.Length - 1) Back(); else Turn(1); }, true);
        next.navigation = new Navigation { mode = Navigation.Mode.Explicit };
        nextLabel = next.GetComponentInChildren<TextMeshProUGUI>();
        next.GetComponent<MenuFocus>().Nudged += Turn;
    }
    private void Turn(int step) => ShowPage(Mathf.Clamp(page + step, 0, Pages.Length - 1));
    public void ShowPage(int index)
    {
        page = Mathf.Clamp(index, 0, Pages.Length - 1);
        if (picture == null) return;
        picture.sprite = Art.guidePictures[page]; title.text = Pages[page].title; text.text = Pages[page].text;
        key.Show((Pages[page].key, Pages[page].action));
        for (int i = 0; i < dots.Length; i++) dots[i].sprite = i == page ? Art.pipNext : Art.pipOff;
        nextLabel.text = page == Pages.Length - 1 ? "Got it" : "Next";
    }
    protected override void Refresh() => ShowPage(page);
}
