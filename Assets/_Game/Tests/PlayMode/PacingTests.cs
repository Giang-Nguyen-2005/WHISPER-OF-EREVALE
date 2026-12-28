using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Pressure and rewards: surges, gem pulls, and enemies that can catch a walking player.
[Category("Portfolio")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class PacingTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static MonoBehaviour Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .First(x => x.GetType().Name == name);
    private static FieldInfo Field(object obj, string name)
    {
        for (Type t = obj.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, Flags);
            if (f != null) return f;
        }
        throw new MissingFieldException(obj.GetType().Name, name);
    }
    private static T Read<T>(object obj, string name)
    {
        var property = obj.GetType().GetProperty(name, Flags);
        return (T)(property != null ? property.GetValue(obj) : Field(obj, name).GetValue(obj));
    }
    private static void Set(object obj, string name, object value) => Field(obj, name).SetValue(obj, value);
    private static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, Flags).Invoke(obj, args);

    private MonoBehaviour game, spawner, pool, player;

    [UnitySetUp]
    public IEnumerator Load()
    {
        yield return new VongAmCombatTests().LoadDemo();
        game = Find("GameManager"); spawner = Find("EnemySpawner"); pool = Find("ObjectPooler"); player = Find("PlayerManager");
    }
    [TearDown] public void Restore() { Time.timeScale = 1f; ErevaleTestEnvironment.ResetControls(); }

    private GameObject Spawn(string tag, Vector2 offset) =>
        (GameObject)Call(pool, "GetFromPool", tag, player.transform.position + (Vector3)offset, Quaternion.identity);
    private MonoBehaviour[] Alive() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
        .Where(x => x.GetType().Name == "MeleeEnemy" || x.GetType().Name == "RangedEnemy").ToArray();
    private int CountAlive() => (int)Call(spawner, "CountAlive");
    private void SetElapsed(float seconds) => Set(game, "<ElapsedTime>k__BackingField", seconds);

    [UnityTest]
    public IEnumerator SurgeWarnsThenArrivesFromAllSidesOutsideTheView()
    {
        var surge = ((Array)Read<object>(spawner, "surges")).GetValue(0);
        float startsAt = Read<float>(surge, "startsAt");
        spawner.enabled = false;
        foreach (var enemy in Alive()) enemy.gameObject.SetActive(false);

        Call(spawner, "UpdateSurge", startsAt - 3f);
        Assert.IsFalse(Read<bool>(spawner, "SurgeIncoming"));
        Call(spawner, "UpdateSurge", startsAt - 1f);
        Assert.IsTrue(Read<bool>(spawner, "SurgeIncoming"), "The HUD needs a warning before the ring.");
        Assert.AreEqual(0, CountAlive());
        yield return null;
        Assert.IsTrue(Read<GameObject>(Find("SurvivalRunUI"), "bossWarning").activeSelf);

        Call(spawner, "UpdateSurge", startsAt);
        Assert.IsFalse(Read<bool>(spawner, "SurgeIncoming"));
        var ring = Alive();
        Assert.AreEqual(Read<int>(surge, "count"), ring.Length);
        Camera view = Camera.main;
        float height = view.orthographicSize, width = height * view.aspect;
        var quadrants = new HashSet<int>();
        foreach (var enemy in ring)
        {
            Vector2 seen = enemy.transform.position - view.transform.position;
            Assert.IsTrue(Mathf.Abs(seen.x) > width + 0.8f || Mathf.Abs(seen.y) > height + 0.8f, $"Visible surge spawn at {seen}");
            Vector2 offset = enemy.transform.position - player.transform.position;
            quadrants.Add((offset.x > 0 ? 1 : 0) + (offset.y > 0 ? 2 : 0));
        }
        Assert.AreEqual(4, quadrants.Count, "A surge comes from every side.");
        Call(spawner, "UpdateSurge", startsAt + 0.1f);
        Assert.AreEqual(ring.Length, CountAlive(), "A surge spawns once.");
    }

    [UnityTest]
    public IEnumerator SurgeRespectsTheLiveEnemyCap()
    {
        spawner.enabled = false;
        foreach (var enemy in Alive()) enemy.gameObject.SetActive(false);
        var surge = ((Array)Read<object>(spawner, "surges")).GetValue(0);
        int cap = Read<int>(surge, "maxAlive");
        for (int i = 0; i < cap - 3; i++) Assert.IsNotNull(Spawn("Encounter_Swarm", new Vector2(30f + i, 30f)));
        Call(spawner, "UpdateSurge", Read<float>(surge, "startsAt"));
        Assert.AreEqual(cap, CountAlive());
        yield return null;
    }

    private GameObject[] ScatterGems()
    {
        var gems = new[] { new Vector2(12f, 0f), new Vector2(-10f, 6f), new Vector2(0f, -14f) }.Select(p => Spawn("ExpGem", p)).ToArray();
        Assert.IsTrue(gems.All(g => !Read<bool>(g.GetComponent("ExpGem"), "isBeingPulled")));
        return gems;
    }

    [UnityTest]
    public IEnumerator KillingAnEliteAndTheBossArrivingPullEveryGem()
    {
        spawner.enabled = false;
        var gems = ScatterGems();
        var elite = Spawn("Elite_AmberSentinel", new Vector2(6f, 6f)).GetComponent("EliteEnemy");
        Call(elite, "SetTarget", player.transform);
        Call(elite, "TakeDamage", 100000);
        Assert.IsTrue(gems.All(g => Read<bool>(g.GetComponent("ExpGem"), "isBeingPulled")), "An elite kill pulls the whole field.");
        foreach (var gem in gems) gem.SetActive(false);
        yield return null;

        gems = ScatterGems();
        Set(game, "requireBossVictory", true);
        SetElapsed(Read<float>(game, "SurvivalDuration"));
        Call(spawner, "UpdateEncounter");
        Assert.IsNotNull(Read<MonoBehaviour>(game, "ActiveBoss"));
        Assert.IsTrue(gems.All(g => Read<bool>(g.GetComponent("ExpGem"), "isBeingPulled")), "The boss arriving pulls the whole field.");
    }

    [UnityTest]
    public IEnumerator GemRadiusStartsAtTwoAndShopRanksAddToIt()
    {
        var magnet = Find("GemMagnet");
        float previous = 0f;
        for (int rank = 0; rank <= 3; rank++)
        {
            Call(magnet, "ApplyRank", rank);
            float radius = Read<float>(magnet, "Radius");
            Assert.AreEqual(2f + 0.35f * rank, radius, 0.001f);
            Assert.Greater(radius, previous);
            previous = radius;
        }
        yield return null;
    }

#if UNITY_EDITOR
    private static ScriptableObject Data(string name) =>
        UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/_Game/Data/{name}.asset");

    [Test]
    public void RunnerCatchesAWalkingPlayerAndSwarmDoesNot()
    {
        float walk = Read<float>(Data("Demo/PlayerData"), "walkSpeed");
        Assert.Greater(Read<float>(Data("Encounter/Runner"), "baseSpeed"), walk);
        Assert.Less(Read<float>(Data("Encounter/Swarm"), "baseSpeed"), walk);
    }

    [Test]
    public void EveryStageHasTheSameSurgesBetweenTheHunts()
    {
        string[] scenes = { "Stage_MireFen", "Stage_VenomHollow", "Stage_FrozenBastion", "Stage_EclipseSanctum" };
        string Surges(string scene)
        {
            string text = System.IO.File.ReadAllText($"Assets/_Game/Scenes/{scene}.unity").Replace("\r\n", "\n");
            int start = text.IndexOf("  surges:\n", StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, scene + " has no surges.");
            return text.Substring(start, text.IndexOf("  bossPoolTag:", start, StringComparison.Ordinal) - start);
        }
        string first = Surges(scenes[0]);
        foreach (string at in new[] { "startsAt: 30\n", "startsAt: 90\n", "startsAt: 150\n" }) StringAssert.Contains(at, first);
        foreach (string scene in scenes) Assert.AreEqual(first, Surges(scene), scene);
    }
#endif
}
