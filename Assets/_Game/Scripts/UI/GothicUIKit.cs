using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "GothicUIKit", menuName = "Erevale/Gothic UI Kit")]
public class GothicUIKit : ScriptableObject
{
    public Sprite panel;
    public Sprite pill;
    public Sprite buttonIdle;
    public Sprite buttonPrimary;
    public Sprite keycap;
    public Sprite divider;
    public Sprite titleCrest;
    public Sprite[] spiritFrames;
    [Header("Pixel HUD (Tools/PixelFX/make_pixel_ui.py)")]
    public Sprite buttonHover;
    public Sprite buttonPressed, buttonDisabled, primaryHover, primaryPressed;
    public Sprite barFrame, barFill, slot, slotGlow;
    public Sprite dashIcon, awakenIcon;
    [Tooltip("In the order of AmmoLoadout.AmmoKind")] public Sprite[] ammoIcons;
    /// <summary>One art pixel on a 1280x720 canvas: two screen pixels at 1080p.</summary>
    public const float UnitsPerPixel = 4f / 3f;

    private static GothicUIKit cached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => cached = null;

    /// <summary>Same four states for every button in the game.</summary>
    public static void Style(Button button, bool primary)
    {
        var kit = Load();
        if (kit == null || kit.buttonHover == null || !(button.targetGraphic is Image image)) return;
        image.sprite = primary ? kit.buttonPrimary : kit.buttonIdle; image.type = Image.Type.Sliced;
        button.transition = Selectable.Transition.SpriteSwap;
        // A button made while its window is still opening had begun to fade to the disabled tint.
        image.CrossFadeColor(Color.white, 0f, true, true);
        button.spriteState = new SpriteState
        {
            highlightedSprite = primary ? kit.primaryHover : kit.buttonHover, selectedSprite = primary ? kit.primaryHover : kit.buttonHover,
            pressedSprite = primary ? kit.primaryPressed : kit.buttonPressed, disabledSprite = kit.buttonDisabled,
        };
    }

    public static GothicUIKit Load()
    {
        if (cached == null) cached = Resources.Load<GothicUIKit>("UI/GothicUIKit");
        return cached;
    }
}
