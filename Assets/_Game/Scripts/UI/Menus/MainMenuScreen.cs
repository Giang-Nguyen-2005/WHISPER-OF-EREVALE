using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Wordmark and a frameless list over the living camp.</summary>
public class MainMenuScreen : MenuScreen
{
    private readonly List<(string text, Action action)> entries = new List<(string, Action)>();
    private readonly List<Selectable> items = new List<Selectable>();
    private TextMeshProUGUI language;
    public Action Escaped;

    /// <summary>The first entry is the main action. Call before the screen opens for the first time.</summary>
    public MainMenuScreen With(string text, Action action)
    {
#if UNITY_WEBGL
        if (text == "Quit") return this; // A web page is closed by its tab.
#endif
        entries.Add((text, action)); return this;
    }

    public override bool ShowsWallet => true;
    public override (string, string)[] Hints => new[] { ("W S", "Choose"), ("Enter", "Select") };
    protected override Selectable FirstFocus => items[0];
    public override void Back() => Escaped?.Invoke();

    protected override void Build()
    {
        MenuUi.Picture("Wordmark", Root, MenuUi.TopLeft, MenuUi.Margin - 8f, 56f, Art.wordmark);
        float y = 244f;
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            items.Add(MenuUi.ListItem(entry.text, Root, MenuUi.Margin + 16f, y, 300f, entry.text, () => entry.action(), i == 0));
            y += i == 0 ? 60f : 48f;
        }
        var toggle = MenuUi.Rect("Language", Root, MenuUi.TopRight, 40f, 80f, 150f, 32f);
        var button = toggle.gameObject.AddComponent<Button>(); MenuUi.Clickable(button, toggle);
        language = MenuUi.Label("Label", toggle, MenuUi.Left, 0f, 0f, 150f, 32f, MenuUi.Caption, MenuUi.Text, "", TextAlignmentOptions.Left);
        toggle.gameObject.AddComponent<MenuFocus>().Lance(language, MenuUi.Text);
        button.onClick.AddListener(() => { if (!GameLocalization.Toggle(out string error)) Host.Notify(error); Refresh(); });
        MenuUi.Column(items.ToArray());
        foreach (var item in items) MenuUi.Link(item, right: button);
        MenuUi.Link(button, left: items[0], down: items[0]);
    }
    // Written the same in both languages, so nobody gets stuck in a language they cannot read.
    protected override void Refresh() => language.text = GameLocalization.IsVietnamese ? "<color=#97F2F5>VI</color> / EN" : "VI / <color=#97F2F5>EN</color>";
}
