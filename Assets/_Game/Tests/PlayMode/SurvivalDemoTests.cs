using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Gameplay currently uses Assembly-CSharp. Reflection lets this test assembly exercise
// the real scene without moving all existing scripts into a new assembly definition.
[Category("Portfolio")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class SurvivalDemoTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private MonoBehaviour game;

    private static MonoBehaviour Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .First(x => x.GetType().Name == name);

    private static FieldInfo Field(object obj, string name)
    {
        for (Type type = obj.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Flags);
            if (field != null) return field;
        }
        throw new MissingFieldException(obj.GetType().Name, name);
    }

    private static T Read<T>(object obj, string name)
    {
        var property = obj.GetType().GetProperty(name, Flags);
        return (T)(property != null ? property.GetValue(obj) : Field(obj, name).GetValue(obj));
    }
    private static void Set(object obj, string name, object value) => Field(obj, name).SetValue(obj, value);
    private static object Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, Flags).Invoke(obj, args);
    private string State => Read<object>(game, "State").ToString();

    [TearDown] public void ResetControls() => ErevaleTestEnvironment.ResetControls();

    [UnitySetUp]
    public IEnumerator LoadDemo()
    {
        Time.timeScale = 1f;
        ErevaleTestEnvironment.UseMemoryProfile(mouseAim: true);
        ErevaleTestEnvironment.LoadSandbox();
        yield return null;
        yield return null;
        game = Find("GameManager");
        Assert.AreEqual("Ready", State);
        Set(game, "requireBossVictory", false);
    }

    private IEnumerator StartRun()
    {
        GameObject.Find("Begin run").GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual("Upgrading", State);
        ErevaleTestEnvironment.OfferOnly("03");
        yield return ChooseCard();
        Assert.AreEqual("Playing", State);
    }

    private IEnumerator ChooseCard()
    {
        MonoBehaviour card = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .First(x => x.GetType().Name == "UpgradeUI" && x.gameObject.activeInHierarchy);
        Call(card, "OnClickUpgrade");
        yield return null; // A new choice cannot be consumed by a second click in the same frame.
    }

    [UnityTest]
    public IEnumerator ReadyAndPauseBlockDamageShotsAndUltimate()
    {
        var health = Find("PlayerHealth");
        var gun = Find("GunWeapon");
        Assert.AreEqual(Read<int>(gun, "MagazineSize"), Read<int>(gun, "CurrentAmmo"));
        int hp = Read<int>(health, "CurrentHealth");
        Call(health, "TakeDamage", 10);
        Assert.AreEqual(hp, Read<int>(health, "CurrentHealth"));
        yield return StartRun();
        Call(game, "TogglePause");
        Assert.AreEqual("Paused", State);
        int ammo = Read<int>(gun, "CurrentAmmo");
        Call(gun, "Attack");
        Call(health, "TakeDamage", 10);
        var ultimate = Find("UltimateController");
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"));
        Assert.AreEqual(hp, Read<int>(health, "CurrentHealth"));
        Assert.IsFalse(Read<bool>(ultimate, "isUltimateActive"));
        Call(game, "TogglePause");
        Assert.AreEqual("Playing", State);
    }

    [UnityTest]
    public IEnumerator PoolExpandsWithoutStealingActiveObjectsAndHonoursLimit()
    {
        yield return StartRun();
        var pool = Find("ObjectPooler");
        var ids = new HashSet<int>();
        GameObject first = null;
        for (int i = 0; i < 256; i++)
        {
            var obj = (GameObject)Call(pool, "GetFromPool", "ExpGem", new Vector3(1000, i * 2, 0), Quaternion.identity);
            Assert.IsNotNull(obj, "Pool must expand up to its configured limit.");
            Assert.IsTrue(ids.Add(obj.GetInstanceID()), "An active object was reused.");
            if (first == null) first = obj;
        }
        Assert.IsNull(Call(pool, "GetFromPool", "ExpGem", Vector3.zero, Quaternion.identity));
        Assert.AreEqual(256, Call(pool, "GetCapacity", "ExpGem"));
        first.SetActive(false);
        var reused = (GameObject)Call(pool, "GetFromPool", "ExpGem", new Vector3(2000, 2000, 0), Quaternion.identity);
        Assert.AreSame(first, reused);
    }

    [UnityTest]
    public IEnumerator ReusedEnemyCancelsOldDeathCallbackAndRestoresHealth()
    {
        yield return StartRun();
        var pool = Find("ObjectPooler");
        var seed = (GameObject)Call(pool, "GetFromPool", "SlimeWater", new Vector3(3000, 3000, 0), Quaternion.identity); seed.SetActive(false);
        int count = (int)Call(pool, "GetCapacity", "SlimeWater");
        var enemies = new List<GameObject>();
        for (int i = 0; i < count; i++)
            enemies.Add((GameObject)Call(pool, "GetFromPool", "SlimeWater", new Vector3(1000, i * 3, 0), Quaternion.identity));
        GameObject first = enemies[0];
        MonoBehaviour enemy = first.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "MeleeEnemy");
        Call(enemy, "TakeDamage", 99999);
        Assert.IsTrue(Read<bool>(enemy, "IsDead"));
        first.SetActive(false);
        var reused = (GameObject)Call(pool, "GetFromPool", "SlimeWater", new Vector3(2000, 2000, 0), Quaternion.identity);
        Assert.AreSame(first, reused);
        Assert.IsFalse(Read<bool>(enemy, "IsDead"));
        Assert.AreEqual(Read<int>(Read<object>(enemy, "data"), "maxHealth"), Read<int>(enemy, "CurrentHealth"));
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(first.activeSelf, "The previous life's delayed callback disabled the new spawn.");
    }

    [UnityTest]
    public IEnumerator LargeXpPickupQueuesEveryChoiceAndRejectsDuplicateClick()
    {
        yield return StartRun();
        var levels = Find("LevelUpManager");
        var experience = Find("ExperienceManager");
        // Exactly three levels of XP, whatever the curve is tuned to.
        int first = Read<int>(experience, "baseExperience"), step = Read<int>(experience, "experienceStep");
        Call(experience, "AddExperience", first * 3 + step * 3);
        Assert.AreEqual(3, Read<int>(levels, "PendingChoices"));
        Assert.AreEqual("Upgrading", State);
        var card = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .First(x => x.GetType().Name == "UpgradeUI" && x.gameObject.activeInHierarchy);
        Call(card, "OnClickUpgrade");
        Call(card, "OnClickUpgrade");
        Assert.AreEqual(2, Read<int>(levels, "PendingChoices"));
        yield return null;
        yield return ChooseCard();
        yield return ChooseCard();
        Assert.AreEqual(0, Read<int>(levels, "PendingChoices"));
        Assert.AreEqual("Playing", State);
    }

    [UnityTest]
    public IEnumerator ExhaustedUpgradeTreeDoesNotPauseTheRun()
    {
        yield return StartRun();
        var levels = Find("LevelUpManager");
        var ranks = Read<IDictionary>(levels, "playerUpgradeLevels");
        foreach (object data in Read<IEnumerable>(levels, "allUpgrades"))
            ranks[Read<string>(data, "upgradeID")] = Read<int>(data, "maxLevel");
        Call(Find("ExperienceManager"), "AddExperience", 10000);
        yield return null;
        Assert.AreEqual("Playing", State);
        Assert.AreEqual(0, Read<int>(levels, "PendingChoices"));
        Assert.IsFalse(Read<bool>(levels, "IsShowingChoice"));
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator GunKeepsAmmoAcrossSwitchAndUltimateAndHasPositiveMaxRankInterval()
    {
        yield return StartRun();
        var gun = Find("GunWeapon");
        var combat = Find("PlayerCombat");
        var player = Find("PlayerManager");
        object card = Read<IEnumerable>(Find("LevelUpManager"), "allUpgrades").Cast<object>()
            .First(x => Read<string>(x, "upgradeID") == "02");
        Set(combat, "bonusFireRate", 0f);
        for (int i = 1; i <= 5; i++)
            Call(Read<object>(card, "modifier"), "Apply", player, Call(card, "GetValueForLevel", i));
        Assert.That(Read<float>(gun, "ShotInterval"), Is.EqualTo(0.4f / 1.9f).Within(0.0001f));
        Call(gun, "Attack");
        int ammo = Read<int>(gun, "CurrentAmmo");
        Assert.AreEqual(Read<int>(gun, "MagazineSize") - 1, ammo);
        Call(combat, "SwitchWeapon", Read<object>(combat, "spearWeapon"));
        Call(combat, "SwitchWeapon", gun);
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"));
        var ultimate = Find("UltimateController");
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        Assert.IsTrue(Read<bool>(ultimate, "isUltimateActive"));
        Call(ultimate, "CancelUltimate");
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"));
    }

    [UnityTest]
    public IEnumerator SwitchingDuringReloadCancelsReloadWithoutGrantingAmmo()
    {
        yield return StartRun();
        var gun = Find("GunWeapon");
        var combat = Find("PlayerCombat");
        Set(gun, "currentAmmo", 0);
        Call(gun, "Attack");
        Assert.IsTrue(Read<bool>(gun, "IsReloading"));
        Call(combat, "SwitchWeapon", Read<object>(combat, "spearWeapon"));
        Assert.IsFalse(Read<bool>(gun, "IsReloading"));
        Call(combat, "SwitchWeapon", gun);
        Assert.AreEqual(0, Read<int>(gun, "CurrentAmmo"));
        Call(gun, "Attack");
        yield return new WaitForSeconds(1.4f);
        Assert.AreEqual(Read<int>(gun, "MagazineSize"), Read<int>(gun, "CurrentAmmo"));
    }

    [UnityTest]
    public IEnumerator PermanentSpeedUpgradesDoNotCaptureUltimateSpeed()
    {
        yield return StartRun();
        var player = Find("PlayerManager");
        var move = Find("PlayerMovement");
        var ultimate = Find("UltimateController");
        Set(move, "bonusSpeed", 0f);
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        object card = Read<IEnumerable>(Find("LevelUpManager"), "allUpgrades").Cast<object>()
            .First(x => Read<string>(x, "upgradeID") == "03");
        for (int i = 1; i <= 5; i++)
            Call(Read<object>(card, "modifier"), "Apply", player, Call(card, "GetValueForLevel", i));
        float walk = Read<float>(Read<object>(move, "data"), "walkSpeed");
        Assert.That(Read<float>(move, "bonusSpeed"), Is.EqualTo(walk).Within(0.0001f));
        Call(ultimate, "CancelUltimate");
        Assert.AreEqual(0f, Read<float>(move, "UltimateSpeedBonus"));
        Assert.That(Read<float>(move, "bonusSpeed"), Is.EqualTo(walk).Within(0.0001f));
    }

    [UnityTest]
    public IEnumerator DefeatPresentsAnimationThenResultsAndLobbyReturnResetsThreeTimes()
    {
        for (int run = 0; run < 3; run++)
        {
            yield return StartRun();
            Call(Find("PlayerHealth"), "TakeDamage", 99999);
            Assert.AreEqual("Ending", State);
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual("Ended", State);
            Assert.IsFalse(Read<bool>(game, "HasWon"));
            Assert.AreEqual(0f, Time.timeScale);
            if (run == 0) Capture("defeat", 1280, 720);
            GameObject.Find("Return lobby").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            game = Find("GameManager");
            Assert.AreEqual("Ready", State);
            Assert.AreEqual(0, Read<int>(game, "KillCount"));
            Assert.AreEqual(0f, Read<float>(game, "ElapsedTime"));
            Assert.AreEqual(0, Read<int>(Find("ExperienceManager"), "currentExperience"));
            Assert.AreEqual(0, Read<int>(Find("UltimateController"), "currentMana"));
            Assert.AreEqual(Read<int>(Find("GunWeapon"), "MagazineSize"), Read<int>(Find("GunWeapon"), "CurrentAmmo"));
            Assert.AreEqual(1, Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Count(x => x.GetType().Name == "AudioManager"));
        }
    }

    [UnityTest]
    public IEnumerator RestartDuringUltimateClearsTransientState()
    {
        yield return StartRun();
        var ultimate = Find("UltimateController");
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        Assert.IsTrue(Read<bool>(ultimate, "isUltimateActive"));
        Call(game, "TogglePause");
        GameObject.Find("Restart").GetComponent<Button>().onClick.Invoke();
        yield return null;
        yield return null;
        game = Find("GameManager");
        Assert.AreEqual("Upgrading", State);
        Assert.IsFalse(Read<bool>(Find("UltimateController"), "isUltimateActive"));
        Assert.AreEqual(0f, Read<float>(Find("PlayerMovement"), "UltimateSpeedBonus"));
        Assert.AreEqual(0, Read<int>(Find("UltimateController"), "currentMana"));
        Assert.AreEqual(Read<int>(Find("GunWeapon"), "MagazineSize"), Read<int>(Find("GunWeapon"), "CurrentAmmo"));
    }

    [UnityTest]
    public IEnumerator TimerVictoryShowsResultsAndCountsEnemyDeath()
    {
        yield return StartRun();
        var obj = (GameObject)Call(Find("ObjectPooler"), "GetFromPool", "SlimeWater", new Vector3(1000, 1000, 0), Quaternion.identity);
        Call(obj.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "MeleeEnemy"), "TakeDamage", 99999);
        Assert.AreEqual(1, Read<int>(game, "KillCount"));
        Set(game, "survivalDuration", 0.1f);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual("Ended", State);
        Assert.IsTrue(Read<bool>(game, "HasWon"));
        Assert.That(Read<float>(game, "ElapsedTime"), Is.EqualTo(0.1f).Within(0.0001f));
        Assert.IsTrue(GameObject.Find("Erevale Front End").activeInHierarchy);
    }

    [UnityTest]
    public IEnumerator CaptureReadyUpgradePlayingPauseAndVictoryScreens()
    {
        Capture("ready", 1280, 720);
        Capture("ready-small", 960, 540);
        Call(game, "BeginRun");
        yield return null;
        Assert.AreEqual("Upgrading", State);
        Capture("upgrade", 1280, 720);
        yield return ChooseCard();
        Assert.AreEqual("Playing", State);
        yield return null;
        Capture("playing", 1280, 720);
        Call(game, "TogglePause");
        Capture("paused", 1280, 720);
        Call(game, "TogglePause");
        Set(game, "survivalDuration", 0.1f);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsTrue(Read<bool>(game, "HasWon"));
        Capture("victory", 1280, 720);
    }

    internal static void Capture(string name, int width, int height)
    {
        string output = Environment.GetEnvironmentVariable("EREVALE_REVIEW_OUTPUT");
        if (string.IsNullOrEmpty(output)) return;
        Directory.CreateDirectory(output);
        Camera camera = Camera.main;
        var target = new RenderTexture(width, height, 24);
        RenderTexture oldTarget = camera.targetTexture;
        RenderTexture oldActive = RenderTexture.active;
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var oldCameras = canvases.Select(c => c.worldCamera).ToArray();
        var oldDistances = canvases.Select(c => c.planeDistance).ToArray();
        var oldLayers = canvases.Select(c => c.sortingLayerID).ToArray();
        var oldOrders = canvases.Select(c => c.sortingOrder).ToArray();
        try
        {
            camera.targetTexture = target;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.6f;
                // Match Overlay ordering when temporarily rendering UI through the 2D camera.
                canvas.sortingLayerID = SortingLayer.layers.Last().id;
                canvas.sortingOrder = oldOrders[i] + 10000;
            }
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);
        }
        finally
        {
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                canvases[i].worldCamera = oldCameras[i];
                canvases[i].planeDistance = oldDistances[i];
                canvases[i].sortingLayerID = oldLayers[i];
                canvases[i].sortingOrder = oldOrders[i];
            }
            camera.targetTexture = oldTarget;
            RenderTexture.active = oldActive;
            target.Release();
            Object.Destroy(target);
            Canvas.ForceUpdateCanvases();
        }
    }
}
