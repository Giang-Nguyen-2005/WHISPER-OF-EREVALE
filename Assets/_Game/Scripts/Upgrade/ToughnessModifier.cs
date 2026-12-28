using UnityEngine;

/// <summary>Raises maximum health by the card value and restores a little on top.</summary>
[CreateAssetMenu(menuName = "Upgrades/Effects/Toughness")]
public class ToughnessModifier : HealthModifier
{
    [Min(0)] public int extraHeal = 6;
    public override void Apply(PlayerManager player, float value)
    {
        base.Apply(player, value);
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.Restore(extraHeal);
    }
}
