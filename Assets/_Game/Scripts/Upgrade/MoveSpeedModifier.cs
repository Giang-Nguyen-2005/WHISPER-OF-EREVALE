using UnityEngine;

[CreateAssetMenu(menuName = "Upgrades/Effects/Move Speed")]
public class MoveSpeedModifier : StatModifier
{
    public override void Apply(PlayerManager player, float value)
    {
        // Each card adds a percentage of base speed, not of already-buffed speed.
        player.movement.bonusSpeed += operation == StatOperation.Add
            ? value : player.movement.data.walkSpeed * (value - 1f);
    }
}
