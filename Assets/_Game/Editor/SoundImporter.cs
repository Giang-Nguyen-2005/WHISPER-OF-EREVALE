using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings of the game's sounds and the first version of the sound library.
// Batch: -executeMethod SoundImporter.Run. An existing library keeps its hand-tuned levels; only missing entries and clips are filled in.
public static class SoundImporter
{
    // A sound in the first folder wins; the second one holds the free set and fills the gaps.
    private static readonly string[] Folders = { "Assets/_Game/Audio/Eleven", "Assets/_Game/Audio/Game" };
    private const string LibraryPath = "Assets/_Game/Resources/Audio/SoundLibrary.asset";

    [MenuItem("Erevale/Audio/Import sounds")]
    public static void Run()
    {
        foreach (string path in Clips()) SetUp(path);
        Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath)); AssetDatabase.Refresh();
        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
        if (library == null) { library = ScriptableObject.CreateInstance<SoundLibrary>(); AssetDatabase.CreateAsset(library, LibraryPath); }
        foreach (GameSound id in Enum.GetValues(typeof(GameSound)))
        {
            var sound = library.Find(id);
            if (sound == null) { sound = Defaults(id); ArrayUtility.Add(ref library.sounds, sound); }
            if (sound.clips == null || sound.clips.Length == 0) sound.clips = Find(id.ToString());
        }
        AddMusic(library, MusicTrack.Menu, "MusicMenu", 0.8f, 22000f);
        AddMusic(library, MusicTrack.Battle, "MusicBattle", 0.6f, 22000f);
        AddMusic(library, MusicTrack.Boss, "MusicBoss", 0.8f, 22000f);
        EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
        Debug.Log("SOUND_LIBRARY " + library.sounds.Length + " sounds, silent: " + string.Join(", ", library.sounds.Where(s => s.clips.Length == 0).Select(s => s.id)));
    }
    private static AudioClip[] Find(string id)
    {
        foreach (string folder in Folders)
        {
            var found = Clips().Where(p => p.StartsWith(folder) && Belongs(p, id)).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
            if (found.Length > 0) return found;
        }
        return new AudioClip[0];
    }
    private static string[] Clips() => AssetDatabase.FindAssets("t:AudioClip", Folders).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
    // "Dash_1.wav" and "Dash_2.wav" belong to Dash.
    private static bool Belongs(string path, string id) => Path.GetFileNameWithoutExtension(path).Split('_')[0] == id;
    private static void AddMusic(SoundLibrary library, MusicTrack id, string file, float volume, float cutoff)
    {
        if (library.Find(id) != null) return;
        ArrayUtility.Add(ref library.music, new SoundLibrary.Music { id = id, clip = Find(file).FirstOrDefault(), volume = volume, cutoff = cutoff });
    }
    private static void SetUp(string path)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        bool music = Path.GetFileName(path).StartsWith("Music");
        var settings = importer.defaultSampleSettings;
        // Short sounds wait in memory, ready for the same frame; music is read from disk while it plays.
        settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        settings.quality = 0.7f; settings.preloadAudioData = !music;
        importer.defaultSampleSettings = settings; importer.forceToMono = !music; importer.SaveAndReimport();
    }
    private static SoundLibrary.Sound Defaults(GameSound id)
    {
        SoundLibrary.Sound Make(float volume, float cooldown = 0.05f, int voices = 2, float spread = 0.04f, float lead = 0f) =>
            new SoundLibrary.Sound { id = id, volume = volume, cooldown = cooldown, maxVoices = voices, pitchSpread = spread, lead = lead };
        switch (id)
        {
            case GameSound.ShotRicochet: case GameSound.ShotPin: case GameSound.ShotReturn: return Make(0.47f, 0.04f, 3);
            case GameSound.ShotAwakened: return Make(0.33f, 0.04f, 3);
            case GameSound.ReloadStart: return Make(0.5f, 0.1f, 1, 0.02f);
            case GameSound.ReloadEnd: return Make(0.65f, 0.1f, 1, 0f, 0.3f);
            case GameSound.Dash: return Make(0.47f, 0.1f);
            case GameSound.LanceHit: return Make(0.62f, 0.1f);
            case GameSound.PlayerHurt: return Make(0.94f, 0.1f);
            case GameSound.GuardBlock: return Make(0.69f, 0.1f);
            case GameSound.PlayerDeath: return Make(1f, 0.5f, 1, 0f);
            case GameSound.Awaken: return Make(0.75f, 0.5f, 1, 0f);
            // Dozens of these happen every second, so they stay low and few.
            case GameSound.EnemyHit: return Make(0.18f, 0.07f, 2, 0.1f);
            case GameSound.EnemyDeath: return Make(0.28f, 0.08f, 3, 0.12f);
            case GameSound.EnemyShot: return Make(0.31f, 0.12f, 2, 0.08f);
            case GameSound.SurgeWarning: case GameSound.EliteAppear: return Make(0.75f, 0.5f, 1, 0.02f);
            case GameSound.EliteWarning: return Make(0.62f, 0.2f, 1, 0f);
            case GameSound.EliteDeath: return Make(0.69f, 0.2f, 1);
            case GameSound.BossAppear: case GameSound.BossEnrage: case GameSound.BossDeath: return Make(1f, 1f, 1, 0f);
            case GameSound.BossWarning: return Make(1f, 0.25f, 1, 0f);
            case GameSound.BossAttack: return Make(0.62f, 0.15f);
            case GameSound.BossSlam: return Make(0.75f, 0.15f);
            case GameSound.FlameBurst: return Make(0.44f, 0.12f, 2, 0.08f);
            case GameSound.SolarBurst: return Make(0.69f, 0.5f, 1);
            case GameSound.FrostWind: return Make(0.31f, 0.3f, 1, 0.06f);
            case GameSound.Blizzard: return Make(0.5f, 0.5f, 1);
            case GameSound.IceShatter: return Make(0.38f, 0.12f, 2, 0.08f);
            case GameSound.Lightning: return Make(0.44f, 0.1f, 2, 0.08f);
            case GameSound.GravityOpen: return Make(0.5f, 0.5f, 1);
            case GameSound.GravityCollapse: case GameSound.SkyLance: return Make(0.62f, 0.3f, 1);
            case GameSound.EchoBurst: return Make(0.44f, 0.12f, 2, 0.06f);
            case GameSound.Pickup: return Make(0.25f, 0f, 3, 0f);
            case GameSound.LevelUp: case GameSound.CardPick: case GameSound.ChestOpen: return Make(0.7f, 0.1f, 1, 0f);
            case GameSound.Victory: case GameSound.Defeat: return Make(0.94f, 1f, 1, 0f);
            case GameSound.MenuMove: return Make(0.25f, 0.03f, 2, 0.03f);
            case GameSound.Purchase: return Make(0.62f, 0.1f, 2, 0f);
            default: return Make(0.44f, 0.03f, 2, 0f); // Confirm, back, deny
        }
    }
}
