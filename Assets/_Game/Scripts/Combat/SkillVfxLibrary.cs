using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Elemental VFX Library")]
public class SkillVfxLibrary : ScriptableObject
{
    [Serializable] public class Entry
    {
        public string name, poolTag;
        public GameObject prefab;
        public float duration, impactDelay;
        public Vector2 emitOffset;
        public float boltLength = 2.5f;
        public float range, coneAngle, radius;
        public Vector2 ellipse;
        public bool visualOnly;
    }
    public Entry[] entries;
    public Entry Get(string effect)
    {
        if (entries != null) foreach (var entry in entries) if (entry.name == effect) return entry;
        return null;
    }
}
