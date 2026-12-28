using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Verdict, three numbers, the build that did it, and one gold way forward.</summary>
public class ResultsScreen : MenuScreen
{
    private const float CountSeconds = 0.9f;
    private Func<RunSummary> read;
    private Action next, again, camp, retry, merchant;
    private RunSummary run;
    private TextMeshProUGUI verdict, verdictNote, time, kills, gold, status;
    private RectTransform build, details;
    private Button mainButton, againButton, campButton, retryButton, merchantButton;
    private TextMeshProUGUI mainLabel;
    private float openedAt;
    private Image boss;

    public ResultsScreen With(Func<RunSummary> summary, Action onNext, Action onAgain, Action onCamp, Action onRetry, Action onMerchant = null)
    { read = summary; next = onNext; again = onAgain; camp = onCamp; retry = onRetry; merchant = onMerchant; return this; }
    public override MenuShade Shade => MenuShade.Full;
    public override (string, string)[] Hints => new[] { ("A D", "Choose"), ("Enter", "Select") };
    protected override Selectable FirstFocus => run != null && !run.saved ? retryButton : mainButton;
    public override void Back() { } // the run is over; leaving is a choice, not a key press

    protected override void Build()
    {
        var block = MenuUi.Rect("Results", Root, MenuUi.Center, 0f, 12f, 1152f, 600f);
        boss = MenuUi.Picture("Boss", block, MenuUi.TopRight, 0f, 96f, Art.lockIcon);
        verdict = MenuUi.Label("Verdict", block, MenuUi.TopLeft, 0f, 0f, 1000f, 88f, 80f, MenuUi.Gold, "", TextAlignmentOptions.Left);
        verdictNote = MenuUi.Label("Note", block, MenuUi.TopLeft, 0f, 90f, 900f, 32f, MenuUi.Body, MenuUi.Text);
        MenuUi.Picture("Rule", block, MenuUi.TopLeft, 0f, 132f, Art.rule);
        TextMeshProUGUI Number(string caption, float x, Color color)
        {
            MenuUi.Label(caption, block, MenuUi.TopLeft, x, 156f, 300f, 24f, MenuUi.Caption, MenuUi.Muted, caption);
            return MenuUi.Label("Value", block, MenuUi.TopLeft, x, 180f, 300f, 56f, 48f, color, "", TextAlignmentOptions.Left);
        }
        time = Number("Time", 0f, MenuUi.Bright); kills = Number("Enemies", 260f, MenuUi.Bright); gold = Number("Gold earned", 520f, MenuUi.Gold);
        MenuUi.Label("Build caption", block, MenuUi.TopLeft, 0f, 264f, 500f, 24f, MenuUi.Caption, MenuUi.Muted, "Skills used");
        build = MenuUi.Rect("Build", block, MenuUi.TopLeft, 0f, 294f, 1152f, 72f);
        details = MenuUi.Rect("Details", block, MenuUi.TopLeft, 0f, 392f, 1152f, 56f);
        status = MenuUi.Label("Save status", block, MenuUi.TopLeft, 0f, 470f, 760f, 24f, MenuUi.Caption, MenuUi.Bad);
        mainButton = MenuUi.ActionButton("Main", block, MenuUi.TopLeft, 0f, 508f, 300f, "", () => { if (run.hasNext) next(); else again(); }, true);
        mainLabel = mainButton.GetComponentInChildren<TextMeshProUGUI>();
        againButton = MenuUi.ActionButton("Again", block, MenuUi.TopLeft, 320f, 508f, 240f, "Play again", () => again(), false);
        campButton = MenuUi.ActionButton("Camp", block, MenuUi.TopLeft, 580f, 508f, 240f, "Back to camp", () => camp(), false);
        retryButton = MenuUi.ActionButton("Retry", block, MenuUi.TopLeft, 840f, 508f, 240f, "Save again", () => retry(), false);
        merchantButton = MenuUi.ActionButton("Merchant", block, MenuUi.TopLeft, 840f, 508f, 240f, "Merchant", () => merchant?.Invoke(), false);
    }
    protected override void Refresh()
    {
        run = read(); openedAt = Time.unscaledTime;
        verdict.text = run.won ? "Victory" : "Defeated"; verdict.color = run.won ? MenuUi.Gold : MenuUi.Bad;
        // Beaten in full colour, still a shadow after a defeat: the same picture as in the stage list.
        boss.enabled = run.boss != null; boss.sprite = run.boss; boss.color = run.won ? Color.white : new Color(0.03f, 0.04f, 0.06f);
        if (run.boss != null) boss.rectTransform.sizeDelta = run.boss.rect.size * GothicUIKit.UnitsPerPixel * 2f;
        time.text = run.Time; kills.text = run.kills.ToString();
        SkillRow.Fill(build, run.build, true);
        foreach (Transform child in details) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        for (int i = 0; i < run.details.Count; i++)
        {
            MenuUi.Label(run.details[i].label, details, MenuUi.TopLeft, i * 180f, 0f, 172f, 20f, MenuUi.Caption, MenuUi.Muted, run.details[i].label);
            MenuUi.Label("Value", details, MenuUi.TopLeft, i * 180f, 22f, 172f, 24f, MenuUi.Caption, MenuUi.Text, run.details[i].value);
        }
        mainLabel.text = run.hasNext ? "Next stage" : "Play again"; againButton.gameObject.SetActive(run.hasNext);
        campButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(run.hasNext ? 580f : 320f, -508f);
        ShowSave(run.saved, run.saveError, run.gold);
    }
    public void ShowSave(bool saved, string error, int awarded)
    {
        bool justSaved = saved && !run.saved;
        run.saved = saved;
        run.saveError = error;
        run.gold = awarded;
        verdictNote.text = !saved ? "Save the reward before leaving." :
            !run.won ? "The gold you earned is yours. Spend it at camp and come back stronger." :
            merchant != null && !run.hasNext ? "Campaign complete. All four bosses have fallen." :
            run.hasNext ? "Next stage unlocked. Continue or upgrade at camp." : "The boss has fallen. The road goes on.";
        status.text = saved ? "" : string.IsNullOrEmpty(error) ? "The reward is not saved yet." : error;
        var slot = new Vector2(run.hasNext ? 840f : 580f, -508f);
        retryButton.GetComponent<RectTransform>().anchoredPosition = slot;
        merchantButton.GetComponent<RectTransform>().anchoredPosition = slot;
        merchantButton.gameObject.SetActive(saved && merchant != null);
        retryButton.gameObject.SetActive(!saved);
        var row = new System.Collections.Generic.List<Selectable> { mainButton };
        if (run.hasNext) row.Add(againButton);
        row.Add(campButton);
        if (!saved) row.Add(retryButton);
        else if (merchant != null) row.Add(merchantButton);
        MenuUi.Row(row.ToArray());
        if (justSaved)
        {
            openedAt = Time.unscaledTime - CountSeconds;
            Host.Focus(mainButton.gameObject);
            Host.Notify("Reward saved");
        }
    }
    private void Update()
    {
        if (run == null) return;
        if (!run.saved) { if (gold.text != "--") gold.text = "--"; return; }
        float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / CountSeconds);
        string text = "+" + Mathf.RoundToInt(run.gold * (1f - Mathf.Pow(1f - t, 3f)));
        if (gold.text != text) gold.text = text;
    }
}
