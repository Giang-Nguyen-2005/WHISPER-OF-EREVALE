using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Local progression. Commit to disk before publishing wallet/rank changes.
public static class PlayerProfile
{
    public enum Upgrade { Vitality, GemReach, StartingMana, Damage, ReloadSpeed, Quickstep }
    [Serializable] public class Receipt { public string runId; public int coins; }
    [Serializable] public class Data
    {
        public int version = 1, coins, vitality, gemReach, startingMana;
        public int damage, reloadSpeed, quickstep, unlockedStage;
        public List<string> clearedStages = new List<string>();
        public float masterVolume = 1f, musicVolume = 0.6f, sfxVolume = 0.8f;
        public bool fullscreen;
        public bool tutorialDone;
        public List<string> seenTips = new List<string>();
        // False (also for saves written before this field existed) means auto-aim and auto-fire.
        public bool manualAim;
        // False (also for older saves) means damage numbers are shown.
        public bool hideDamageNumbers;
        public string language = "vi";
        public List<Receipt> rewards = new List<Receipt>();
    }
    private static Data current;
    private static bool recoveredFromBackup;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        current = null; LoadNotice = null; Changed = null;
        recoveredFromBackup = false;
        DryRun = false; SimpleControlsOverride = null;
    }
    public static Data Current => current ?? (current = Load());
    public static string SavePath => Path.Combine(Application.persistentDataPath, "profile-v1.json");
    public static string LoadNotice { get; private set; }
    public static string ConsumeLoadNotice()
    {
        string notice = LoadNotice;
        LoadNotice = null;
        return notice;
    }
    public static event Action Changed;
    public const int MaxRank = 3;
    public static int Rank(Upgrade upgrade)
    {
        switch (upgrade)
        {
            case Upgrade.Vitality: return Current.vitality;
            case Upgrade.GemReach: return Current.gemReach;
            case Upgrade.StartingMana: return Current.startingMana;
            case Upgrade.Damage: return Current.damage;
            case Upgrade.ReloadSpeed: return Current.reloadSpeed;
            case Upgrade.Quickstep: return Current.quickstep;
            default: return 0;
        }
    }
    public static int Price(Upgrade upgrade)
    {
        int rank = Rank(upgrade);
        if (rank >= MaxRank) return 0;
        int[] costs = upgrade == Upgrade.Vitality ? new[] { 20, 45, 80 } : upgrade == Upgrade.GemReach ? new[] { 15, 35, 65 } :
            upgrade == Upgrade.StartingMana ? new[] { 25, 50, 90 } : upgrade == Upgrade.Damage ? new[] { 30, 65, 110 } :
            upgrade == Upgrade.ReloadSpeed ? new[] { 25, 55, 95 } : new[] { 30, 60, 100 };
        return costs[rank];
    }
    private static Data Copy() => JsonUtility.FromJson<Data>(JsonUtility.ToJson(Current));
    private static void Normalize(Data data)
    {
        data.coins = Mathf.Clamp(data.coins, 0, 999999);
        data.language = data.language == "en" ? "en" : "vi";
        data.vitality = Mathf.Clamp(data.vitality, 0, MaxRank); data.gemReach = Mathf.Clamp(data.gemReach, 0, MaxRank); data.startingMana = Mathf.Clamp(data.startingMana, 0, MaxRank);
        data.damage = Mathf.Clamp(data.damage, 0, MaxRank); data.reloadSpeed = Mathf.Clamp(data.reloadSpeed, 0, MaxRank); data.quickstep = Mathf.Clamp(data.quickstep, 0, MaxRank);
        data.unlockedStage = Mathf.Clamp(data.unlockedStage, 0, 128);
        if (data.clearedStages == null) data.clearedStages = new List<string>();
        if (data.seenTips == null) data.seenTips = new List<string>();
        data.seenTips.RemoveAll(string.IsNullOrEmpty);
        data.clearedStages.RemoveAll(string.IsNullOrEmpty);
        data.masterVolume = Volume(data.masterVolume); data.musicVolume = Volume(data.musicVolume); data.sfxVolume = Volume(data.sfxVolume);
        if (data.rewards == null) data.rewards = new List<Receipt>();
        data.rewards.RemoveAll(r => r == null || string.IsNullOrEmpty(r.runId));
        foreach (var receipt in data.rewards) receipt.coins = Mathf.Clamp(receipt.coins, 0, 250);
        while (data.rewards.Count > 32) data.rewards.RemoveAt(0);
    }
    private static float Volume(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp01(value);
    private static Data Read(string path)
    {
        var data = JsonUtility.FromJson<Data>(File.ReadAllText(path, Encoding.UTF8));
        if (data == null || data.version != 1) throw new InvalidDataException("Unsupported profile.");
        Normalize(data); return data;
    }
    private static Data Load()
    {
        recoveredFromBackup = false;
        string path = SavePath;
        if (File.Exists(path))
        {
            try { return Read(path); }
            catch (Exception error) { Debug.LogWarning("Profile could not be read: " + error.Message); }
        }
        if (File.Exists(path + ".bak"))
        {
            try
            {
                var backup = Read(path + ".bak");
                recoveredFromBackup = true;
                LoadNotice = "Progress recovered from backup.";
                return backup;
            }
            catch (Exception error) { Debug.LogWarning("Backup could not be read: " + error.Message); }
        }
        if (File.Exists(path))
        {
            LoadNotice = "Save unreadable. A fresh profile is in use.";
            try { File.Copy(path, path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"), true); }
            catch (Exception error) { Debug.LogWarning("Could not preserve unreadable profile: " + error.Message); }
        }
        return new Data();
    }
    /// <summary>Automated capture runs keep the profile in memory only, so they never change the player's save.</summary>
    public static bool DryRun;
    /// <summary>Runtime-only: true forces auto-aim, false forces mouse aim, null follows the profile. Never saved.</summary>
    public static bool? SimpleControlsOverride;
    private static bool Commit(Data candidate, out string error)
    {
        error = null;
        if (DryRun)
        {
            Normalize(candidate); current = candidate;
            try { Changed?.Invoke(); } catch (Exception listenerError) { Debug.LogException(listenerError); }
            return true;
        }
        string temporary = SavePath + ".tmp";
        try
        {
            Normalize(candidate); Directory.CreateDirectory(Application.persistentDataPath);
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true)) { writer.Write(JsonUtility.ToJson(candidate, true)); writer.Flush(); }
                stream.Flush(true);
            }
            // Never rotate an unreadable primary over the last known good backup.
            if (File.Exists(SavePath)) File.Replace(temporary, SavePath, recoveredFromBackup ? null : SavePath + ".bak", true);
            else File.Move(temporary, SavePath);
            recoveredFromBackup = false;
            current = candidate;
            try { Changed?.Invoke(); } catch (Exception listenerError) { Debug.LogException(listenerError); }
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Progress save failed: " + exception.Message);
            error = "Could not save progress. Please try again."; return false;
        }
        finally { try { if (File.Exists(temporary)) File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
    public static bool Purchase(Upgrade upgrade, out string error)
    {
        if ((int)upgrade < 0 || (int)upgrade > 5) { error = "Unknown upgrade."; return false; }
        error = null; int rank = Rank(upgrade), price = Price(upgrade);
        if (rank >= MaxRank) { error = "Already at maximum rank."; return false; }
        if (Current.coins < price) { error = "Not enough gold. Earn more by completing runs."; return false; }
        var candidate = Copy(); candidate.coins -= price;
        if (upgrade == Upgrade.Vitality) candidate.vitality++; else if (upgrade == Upgrade.GemReach) candidate.gemReach++; else if (upgrade == Upgrade.StartingMana) candidate.startingMana++;
        else if (upgrade == Upgrade.Damage) candidate.damage++; else if (upgrade == Upgrade.ReloadSpeed) candidate.reloadSpeed++; else candidate.quickstep++;
        return Commit(candidate, out error);
    }
    public static int RewardAmount(int kills, float seconds, bool won) => Mathf.Clamp(Mathf.Max(0, kills) / 3 +
        (kills > 0 ? Mathf.FloorToInt(Mathf.Clamp(seconds, 0f, 180f) / 30f) * 2 : 0) + (won ? 30 : 0), 0, 250);
    public static bool Reward(string runId, int amount, out int awarded, out string error, string stageId = null, int stageIndex = -1, bool won = false)
    {
        awarded = 0; error = null;
        if (string.IsNullOrEmpty(runId)) { error = "No completed run to claim."; return false; }
        var receipt = Current.rewards.Find(r => r.runId == runId);
        if (receipt != null) { awarded = receipt.coins; return true; }
        var candidate = Copy(); int reward = Mathf.Clamp(amount, 0, 250);
        awarded = Mathf.Min(reward, 999999 - candidate.coins); candidate.coins += awarded;
        candidate.rewards.Add(new Receipt { runId = runId, coins = awarded });
        if (won && !string.IsNullOrEmpty(stageId) && stageIndex >= 0)
        {
            if (!candidate.clearedStages.Contains(stageId)) candidate.clearedStages.Add(stageId);
            candidate.unlockedStage = Mathf.Max(candidate.unlockedStage, stageIndex + 1);
        }
        return Commit(candidate, out error);
    }
    public static bool SaveSettings(float master, float music, float sfx, bool fullscreen, out string error)
    {
        var candidate = Copy(); candidate.masterVolume = master; candidate.musicVolume = music; candidate.sfxVolume = sfx; candidate.fullscreen = fullscreen;
        return Commit(candidate, out error);
    }
    public static bool SaveLanguage(string language, out string error)
    {
        error = null;
        if (language != "vi" && language != "en") { error = "Unknown language."; return false; }
        if (Current.language == language) return true;
        var candidate = Copy(); candidate.language = language;
        return Commit(candidate, out error);
    }
    public static bool MarkTutorialDone()
    {
        if (Current.tutorialDone) return true;
        var candidate = Copy(); candidate.tutorialDone = true;
        return Commit(candidate, out _);
    }
    /// <summary>Auto-aim + auto-fire. The default everywhere; PC players can switch to mouse aim in Settings.</summary>
    public static bool SimpleControls => SimpleControlsOverride ?? (!Current.manualAim || Application.isMobilePlatform);
    public static string ControlsLabel => SimpleControls ? "CONTROLS: SIMPLE (AUTO-AIM)" : "CONTROLS: CLASSIC (MOUSE AIM)";
    public static bool ToggleSimpleControls(out string error)
    {
        var candidate = Copy(); candidate.manualAim = !candidate.manualAim;
        return Commit(candidate, out error);
    }
    public static bool ShowDamageNumbers => !Current.hideDamageNumbers;
    public static string DamageNumbersLabel => ShowDamageNumbers ? "DAMAGE NUMBERS: ON" : "DAMAGE NUMBERS: OFF";
    public static bool ToggleDamageNumbers(out string error)
    {
        var candidate = Copy(); candidate.hideDamageNumbers = !candidate.hideDamageNumbers;
        return Commit(candidate, out error);
    }
    public static bool HasSeenTip(string id) => Current.seenTips != null && Current.seenTips.Contains(id);
    public static bool MarkTipSeen(string id)
    {
        if (string.IsNullOrEmpty(id) || HasSeenTip(id)) return true;
        var candidate = Copy(); candidate.seenTips.Add(id);
        return Commit(candidate, out _);
    }
    /// <summary>Shows the combat checklist and every context tip again from the next run.</summary>
    public static bool ResetTutorial(out string error)
    {
        var candidate = Copy(); candidate.tutorialDone = false; candidate.seenTips.Clear();
        return Commit(candidate, out error);
    }
    public static void ApplyAudio(float master, float music, float sfx)
    {
        AudioListener.volume = Volume(master);
        AudioManager.Instance?.SetVolumes(Volume(music), Volume(sfx));
    }
    public static void ApplyDisplay(bool fullscreen)
    {
        // Captures keep the resolution given on the command line.
        if (Application.isEditor || DryRun) return;
#if UNITY_WEBGL
        // The page sets the canvas size; only full screen is ours to change.
        if (Screen.fullScreen != fullscreen) Screen.fullScreen = fullscreen;
        return;
#else
        if (fullscreen) Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
#endif
    }
}
