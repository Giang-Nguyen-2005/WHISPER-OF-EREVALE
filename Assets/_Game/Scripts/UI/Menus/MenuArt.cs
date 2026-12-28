using UnityEngine;

/// <summary>Sprites of the menus. Drawn by Tools/PixelFX/make_menu_art.py, filled in by PixelArtImporter.</summary>
public class MenuArt : ScriptableObject
{
    public Sprite wordmark, lance, rule, shadeSide, shadeFoot;
    [Header("Frames")] public Sprite tile;
    public Sprite tileFocus, tileChosen;
    [Header("Marks")] public Sprite pipOn;
    public Sprite pipOff, pipNext, lockIcon, check, arrow, roadOn, roadOff;
    [Header("Pictures")] [Tooltip("In the order of the campaign")] public Sprite[] stagePictures;
    [Tooltip("In the order of PlayerProfile.Upgrade")] public Sprite[] shopIcons;
    public Sprite[] guidePictures;

    private static MenuArt cached;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => cached = null;
    public static MenuArt Load() => cached != null ? cached : cached = Resources.Load<MenuArt>("UI/MenuArt");
}
