using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName = "UI/Erevale Front End Theme")]
public class FrontEndTheme : ScriptableObject
{
    public Sprite panel, button, ornament, coin, vitalityIcon, gemIcon, manaIcon;
    public Sprite[] spiritFrames, purchaseFrames;
    public TMP_FontAsset font;
    [TextArea(6, 14)] public string credits;
}
