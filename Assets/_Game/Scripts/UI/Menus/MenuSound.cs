using UnityEngine;

/// <summary>Quiet interface sounds at the effects volume.</summary>
public static class MenuSound
{
    private static float quietUntil;

    /// <summary>Opening a screen focuses its first item; that should not click.</summary>
    public static void Hush() => quietUntil = Time.unscaledTime + 0.1f;
    public static void Move() { if (Time.unscaledTime >= quietUntil) AudioManager.Play(GameSound.MenuMove); }
    public static void Confirm() => AudioManager.Play(GameSound.MenuConfirm);
    public static void Back() => AudioManager.Play(GameSound.MenuBack);
    public static void Deny() => AudioManager.Play(GameSound.MenuDeny);
}
