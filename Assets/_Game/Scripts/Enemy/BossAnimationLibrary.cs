using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Boss Animation Library")]
public class BossAnimationLibrary : ScriptableObject
{
    [Serializable] public class Facing
    {
        public Sprite[] core, enraged, phase2;
    }
    [Serializable] public class Clip
    {
        public string name;
        public float fps;
        public int frameCount, impactFrame;
        public bool loop;
        // South, North, East, West: keep anatomical handedness, never mirror.
        public Facing[] directions;
        public float Duration => frameCount / Mathf.Max(1f, fps);
        public float ImpactTime => impactFrame / Mathf.Max(1f, fps);
    }
    public Clip[] clips;
    public Clip Get(string name)
    {
        if (clips != null) foreach (var clip in clips) if (clip.name == name) return clip;
        return null;
    }
}
