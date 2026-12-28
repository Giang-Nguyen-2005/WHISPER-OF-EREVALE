using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreditsScreen : MenuScreen
{
    private Button back;
    public override MenuShade Shade => MenuShade.LeftWide;
    public override (string, string)[] Hints => new[] { ("Esc", "Back") };
    protected override Selectable FirstFocus => back;
    protected override void Build()
    {
        MenuUi.Header(Root, MenuUi.Margin, "Credits");
        MenuUi.Label("Text", Root, MenuUi.TopLeft, MenuUi.Margin, 128f, 620f, 400f, MenuUi.Body, MenuUi.Text, Host.Theme.credits).lineSpacing = 8f;
        back = MenuUi.ListItem("Back", Root, MenuUi.Margin + 16f, 560f, 240f, "Back", Back);
        back.navigation = new Navigation { mode = Navigation.Mode.None };
    }
}
