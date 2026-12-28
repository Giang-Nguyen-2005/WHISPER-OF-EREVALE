using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Asks before something is lost. The safe answer has the focus.</summary>
public class ConfirmScreen : MenuScreen
{
    private TextMeshProUGUI title, body, yesLabel;
    private Button yes, no;
    private (string title, string body, string yes, Action action) question;
    public void Ask(string titleText, string bodyText, string yesText, Action action) => question = (titleText, bodyText, yesText, action);
    public override MenuShade Shade => MenuShade.Full;
    public override (string, string)[] Hints => new[] { ("A D", "Choose"), ("Enter", "Select"), ("Esc", "Back") };
    protected override Selectable FirstFocus => no;
    protected override void Build()
    {
        var panel = MenuUi.Rect("Question", Root, MenuUi.Center, 0f, 0f, 560f, 232f);
        MenuUi.Paint(panel, Art.tileChosen);
        title = MenuUi.Label("Title", panel, MenuUi.TopLeft, 32f, 24f, 496f, 40f, MenuUi.Heading, MenuUi.Bright);
        body = MenuUi.Label("Body", panel, MenuUi.TopLeft, 32f, 72f, 496f, 64f, MenuUi.Body, MenuUi.Text);
        no = MenuUi.ActionButton("No", panel, MenuUi.BottomLeft, 32f, 28f, 236f, "Stay", Back, true);
        yes = MenuUi.ActionButton("Yes", panel, MenuUi.BottomRight, 32f, 28f, 236f, "", () => question.action(), false);
        yesLabel = yes.GetComponentInChildren<TextMeshProUGUI>();
        MenuUi.Row(no, yes);
    }
    protected override void Refresh() { title.text = question.title; body.text = question.body; yesLabel.text = question.yes; }
}
