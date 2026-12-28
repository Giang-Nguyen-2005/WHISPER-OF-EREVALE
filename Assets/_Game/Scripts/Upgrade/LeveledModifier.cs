using UnityEngine;

/// <summary>One skill whose levels each do something different. The card value is the level that was reached.</summary>
[CreateAssetMenu(menuName = "Upgrades/Effects/Leveled")]
public class LeveledModifier : StatModifier
{
    public StatModifier[] levels;
    public override void Apply(PlayerManager player, float value)
    {
        int index = Mathf.RoundToInt(value) - 1;
        if (levels != null && index >= 0 && index < levels.Length && levels[index] != null) levels[index].Apply(player, value);
    }
}
