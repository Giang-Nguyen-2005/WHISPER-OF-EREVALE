using UnityEngine;

/// <summary>Adds a fraction to every damage source of the player: 0.1 = +10% of base damage.</summary>
[CreateAssetMenu(menuName = "Upgrades/Effects/Damage Percent")]
public class DamagePercentModifier : StatModifier
{
    public override void Apply(PlayerManager player, float value) => player.combat.bonusDamagePercent += value;
}
