using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Choices on the left, the build on the right, the frozen fight between them.</summary>
public class PauseScreen : MenuScreen
{
    private readonly List<(string text, Action action)> entries = new List<(string, Action)>();
    private readonly List<Selectable> items = new List<Selectable>();
    private RectTransform build;
    private TextMeshProUGUI health, time, level;
    private Func<RunSummary> read;
    public Action Resume;

    public PauseScreen With(Func<RunSummary> summary) { read = summary; return this; }
    public PauseScreen With(string text, Action action) { entries.Add((text, action)); return this; }
    public override MenuShade Shade => MenuShade.BothSides;
    public override (string, string)[] Hints => new[] { ("Enter", "Select"), ("Esc", "Resume") };
    protected override Selectable FirstFocus => items[0];
    public override void Back() => Resume?.Invoke();

    protected override void Build()
    {
        MenuUi.Header(Root, MenuUi.Margin, "Paused");
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            items.Add(MenuUi.ListItem(entry.text, Root, MenuUi.Margin + 16f, i == 0 ? 136f : 148f + i * 48f, 300f, entry.text, () => entry.action(), i == 0));
        }
        MenuUi.Column(items.ToArray());
        MenuUi.Label("Note", Root, MenuUi.BottomLeft, MenuUi.Margin, 80f, 300f, 48f, MenuUi.Caption, MenuUi.Muted, "Unfinished runs do not grant gold.", TextAlignmentOptions.BottomLeft);
        var side = MenuUi.Rect("This run", Root, MenuUi.TopRight, MenuUi.Margin, 0f, 320f, 680f);
        MenuUi.Label("Heading", side, MenuUi.TopLeft, 0f, 40f, 320f, 40f, MenuUi.Heading, MenuUi.Text, "This run", TextAlignmentOptions.Left);
        TextMeshProUGUI Fact(string name, float x) { MenuUi.Label(name, side, MenuUi.TopLeft, x, 96f, 100f, 24f, MenuUi.Caption, MenuUi.Muted, name); return MenuUi.Label("Value", side, MenuUi.TopLeft, x, 118f, 120f, 32f, MenuUi.Body, MenuUi.Bright); }
        health = Fact("HP", 0f); time = Fact("Time", 120f); level = Fact("Level", 230f);
        build = MenuUi.Rect("Build", side, MenuUi.TopLeft, 0f, 172f, 320f, 440f);
    }
    protected override void Refresh()
    {
        var run = read();
        health.text = run.health + "/" + run.maxHealth; time.text = run.Time; level.text = run.level.ToString();
        SkillRow.Fill(build, run.build, false);
    }
}

/// <summary>Owned skills: a list with names and level pips, or only icons for a narrow strip.</summary>
public static class SkillRow
{
    public static void Fill(RectTransform root, List<RunSummary.Skill> skills, bool compact)
    {
        foreach (Transform child in root) { child.gameObject.SetActive(false); UnityEngine.Object.Destroy(child.gameObject); }
        var art = MenuArt.Load();
        if (skills.Count == 0) MenuUi.Label("Empty", root, MenuUi.TopLeft, 0f, 0f, 320f, 48f, MenuUi.Caption, MenuUi.Muted, "No skills yet.");
        for (int i = 0; i < skills.Count; i++)
        {
            var skill = skills[i]; int size = compact ? 56 : 48;
            var row = MenuUi.Rect(skill.name, root, MenuUi.TopLeft, compact ? i * 76f : 0f, compact ? 0f : i * 56f, compact ? 64f : 320f, size);
            var icon = MenuUi.Picture("Icon", row, MenuUi.TopLeft, compact ? 8f : 0f, 0f, skill.icon); icon.preserveAspect = true; icon.rectTransform.sizeDelta = Vector2.one * 32f * GothicUIKit.UnitsPerPixel;
            float x = compact ? 32f - skill.max * 6f : 58f, y = compact ? 48f : 30f, step = compact ? 12f : 15f;
            if (!compact) MenuUi.Label("Name", row, MenuUi.TopLeft, 58f, 2f, 262f, 24f, MenuUi.Caption, MenuUi.Text, skill.name, TextAlignmentOptions.Left);
            for (int p = 0; p < skill.max; p++) MenuUi.Picture("Pip", row, MenuUi.TopLeft, x + p * step, y, p < skill.level ? art.pipOn : art.pipOff);
        }
    }
}
