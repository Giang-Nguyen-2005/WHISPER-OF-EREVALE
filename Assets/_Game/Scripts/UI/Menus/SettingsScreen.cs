using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Four short pages: sound, display, controls and game. Every value shows its state and changes with left and right.</summary>
public class SettingsScreen : MenuScreen
{
    private const float LabelWidth = 250f, ValueX = 270f, RowStep = 56f, FirstRow = 196f;
    private static readonly string[] Tabs = { "Sound", "Display", "Controls", "Game" };
    private readonly RectTransform[] pages = new RectTransform[Tabs.Length];
    private readonly List<Selectable>[] rows = { new List<Selectable>(), new List<Selectable>(), new List<Selectable>(), new List<Selectable>() };
    private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[Tabs.Length];
    private readonly Image[] tabMarks = new Image[Tabs.Length];
    private readonly List<Action> refreshers = new List<Action>();
    public readonly SettingsDraft Draft = new SettingsDraft();
    private int tab;

    public override MenuShade Shade => MenuShade.LeftWide;
    public override (string, string)[] Hints => new[] { ("Q E", "Section"), ("A D", "Change"), ("Esc", "Back") };
    protected override Selectable FirstFocus => rows[tab][0];

    protected override void Build()
    {
        Draft.Failed += Host.Notify;
        MenuUi.Header(Root, MenuUi.Margin, "Settings");
        float x = MenuUi.Margin;
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i;
            var rect = MenuUi.Rect(Tabs[i], Root, MenuUi.TopLeft, x, 120f, 140f, 40f);
            var button = rect.gameObject.AddComponent<Button>(); MenuUi.Clickable(button, rect);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { MenuSound.Confirm(); ShowTab(index); });
            tabLabels[i] = MenuUi.Label("Label", rect, MenuUi.Left, 0f, 0f, 140f, 40f, MenuUi.Body, MenuUi.Muted, Tabs[i], TextAlignmentOptions.Left);
            tabMarks[i] = MenuUi.Paint(MenuUi.Rect("Mark", rect, MenuUi.BottomLeft, 0f, 0f, 48f, 8f / 3f), null, MenuUi.Echo);
            pages[i] = MenuUi.Fill(Tabs[i] + " page", Root); x += 148f;
        }
        SliderRow(0, "Master", () => Draft.Master, v => Draft.SetVolumes(v, Draft.Music, Draft.Effects));
        SliderRow(0, "Music", () => Draft.Music, v => Draft.SetVolumes(Draft.Master, v, Draft.Effects));
        SliderRow(0, "Effects", () => Draft.Effects, v => Draft.SetVolumes(Draft.Master, Draft.Music, v));
        ToggleRow(1, "Fullscreen", () => Draft.Fullscreen, () => { Draft.SetFullscreen(!Draft.Fullscreen); return null; });
        Note(1, 1, "In a window the game runs at 1280 x 720.");
        ChoiceRow(2, "Aiming", () => PlayerProfile.SimpleControls ? "Automatic" : "Mouse", () => PlayerProfile.ToggleSimpleControls(out string error) ? null : error);
        Note(2, 1, "Automatic: the weapon finds and shoots the nearest enemy.\nMouse: aim yourself, hold left click to fire, F to reload.");
        KeyList(2);
        // Each language is named in itself.
        ChoiceRow(3, "Language", () => GameLocalization.IsVietnamese ? "Tiếng Việt" : "English", () => GameLocalization.Toggle(out string error) ? null : error);
        ToggleRow(3, "Damage numbers", () => PlayerProfile.ShowDamageNumbers, () => PlayerProfile.ToggleDamageNumbers(out string error) ? null : error);
        ActionRow(3, "Replay the tutorial", () =>
        {
            if (!PlayerProfile.ResetTutorial(out string error)) return error;
            CombatOnboardingHUD.ResetProgress(); return "The tips will show again in your next run.";
        });
        for (int i = 0; i < rows.Length; i++) MenuUi.Column(rows[i].ToArray());
    }

    private RectTransform Row(int page, string text, out MenuFocus focus)
    {
        var rect = MenuUi.Rect(text, pages[page], MenuUi.TopLeft, MenuUi.Margin + 16f, FirstRow + rows[page].Count * RowStep, 620f, 44f);
        var label = MenuUi.Label("Label", rect, MenuUi.Left, 0f, 0f, LabelWidth, 44f, MenuUi.Body, MenuUi.Text, text, TextAlignmentOptions.Left);
        focus = rect.gameObject.AddComponent<MenuFocus>(); focus.Lance(label, MenuUi.Text);
        return rect;
    }
    private void SliderRow(int page, string text, Func<float> read, Action<float> write)
    {
        var rect = Row(page, text, out _); var kit = GothicUIKit.Load();
        var slider = rect.gameObject.AddComponent<Slider>(); MenuUi.Clickable(slider, rect);
        var bar = MenuUi.Paint(MenuUi.Rect("Bar", rect, MenuUi.Left, ValueX, 0f, 260f, 24f), kit.barFrame); bar.raycastTarget = true;
        var area = MenuUi.Fill("Area", bar.transform, 4f);
        var fill = MenuUi.Paint(MenuUi.Fill("Fill", area), kit.barFill, MenuUi.Echo);
        var handle = MenuUi.Paint(MenuUi.Rect("Handle", area, MenuUi.Center, 0f, 0f, 16f, 16f), kit.keycap); handle.raycastTarget = true;
        var value = MenuUi.Label("Value", rect, MenuUi.Left, ValueX + 280f, 0f, 80f, 44f, MenuUi.Body, MenuUi.Text, "", TextAlignmentOptions.Left);
        slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.minValue = 0f; slider.maxValue = 1f;
        handle.rectTransform.sizeDelta = new Vector2(16f, 12f);
        void Show() => value.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        slider.onValueChanged.AddListener(v => { write(v); Show(); });
        refreshers.Add(() => { slider.SetValueWithoutNotify(read()); Show(); });
        rows[page].Add(slider);
    }
    /// <summary>Changes on Enter, on click, and with left or right. The action returns an error to show, or null.</summary>
    private void ChoiceRow(int page, string text, Func<string> read, Func<string> change)
    {
        var rect = Row(page, text, out var focus);
        var target = rect.gameObject.AddComponent<Selectable>(); MenuUi.Clickable(target, rect);
        var left = MenuUi.Picture("Less", rect, MenuUi.Left, ValueX, 0f, Art.arrow); left.rectTransform.pivot = MenuUi.Center; left.rectTransform.anchoredPosition = new Vector2(ValueX + 6f, 0f); left.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        var value = MenuUi.Label("Value", rect, MenuUi.Left, ValueX + 24f, 0f, 170f, 44f, MenuUi.Body, MenuUi.Bright, "", TextAlignmentOptions.Center);
        MenuUi.Picture("More", rect, MenuUi.Left, ValueX + 206f, 0f, Art.arrow);
        void Change() { Draft.Flush(); string error = change(); if (error != null) Host.Notify(error); RefreshRows(); }
        focus.Clicked += () => { MenuSound.Confirm(); Change(); }; focus.Submitted += () => { MenuSound.Confirm(); Change(); }; focus.Nudged += _ => Change();
        refreshers.Add(() => value.text = read());
        rows[page].Add(target);
    }
    private void ToggleRow(int page, string text, Func<bool> read, Func<string> change)
    {
        var rect = Row(page, text, out var focus); var kit = GothicUIKit.Load();
        var target = rect.gameObject.AddComponent<Selectable>(); MenuUi.Clickable(target, rect);
        var track = MenuUi.Paint(MenuUi.Rect("Track", rect, MenuUi.Left, ValueX, 0f, 64f, 24f), kit.barFrame);
        var fill = MenuUi.Paint(MenuUi.Fill("Fill", track.transform, 4f), kit.barFill, MenuUi.Echo);
        var knob = MenuUi.Paint(MenuUi.Rect("Knob", track.transform, MenuUi.Left, 2f, 0f, 28f, 28f), kit.keycap).rectTransform;
        var value = MenuUi.Label("Value", rect, MenuUi.Left, ValueX + 80f, 0f, 120f, 44f, MenuUi.Body, MenuUi.Bright, "", TextAlignmentOptions.Left);
        void Change() { string error = change(); if (error != null) Host.Notify(error); RefreshRows(); }
        focus.Clicked += () => { MenuSound.Confirm(); Change(); }; focus.Submitted += () => { MenuSound.Confirm(); Change(); }; focus.Nudged += side => { if (side > 0 != read()) Change(); };
        refreshers.Add(() =>
        {
            bool on = read(); value.text = on ? "On" : "Off"; value.color = on ? MenuUi.Bright : MenuUi.Muted;
            fill.enabled = on; knob.anchoredPosition = new Vector2(on ? 34f : 2f, 0f);
        });
        rows[page].Add(target);
    }
    private void ActionRow(int page, string text, Func<string> run)
    {
        var rect = Row(page, text, out var focus);
        var button = rect.gameObject.AddComponent<Button>(); MenuUi.Clickable(button, rect);
        button.onClick.AddListener(() => Host.Notify(run()));
        rows[page].Add(button);
    }
    private void Note(int page, int row, string text) =>
        MenuUi.Label("Note", pages[page], MenuUi.TopLeft, MenuUi.Margin + 16f, FirstRow + row * RowStep + 4f, 620f, 60f, MenuUi.Caption, MenuUi.Muted, text);
    private void KeyList(int page)
    {
        var keys = new[] { ("W A S D", "Move"), ("Space", "Dash lance"), ("R", "Awakening, with full mana"), ("H", "Guide"), ("Esc", "Pause") };
        for (int i = 0; i < keys.Length; i++) KeyHints.Create(pages[page], MenuUi.TopLeft, MenuUi.Margin + 16f, 330f + i * 44f).Show(keys[i]);
    }

    public void ShowTab(int index)
    {
        tab = (index + Tabs.Length) % Tabs.Length;
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].gameObject.SetActive(i == tab); tabMarks[i].enabled = i == tab;
            tabLabels[i].color = i == tab ? MenuUi.Bright : MenuUi.Muted;
        }
        if (Host.Current == this) { MenuSound.Hush(); Host.Focus(rows[tab][0].gameObject); }
    }
    protected override void Refresh() { Draft.Load(); RefreshRows(); ShowTab(tab); }
    private void RefreshRows() { foreach (var refresh in refreshers) refresh(); }
    protected override void Closed() => Draft.Flush();
    private void Update()
    {
        Draft.Tick();
        if (Host.Current != this) return;
        if (Input.GetKeyDown(KeyCode.Q)) { MenuSound.Move(); ShowTab(tab - 1); } else if (Input.GetKeyDown(KeyCode.E)) { MenuSound.Move(); ShowTab(tab + 1); }
    }
    private void OnApplicationQuit() => Draft.Flush();
}
