using System;
using UnityEngine;

/// <summary>Every moment that can make a sound. Saved as a number in the library asset: only add at the end.</summary>
public enum GameSound
{
    ShotRicochet, ShotPin, ShotReturn, ShotAwakened, ReloadStart, ReloadEnd,
    Dash, LanceHit, PlayerHurt, GuardBlock, PlayerDeath, Awaken,
    EnemyHit, EnemyDeath, EnemyShot, SurgeWarning, EliteAppear, EliteWarning, EliteDeath,
    BossAppear, BossWarning, BossAttack, BossSlam, BossEnrage, BossDeath,
    FlameBurst, SolarBurst, FrostWind, Blizzard, IceShatter, Lightning, GravityOpen, GravityCollapse, SkyLance, EchoBurst,
    Pickup, LevelUp, CardPick, ChestOpen, Victory, Defeat,
    MenuMove, MenuConfirm, MenuBack, MenuDeny, Purchase
}

public enum MusicTrack { Menu, Battle, Boss }

/// <summary>Which clips belong to which moment, and how loud and how often they may play. Edit it in Resources/Audio/SoundLibrary.</summary>
public class SoundLibrary : ScriptableObject
{
    [Serializable] public class Sound
    {
        public GameSound id;
        [Tooltip("One is picked at random. Leave it empty and the moment stays silent.")] public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("Random change of pitch, so a repeated sound does not feel like a machine.")] [Range(0f, 0.3f)] public float pitchSpread = 0.04f;
        [Tooltip("Seconds before it may start again. This also stops ten copies in one frame.")] public float cooldown = 0.05f;
        [Tooltip("Copies that may sound at the same time.")] public int maxVoices = 2;
        [Tooltip("Seconds from the start of the clip to its key moment, for sounds that must end on time (the slide of the reload).")] public float lead;
    }
    [Serializable] public class Music
    {
        public MusicTrack id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("Lower is duller. 22000 leaves the track as it is.")] public float cutoff = 22000f;
    }
    public Sound[] sounds = new Sound[0];
    public Music[] music = new Music[0];

    public Sound Find(GameSound id) { foreach (var sound in sounds) if (sound.id == id) return sound; return null; }
    public Music Find(MusicTrack id) { foreach (var track in music) if (track.id == id) return track; return null; }
}
