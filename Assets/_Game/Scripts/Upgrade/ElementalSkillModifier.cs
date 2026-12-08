using UnityEngine;

[CreateAssetMenu(menuName = "Upgrades/Effects/Elemental Skill")]
public class ElementalSkillModifier : StatModifier
{
    public enum Skill { SnowSpirit, Gravity, Spear }
    public Skill skill;
    public override void Apply(PlayerManager player, float value)
    {
        var skills = player.GetComponent<ElementalSkills>();
        if (skills != null) skills.SetLevel(skill, Mathf.RoundToInt(value));
    }
}
