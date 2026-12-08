using System;
using UnityEngine;

[CreateAssetMenu(menuName = "UI/Erevale Camp Art Library")]
public class CampArtLibrary : ScriptableObject
{
    [Serializable] public class Clip
    {
        public string id;
        public Sprite[] frames;
        public float fps;
        public bool loop;
        public float Duration => frames.Length / Mathf.Max(1f, fps);
    }
    public Clip[] clips;
    public Clip Get(string id) => Array.Find(clips, clip => clip.id == id);
}
