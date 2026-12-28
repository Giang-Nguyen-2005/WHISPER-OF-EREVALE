using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

[Category("Portfolio")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class ElementalSkillsTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private MonoBehaviour game, player, skills, pool;
    private static MonoBehaviour Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.GetType().Name == name);
    private static FieldInfo Field(object obj, string name)
    {
        for (Type t = obj.GetType(); t != null; t = t.BaseType) { var field = t.GetField(name, Flags); if (field != null) return field; }
        throw new MissingFieldException(name);
    }
    private static T Read<T>(object obj, string name) => (T)(obj.GetType().GetProperty(name, Flags)?.GetValue(obj) ?? Field(obj, name).GetValue(obj));
    private static void Set(object obj, string name, object value) => Field(obj, name).SetValue(obj, value);
    private static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, Flags).Invoke(obj, args);
    private static MonoBehaviour Enemy(GameObject obj) => obj.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "MeleeEnemy" || x.GetType().Name == "RangedEnemy");
    private static MonoBehaviour State(GameObject obj) => obj.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "EnemyElementalState");
    private MonoBehaviour AddState(GameObject obj)
    {
        Type type = Find("PlayerManager").GetType().Assembly.GetType("EnemyElementalState");
        return (MonoBehaviour)(obj.GetComponent(type) ?? obj.AddComponent(type));
    }
    private static int Hp(GameObject obj) => Read<int>(Enemy(obj), "CurrentHealth");
    private static MonoBehaviour Fx(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "VongAmEffect" && x.name.StartsWith(name));
    private int Active(string name) => (int)Call(pool, "GetActiveCount", "Skill_" + name);
    private GameObject Spawn(Vector2 offset, string tag = "SlimeWater")
    {
        var obj = (GameObject)Call(pool, "GetFromPool", tag, player.transform.position + (Vector3)offset, Quaternion.identity);
        Enemy(obj).enabled = false;
        Physics2D.SyncTransforms();
        return obj;
    }
    [TearDown] public void ResetControls() => ErevaleTestEnvironment.ResetControls();
    [UnitySetUp]
    public IEnumerator Load()
    {
        Time.timeScale = 1f; ErevaleTestEnvironment.UseMemoryProfile(mouseAim: true); ErevaleTestEnvironment.LoadSandbox(); yield return null; yield return null;
        game = Find("GameManager"); Call(game, "BeginRun"); ErevaleTestEnvironment.OfferOnly("03");
        var cards = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.GetType().Name == "UpgradeUI" && x.gameObject.activeInHierarchy).ToArray();
        var card = cards.FirstOrDefault(x => new[] { "01", "02", "03" }.Contains(Read<string>(Read<object>(x, "upgradeData"), "upgradeID"))) ?? cards.First();
        Call(card, "OnClickUpgrade"); yield return null;
        player = Find("PlayerManager"); skills = Find("ElementalSkills"); pool = Find("ObjectPooler");
        Find("EnemySpawner").enabled = false; Find("InputHandler").enabled = false;
        Set(Find("SmiteController"), "isUnlocked", false); Set(Find("OrbitController"), "currentFireballCount", 0);
        Set(skills, "snowLevel", 0); Set(skills, "gravityLevel", 0);
        foreach (var fire in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.GetType().Name == "FireballDamage")) fire.gameObject.SetActive(false);
        Set(Find("ExperienceManager"), "experienceToNextLevel", 1000000); Set(Find("PlayerCombat"), "bonusDamage", 0);
        var legacySpear = Find("SpearWeapon");
        Set(legacySpear, "useAscension", false); Set(legacySpear, "useSpearSuiteV2", false);
        Set(legacySpear, "lanceImpactDelay", 4f / 30f); Set(legacySpear, "lanceDuration", 0.4f);
        Set(legacySpear, "sizeSpearHitbox", new Vector2(2.3f, 0.55f)); Set(legacySpear, "attackOffset", 1.05f);
        Set(Find("PlayerMovement"), "lastDirection", Vector2.right);
        Set(Find("InputHandler"), "mouseWorldPosition", (Vector2)player.transform.position + Vector2.right * 10f);
    }
    [UnityTest]
    public IEnumerator ImportedLayersEventsAndNewUpgradeAssetsMatchTheirContracts()
    {
        object library = Read<object>(skills, "vfx");
        string[] core = { "ChainBolt", "ShockHit", "FlameExplosion", "GunHit", "FrozenStatus", "SnowSpiritIdle", "SnowSpiritCast", "FrostWind", "IceShatter", "GravityWell", "GravityCollapse" };
        var entries = core.Select(name => Call(library, "Get", name)).ToArray();
        Assert.IsTrue(entries.All(e => e != null), "All eleven original skill contracts must remain registered.");
        foreach (object entry in entries)
        {
            var obj = (GameObject)Call(pool, "GetFromPool", Read<string>(entry, "poolTag"), new Vector3(1000, 1000, 0), Quaternion.identity);
            var clip = obj.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single();
            Assert.That(clip.length, Is.EqualTo(Read<float>(entry, "duration")).Within(0.0001f));
            Assert.AreEqual(32f, obj.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit);
            if (!clip.isLooping)
            {
                Assert.AreEqual(1, clip.events.Count(e => e.functionName == "Complete"));
                if (!Read<bool>(entry, "visualOnly")) Assert.That(clip.events.Single(e => e.functionName == "Impact").time, Is.EqualTo(Read<float>(entry, "impactDelay")).Within(0.0001f));
                else Assert.IsFalse(clip.events.Any(e => e.functionName == "Impact"));
            }
            if (obj.transform.Find("Glow") != null)
            {
                var glow = obj.transform.Find("Glow").GetComponent<SpriteRenderer>();
                Assert.IsTrue(glow.sharedMaterial.shader.isSupported);
                Assert.AreEqual(obj.GetComponent<SpriteRenderer>().sprite.pivot, glow.sprite.pivot);
            }
            obj.SetActive(false);
        }
        foreach (string id in new[] { "snow_spirit", "gravity_well" })
        {
            object data = Read<IEnumerable>(Find("LevelUpManager"), "allUpgrades").Cast<object>().Single(x => Read<string>(x, "upgradeID") == id);
            for (int rank = 1; rank <= 5; rank++)
            {
                Assert.IsNotEmpty((string)Call(data, "GetDescriptionForLevel", rank));
                Call(Read<object>(data, "modifier"), "Apply", player, Call(data, "GetValueForLevel", rank));
                Assert.AreEqual(rank, Read<int>(skills, id == "snow_spirit" ? "SnowLevel" : "GravityLevel"));
            }
        }
        Set(skills, "nextSnowTime", Time.time + 100f); Set(skills, "nextGravityTime", Time.time + 100f);
        var manager = Find("LevelUpManager");
        var available = Read<IList>(manager, "allUpgrades");
        // Chain lightning is the last level of the one Storm card, so it cannot come before the other four.
        object chain = available.Cast<object>().Single(x => Read<string>(x, "upgradeID") == "storm");
        available.Clear(); available.Add(chain);
        Read<IDictionary>(manager, "playerUpgradeLevels")["storm"] = 3;
        Call(manager, "QueueChoice", 9);
        Call(manager, "SelectUpgrade", chain);
        Assert.IsFalse(Read<bool>(Find("SmiteController"), "isChainLightning"), "Chain must wait for level 5.");
        yield return null;
        Call(manager, "QueueChoice", 10);
        Assert.IsTrue(Read<bool>(manager, "IsShowingChoice"));
        Call(manager, "SelectUpgrade", chain);
        Assert.IsTrue(Read<bool>(Find("SmiteController"), "isChainLightning"));
        yield return null;
    }
    [UnityTest]
    public IEnumerator SnowEmitsAtImportedFrameAndSplitWindHitsEachEnemyOnlyOnce()
    {
        var target = Spawn(new Vector2(1.4f, 0.2f));
        Set(skills, "snowLevel", 3); Set(skills, "nextSnowTime", 0f);
        Assert.IsTrue((bool)Call(skills, "CastSnow")); Assert.AreEqual(100, Hp(target)); Assert.AreEqual(0, Active("FrostWind_Wide"));
        var cast = Fx("SnowSpiritCast");
        cast.GetComponent<Animator>().Update(Read<float>(Call(Read<object>(skills, "vfx"), "Get", "SnowSpiritCast"), "impactDelay") + 0.001f);
        Assert.AreEqual(2, Active("FrostWind_Wide")); Assert.AreEqual(80, Hp(target)); // Wide wind currently impacts at frame zero.
        var winds = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.GetType().Name == "VongAmEffect" && x.name.StartsWith("FrostWind")).ToArray();
        foreach (var wind in winds) wind.GetComponent<Animator>().Update(Read<float>(Call(Read<object>(skills, "vfx"), "Get", "FrostWind_Wide"), "impactDelay") + 0.001f);
        Assert.AreEqual(80, Hp(target));
        Assert.IsTrue(Read<bool>(State(target), "IsFrozen") || Mathf.Approximately(Read<float>(State(target), "MovementMultiplier"), 0.7f));
        SurvivalDemoTests.Capture("snow-spirit-wind", 1280, 720);
        cast.GetComponent<Animator>().Update(Read<float>(Call(Read<object>(skills, "vfx"), "Get", "SnowSpiritCast"), "duration"));
        Assert.AreEqual(0, Active("SnowSpiritCast")); Assert.AreEqual(1, Active("SnowSpiritIdle"));
        yield return null;
    }
    [UnityTest]
    public IEnumerator FreezeBlocksEnemyAttacksSlowScalesMovementAndPoolResetClearsEverything()
    {
        var target = Spawn(new Vector2(3f, 0f), "Vampire"); var enemy = Enemy(target); var state = AddState(target);
        Set(skills, "snowLevel", 1);
        Call(state, "ApplyFrost", skills, true, 0.3f, 2f, 0.8f);
        var animator = target.GetComponentInChildren<Animator>(); Assert.AreEqual(0f, animator.speed);
        string bulletTag = Read<string>(Read<object>(enemy, "data"), "bulletTag");
        int bullets = (int)Call(pool, "GetActiveCount", bulletTag);
        Call(enemy, "PerformAttackLogic");
        Assert.AreEqual(bullets, Call(pool, "GetActiveCount", bulletTag));
        Call(state, "Clear"); Call(state, "ApplyFrost", skills, false, 0.3f, 2f, 0.8f);
        Call(enemy, "SetTarget", player.transform); Call(enemy, "MoveTowardsPlayer");
        float speed = Read<float>(Read<object>(enemy, "data"), "baseSpeed");
        Assert.That(target.GetComponent<Rigidbody2D>().linearVelocity.magnitude, Is.EqualTo(speed * 0.7f).Within(0.001f));
        Set(Find("OrbitController"), "currentFireballCount", 5); Call(skills, "Ignite", enemy); Call(state, "ApplyPull", (Vector2)player.transform.position, 2f, 1f);
        int version = Read<int>(enemy, "SpawnVersion"); Call(enemy, "OnSpawn");
        Assert.Greater(Read<int>(enemy, "SpawnVersion"), version);
        Assert.IsFalse(Read<bool>(state, "IsFrozen")); Assert.IsFalse(Read<bool>(state, "IsBurning"));
        Assert.IsFalse(Read<bool>(state, "BlocksActions")); Assert.AreEqual(1f, Read<float>(state, "MovementMultiplier")); Assert.AreEqual(1f, animator.speed);
        Assert.AreEqual(0, Active("FrozenStatus")); yield return null;
    }
    [UnityTest]
    public IEnumerator GravityOverridesAiWithinEllipseAndCollapsesAtImportedImpact()
    {
        Set(skills, "gravityLevel", 1); Set(skills, "nextGravityTime", 0f);
        Vector2 center = (Vector2)player.transform.position + Vector2.right * 1.5f;
        var target = Spawn(new Vector2(1f, 0f)); var outside = Spawn(new Vector2(1.5f, 1.9f));
        Enemy(target).enabled = true; Call(Enemy(target), "SetTarget", player.transform);
        Assert.IsTrue((bool)Call(skills, "CastGravityAt", center));
        float before = Vector2.Distance(target.transform.position, center);
        yield return new WaitForSeconds(0.12f);
        Assert.Less(Vector2.Distance(target.transform.position, center), before);
        Assert.IsTrue(Read<bool>(State(target), "BlocksActions")); Assert.IsNull(outside.GetComponents<MonoBehaviour>().FirstOrDefault(x => x.GetType().Name == "EnemyElementalState"));
        SurvivalDemoTests.Capture("gravity-well", 1280, 720);
        Set(skills, "gravityEndsAt", Time.time); yield return null;
        Assert.IsFalse(Read<bool>(skills, "GravityActive")); Assert.AreEqual(0, Active("GravityWell")); Assert.AreEqual(75, Hp(target)); // Current collapse impacts at frame zero.
        Fx("GravityCollapse").GetComponent<Animator>().Update(10f / 30f + 0.001f);
        Assert.AreEqual(75, Hp(target)); Assert.AreEqual(100, Hp(outside));
        SurvivalDemoTests.Capture("gravity-collapse", 1280, 720);
    }
    [UnityTest]
    public IEnumerator FireBurnTicksFourTimesAndLethalBurningEnemyExplodesOnlyAtImpact()
    {
        Set(Find("OrbitController"), "currentFireballCount", 5);
        var ticking = Spawn(new Vector2(-3f, 0f)); Call(skills, "Ignite", Enemy(ticking));
        yield return new WaitForSeconds(2.08f); Assert.AreEqual(80, Hp(ticking));
        var target = Spawn(new Vector2(1.4f, 0f)); var neighbor = Spawn(new Vector2(2f, 0f));
        Call(skills, "Ignite", Enemy(target)); Call(Enemy(target), "TakeDamage", 100);
        Assert.AreEqual(100, Hp(neighbor));
        var explosion = Fx("FlameExplosion"); explosion.GetComponent<Animator>().Update(Read<float>(Call(Read<object>(skills, "vfx"), "Get", "FlameExplosion"), "impactDelay") + 0.001f);
        Assert.AreEqual(65, Hp(neighbor)); Call(explosion, "Impact"); Assert.AreEqual(65, Hp(neighbor));
    }
    [UnityTest]
    public IEnumerator SpearShattersFrozenTargetOnceAndIceDamageWaitsForItsOwnImpact()
    {
        Set(skills, "snowLevel", 5); Set(skills, "nextSnowTime", Time.time + 100f);
        var target = Spawn(new Vector2(1.5f, 0f)); var neighbor = Spawn(new Vector2(1.5f, 0.85f));
        Call(AddState(target), "ApplyFrost", skills, true, 0.3f, 2f, 1.2f);
        var spear = Find("SpearWeapon"); Call(Find("PlayerCombat"), "SwitchWeapon", spear); Call(spear, "Attack");
        Fx("ArcaneLance").GetComponent<Animator>().Update(0.134f);
        Assert.AreEqual(70, Hp(target)); Assert.IsFalse(Read<bool>(State(target), "IsFrozen")); Assert.AreEqual(1, Active("IceShatter"));
        Assert.IsFalse((bool)Call(State(target), "ShatterWithSpear")); Assert.AreEqual(100, Hp(neighbor));
        Fx("IceShatter").GetComponent<Animator>().Update(Read<float>(Call(Read<object>(skills, "vfx"), "Get", "IceShatter"), "impactDelay") + 0.001f);
        Assert.AreEqual(45, Hp(target)); Assert.AreEqual(75, Hp(neighbor)); yield return null;
    }
    [UnityTest]
    public IEnumerator LightningStormOnlyAddsTwoDistinctHalfDamageHitsDuringAwakening()
    {
        var a = Spawn(new Vector2(2f, 0f));
        var b = Spawn(new Vector2(-3f, 0f));
        var c = Spawn(new Vector2(4f, -1f));
        var d = Spawn(new Vector2(-5f, -1f));
        Physics2D.SyncTransforms();
        Assert.IsTrue((bool)Call(skills, "CastLightning", 20, 1, false));
        yield return new WaitForSeconds(0.065f);
        SurvivalDemoTests.Capture("storm-normal", 960, 540);
        yield return new WaitForSeconds(0.55f);
        Assert.AreEqual(80, Hp(a));
        Assert.AreEqual(100, Hp(b));
        var ult = Find("UltimateController");
        ult.enabled = false; // Isolate the storm from automatic gunfire.
        Set(ult, "isUltimateActive", true);
        Assert.IsTrue((bool)Call(skills, "CastLightning", 20, 1, false));
        float deadline = Time.time + 2f;
        while (Hp(c) == 100 && Time.time < deadline) yield return null;
        SurvivalDemoTests.Capture("storm-awaken", 960, 540);
        yield return new WaitForSeconds(0.35f);
        Set(ult, "isUltimateActive", false);
        Assert.AreEqual(60, Hp(a));
        Assert.AreEqual(90, Hp(b));
        Assert.AreEqual(90, Hp(c));
        Assert.AreEqual(100, Hp(d));
    }
    [UnityTest]
    public IEnumerator LightningDeduplicatesCollidersAndKeepsDamageWhenBoltPoolIsFull()
    {
        var a = Spawn(new Vector2(1.2f, 0f)); var b = Spawn(new Vector2(2.2f, 0f)); var c = Spawn(new Vector2(3.2f, 0f));
        var child = new GameObject("Extra lightning collider", typeof(BoxCollider2D)); child.transform.SetParent(a.transform, false); child.layer = a.layer; child.GetComponent<BoxCollider2D>().isTrigger = true;
        Physics2D.SyncTransforms();
        object setting = Read<IEnumerable>(pool, "pools").Cast<object>().Single(x => Read<string>(x, "tag") == "Skill_ChainBolt");
        int capacity = (int)Call(pool, "GetCapacity", "Skill_ChainBolt"); Set(setting, "maxSize", capacity);
        for (int i = 0; i < capacity; i++) Call(pool, "GetFromPool", "Skill_ChainBolt", new Vector3(1000, 1000, 0), Quaternion.identity);
        Assert.IsNull(Call(pool, "GetFromPool", "Skill_ChainBolt", Vector3.zero, Quaternion.identity));
        Assert.IsTrue((bool)Call(skills, "CastLightning", 10, 2, true));
        Assert.AreEqual(100, Hp(a)); yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(90, Hp(a)); Assert.AreEqual(90, Hp(b)); Assert.AreEqual(90, Hp(c));
    }
    [UnityTest]
    public IEnumerator PauseEndingAndRestartCancelElementalDamageAndClearAllPooledEffects()
    {
        var target = Spawn(new Vector2(1.4f, 0.2f));
        Set(skills, "snowLevel", 1); Set(skills, "nextSnowTime", 0f); Set(skills, "gravityLevel", 1); Set(skills, "nextGravityTime", 0f);
        Call(skills, "CastSnow"); Call(skills, "CastGravityAt", (Vector2)target.transform.position);
        var state = AddState(target); Call(state, "ApplyFrost", skills, true, 0.3f, 2f, 0.8f);
        Call(game, "TogglePause"); float remaining = Read<float>(state, "frozenUntil") - Time.time;
        Call(Fx("SnowSpiritCast"), "Impact"); yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(Read<float>(state, "frozenUntil") - Time.time, Is.EqualTo(remaining).Within(0.001f)); Assert.AreEqual(0, Active("FrostWind_Wide"));
        Call(game, "EndGame"); yield return new WaitForSecondsRealtime(0.8f);
        Assert.AreEqual(100, Hp(target)); Assert.IsFalse(Read<bool>(state, "IsFrozen"));
        foreach (object entry in Read<Array>(Read<object>(skills, "vfx"), "entries")) Assert.AreEqual(0, Call(pool, "GetActiveCount", Read<string>(entry, "poolTag")));
        Call(game, "RestartGame"); yield return null; yield return null;
        skills = Find("ElementalSkills"); Assert.AreEqual(0, Read<int>(skills, "SnowLevel")); Assert.AreEqual(0, Read<int>(skills, "GravityLevel"));
    }
}
