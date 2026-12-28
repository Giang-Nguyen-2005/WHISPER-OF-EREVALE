using UnityEngine;

/// <summary>Switches the gun to another ammo kind. Only one kind is loaded at a time; the last card taken wins.</summary>
[CreateAssetMenu(menuName = "Upgrades/Effects/Ammo")]
public class AmmoModifier : StatModifier
{
    public AmmoLoadout.AmmoKind kind;
    public override void Apply(PlayerManager player, float value)
    {
        if (player.combat.gunWeapon is GunWeapon gun) gun.SwitchAmmo(kind);
    }
}
