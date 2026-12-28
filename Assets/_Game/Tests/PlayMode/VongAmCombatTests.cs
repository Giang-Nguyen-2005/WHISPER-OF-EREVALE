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
public class VongAmCombatTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private MonoBehaviour game, combo, player, pool, combat;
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
    private static MonoBehaviour Enemy(GameObject obj) => obj.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "MeleeEnemy" || c.GetType().Name == "RangedEnemy");
    private static MonoBehaviour Mark(GameObject obj) => obj.GetComponents<MonoBehaviour>().FirstOrDefault(c => c.GetType().Name == "ResonanceMark");
    private static int Hp(GameObject obj) => Read<int>(Enemy(obj), "CurrentHealth");
    private static MonoBehaviour ActiveBurst() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
        .First(c => c.GetType().Name == "VongAmEffect" && c.name.StartsWith("ResonanceBurst"));
    private static MonoBehaviour ActiveLance() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
        .First(c => c.GetType().Name == "VongAmEffect" && c.name.StartsWith("ArcaneLance"));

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
        Call(game, "BeginRun");
        ErevaleTestEnvironment.OfferOnly("03");
        var cards = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Where(x => x.GetType().Name == "UpgradeUI" && x.gameObject.activeInHierarchy)
            .ToArray();
        var card = cards.FirstOrDefault(x => new[] { "01", "02", "03" }.Contains(Read<string>(Read<object>(x, "upgradeData"), "upgradeID"))) ?? cards.First();
        Call(card, "OnClickUpgrade");
        yield return null;
        player = Find("PlayerManager");
        combo = Find("VongAmCombat");
        pool = Find("ObjectPooler");
        combat = Find("PlayerCombat");
        Set(Find("SmiteController"), "isUnlocked", false);
        Set(Find("OrbitController"), "currentFireballCount", 0);
        Set(Find("ElementalSkills"), "snowLevel", 0);
        Set(Find("ElementalSkills"), "gravityLevel", 0);
        foreach (var fire in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.GetType().Name == "FireballDamage")) fire.gameObject.SetActive(false);
        Find("EnemySpawner").enabled = false;
        Find("InputHandler").enabled = false;
        Set(Find("ExperienceManager"), "experienceToNextLevel", 1000000);
        Set(combat, "bonusDamage", 0); Set(combat, "bonusDamagePercent", 0f);
        Set(combat, "bonusFireRate", 0f);
        Set(Find("PlayerMovement"), "bonusSpeed", 0f);
        // These tests exercise the retained Arcane Lance v1 path; Suite/ascension
        // has separate contracts and must not silently change the fixture.
        var legacySpear = Find("SpearWeapon");
        Set(legacySpear, "useAscension", false); Set(legacySpear, "useSpearSuiteV2", false);
        Set(legacySpear, "lanceImpactDelay", 4f / 30f); Set(legacySpear, "lanceDuration", 0.4f);
        Set(legacySpear, "sizeSpearHitbox", new Vector2(2.3f, 0.55f)); Set(legacySpear, "attackOffset", 1.05f);
        Aim(Vector2.right);
        Assert.AreEqual("Playing", Read<object>(game, "State").ToString());
    }

    private void Aim(Vector2 direction)
    {
        Set(Find("PlayerMovement"), "lastDirection", direction);
        Set(Find("InputHandler"), "mouseWorldPosition", (Vector2)player.transform.position + direction * 10f);
        Set(Find("InputHandler"), "moveInput", Vector2.zero);
    }
    private GameObject Spawn(Vector2 offset, string tag = "SlimeWater")
    {
        var obj = (GameObject)Call(pool, "GetFromPool", tag, player.transform.position + (Vector3)offset, Quaternion.identity);
        Enemy(obj).enabled = false;
        Physics2D.SyncTransforms();
        return obj;
    }
    private void Detonate(GameObject obj)
    {
        Call(combo, "ApplyMark", Enemy(obj));
        Assert.IsTrue((bool)Call(combo, "TryDetonate", Enemy(obj)));
    }

    [UnityTest]
    public IEnumerator GunProjectileMarksOnlySurvivorsAndDeathClearsMark()
    {
        var target = Spawn(new Vector2(1f, 0f));
        var gun = Find("GunWeapon");
        Call(gun, "Attack");
        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(50, Hp(target));
        Assert.IsTrue(Read<bool>(Mark(target), "IsMarked"));
        Assert.AreEqual(1, Read<int>(combo, "MarkedEnemyCount"));
        yield return new WaitForSeconds(0.35f);
        Call(gun, "Attack");
        yield return new WaitForSeconds(0.15f);
        Assert.IsTrue(Read<bool>(Enemy(target), "IsDead"));
        Assert.IsFalse(Read<bool>(Mark(target), "IsMarked"));
        Assert.AreEqual(0, Read<int>(combo, "MarkedEnemyCount"));
    }

    [UnityTest]
    public IEnumerator MarkRefreshesExpiresAndReleasesItsVisual()
    {
        Set(combo, "markDuration", 0.3f);
        var target = Spawn(new Vector2(3f, 0f));
        Call(combo, "ApplyMark", Enemy(target));
        yield return new WaitForSeconds(0.15f);
        Call(combo, "ApplyMark", Enemy(target));
        Assert.AreEqual(1, Call(pool, "GetActiveCount", "VongAmMark"));
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(Read<bool>(Mark(target), "IsMarked"));
        yield return new WaitForSeconds(0.15f);
        Assert.IsFalse(Read<bool>(Mark(target), "IsMarked"));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmMark"));
    }

    [UnityTest]
    public IEnumerator SpearHitsOnceAtReachInEightDirectionsAndPushSurvivesAiUpdate()
    {
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        foreach (Vector2 direction in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down,
            new Vector2(1, 1).normalized, new Vector2(-1, 1).normalized, new Vector2(-1, -1).normalized, new Vector2(1, -1).normalized })
        {
            Aim(direction);
            var target = Spawn(direction * 1.85f);
            var enemy = Enemy(target);
            enemy.enabled = true;
            Call(enemy, "SetTarget", player.transform);
            Set(spear, "nextAttackTime", 0f);
            Call(spear, "Attack");
            Call(spear, "OnAnimationAttackEvent");
            Call(spear, "OnAnimationAttackEvent");
            Assert.AreEqual(100, Hp(target), "Character animation callbacks must not deal damage before lance f4.");
            ActiveLance().GetComponent<Animator>().Update(4f / 30f + 0.001f);
            Assert.AreEqual(70, Hp(target), "One swing should apply one hit, including duplicate animation callbacks.");
            Vector3 before = target.transform.position;
            yield return new WaitForSeconds(0.1f);
            Assert.That(Vector2.Dot((Vector2)(target.transform.position - before), direction), Is.GreaterThan(0.08f));
            yield return new WaitForSeconds(0.15f);
            Assert.IsFalse(Read<bool>(enemy, "IsPushed"));
            target.SetActive(false);
        }
    }

    [UnityTest]
    public IEnumerator SpearConsumesBeforeLethalHitAndBurstDamagesNeighboursAtImpactOnce()
    {
        var target = Spawn(new Vector2(1.1f, 0f));
        var neighbour = Spawn(new Vector2(1.1f, 0.85f));
        Set(Enemy(target), "currentHealth", 20);
        Call(combo, "ApplyMark", Enemy(target));
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        Call(spear, "Attack");
        Call(spear, "OnAnimationAttackEvent");
        Assert.AreEqual(20, Hp(target), "The lance must wait for f4.");
        yield return new WaitForSeconds(Read<float>(spear, "lanceImpactDelay") + 0.03f);
        Assert.IsTrue(Read<bool>(Enemy(target), "IsDead"));
        Assert.AreEqual(100, Hp(neighbour), "AoE must wait for the imported impact event.");
        Assert.AreEqual(0, Read<int>(combo, "MarkedEnemyCount"));
        var burst = ActiveBurst();
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        Assert.AreEqual(65, Hp(neighbour));
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"));
        Call(burst, "Impact");
        Call(burst, "Impact");
        Assert.AreEqual(65, Hp(neighbour));
    }

    [UnityTest]
    public IEnumerator GuardBlocksOneHitAndCooldownSurvivesWeaponSwitch()
    {
        Detonate(Spawn(new Vector2(4f, 0f)));
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        var health = Find("PlayerHealth");
        int hp = Read<int>(health, "CurrentHealth");
        Call(health, "TakeDamage", 10);
        Assert.AreEqual(hp, Read<int>(health, "CurrentHealth"));
        Assert.IsFalse(Read<bool>(combo, "IsGuardActive"));
        Assert.AreEqual(1, Call(pool, "GetActiveCount", "VongAmGuardBreak"));
        Call(health, "TakeDamage", 10);
        Assert.AreEqual(hp, Read<int>(health, "CurrentHealth"));
        Call(combat, "SwitchWeapon", Find("SpearWeapon"));
        Call(combat, "SwitchWeapon", Find("GunWeapon"));
        Assert.That(Read<float>(combo, "GuardCooldownRemaining"), Is.GreaterThan(2f));
        yield return new WaitForSeconds(0.55f);
        Call(health, "TakeDamage", 10);
        Assert.AreEqual(hp - 10, Read<int>(health, "CurrentHealth"));
        Detonate(Spawn(new Vector2(6f, 0f)));
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        Assert.IsFalse(Read<bool>(combo, "IsGuardActive"));
    }

    [UnityTest]
    public IEnumerator GuardExpiresAndOffscreenBurstStillResolves()
    {
        Detonate(Spawn(new Vector2(1000f, 0f)));
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"));
        yield return new WaitForSeconds(0.85f);
        Assert.IsFalse(Read<bool>(combo, "IsGuardActive"));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmGuard"));
        var health = Find("PlayerHealth");
        int before = Read<int>(health, "CurrentHealth");
        Call(health, "TakeDamage", 10);
        Assert.AreEqual(before - 10, Read<int>(health, "CurrentHealth"));
    }

    [UnityTest]
    public IEnumerator FullVisualPoolDoesNotRemoveBurstDamageOrGuard()
    {
        for (int i = 0; i < 64; i++)
            Assert.IsNotNull(Call(pool, "GetFromPool", "VongAmBurst", new Vector3(2000 + i * 4, 2000, 0), Quaternion.identity));
        Assert.AreEqual(64, Call(pool, "GetActiveCount", "VongAmBurst"));
        var target = Spawn(new Vector2(4f, 0f));
        Detonate(target);
        Assert.AreEqual(64, Call(pool, "GetCapacity", "VongAmBurst"));
        Assert.AreEqual(100, Hp(target));
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        Assert.AreEqual(65, Hp(target));
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"));
    }

    [UnityTest]
    public IEnumerator PauseFreezesMarkAndGuardAndDefersAnImpactEvent()
    {
        var target = Spawn(new Vector2(4f, 0f));
        var marked = Spawn(new Vector2(-3f, 0f));
        Call(combo, "ApplyMark", Enemy(marked));
        Detonate(target);
        var burst = ActiveBurst();
        Call(game, "TogglePause");
        float lifetime = Read<float>(Mark(marked), "RemainingTime");
        Call(burst, "Impact");
        Call(burst, "Complete"); // A completion arriving while paused must retain the deferred hit.
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual(100, Hp(target));
        Assert.That(Read<float>(Mark(marked), "RemainingTime"), Is.EqualTo(lifetime).Within(0.001f));
        Call(game, "TogglePause");
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        Assert.AreEqual(65, Hp(target));
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"));
        Call(game, "TogglePause");
        float guard = Read<float>(combo, "GuardRemaining");
        float cooldown = Read<float>(combo, "GuardCooldownRemaining");
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(Read<float>(combo, "GuardRemaining"), Is.EqualTo(guard).Within(0.001f));
        Assert.That(Read<float>(combo, "GuardCooldownRemaining"), Is.EqualTo(cooldown).Within(0.001f));
        Call(game, "TogglePause");
    }

    [UnityTest]
    public IEnumerator ReusedEnemyAndProjectileLosePreviousMarkState()
    {
        var seed = Spawn(new Vector2(1500, 1500)); seed.SetActive(false);
        int count = (int)Call(pool, "GetCapacity", "SlimeWater");
        var enemies = new List<GameObject>();
        for (int i = 0; i < count; i++) enemies.Add(Spawn(new Vector2(1000 + i * 4, 1000)));
        GameObject first = enemies[0];
        Call(combo, "ApplyMark", Enemy(first));
        Call(Enemy(first), "TakeDamage", 99999);
        first.SetActive(false);
        var reused = (GameObject)Call(pool, "GetFromPool", "SlimeWater", new Vector3(1000, 1000, 0), Quaternion.identity);
        Assert.AreSame(first, reused);
        Assert.IsFalse(Read<bool>(Mark(reused), "IsMarked"));
        Assert.AreEqual(0, Read<int>(combo, "MarkedEnemyCount"));

        var seedBullet = (GameObject)Call(pool, "GetFromPool", "Blue_Bullet", new Vector3(3000, 3000, 0), Quaternion.identity); seedBullet.SetActive(false);
        count = (int)Call(pool, "GetCapacity", "Blue_Bullet");
        GameObject projectile = null;
        for (int i = 0; i < count; i++)
        {
            var obj = (GameObject)Call(pool, "GetFromPool", "Blue_Bullet", new Vector3(2000 + i * 4, 1000, 0), Quaternion.identity);
            if (projectile == null) projectile = obj;
        }
        MonoBehaviour bullet = projectile.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "Bullet");
        LayerMask ignore = LayerMask.GetMask("Player");
        Call(bullet, "Init", 50f, 0f, ignore, 10f, null, combo);
        projectile.SetActive(false);
        Assert.AreSame(projectile, Call(pool, "GetFromPool", "Blue_Bullet", new Vector3(2000, 1000, 0), Quaternion.identity));
        Call(bullet, "Init", 10f, 0f, ignore, 10f, null, null);
        Call(bullet, "OnTriggerEnter2D", reused.GetComponent<Collider2D>());
        Assert.AreEqual(90, Hp(reused));
        Assert.IsFalse(Read<bool>(Mark(reused), "IsMarked"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator EndingBeforeImpactCancelsDamageAndReleasesMarks()
    {
        var target = Spawn(new Vector2(4f, 0f));
        Call(combo, "ApplyMark", Enemy(Spawn(new Vector2(-4f, 0f))));
        Detonate(target);
        var burst = ActiveBurst();
        Call(game, "TogglePause");
        Call(burst, "Impact");
        Call(burst, "Complete");
        Call(game, "EndGame");
        Assert.AreEqual(0, Read<int>(combo, "MarkedEnemyCount"));
        yield return new WaitForSecondsRealtime(0.8f);
        Assert.AreEqual(100, Hp(target));
        Assert.IsFalse(Read<bool>(combo, "IsGuardActive"));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmMark"));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmBurst"));
    }

    [UnityTest]
    public IEnumerator RestartDuringGuardResetsEffectsAndCooldown()
    {
        Call(combo, "ApplyMark", Enemy(Spawn(new Vector2(-3f, 0f))));
        Detonate(Spawn(new Vector2(3f, 0f)));
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.04f);
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"));
        Call(game, "RestartGame");
        yield return null;
        yield return null;
        combo = Find("VongAmCombat");
        pool = Find("ObjectPooler");
        Assert.IsFalse(Read<bool>(combo, "IsGuardActive"));
        Assert.AreEqual(0f, Read<float>(combo, "GuardCooldownRemaining"));
        Assert.AreEqual(0, Read<int>(combo, "MarkedEnemyCount"));
        foreach (string tag in new[] { "VongAmMark", "VongAmBurst", "VongAmGuard", "VongAmGuardBreak" })
            Assert.AreEqual(0, Call(pool, "GetActiveCount", tag));
    }

    [UnityTest]
    public IEnumerator ImportedClipsHaveCorrectDurationEventsAndPooledPlaybackRestarts()
    {
        foreach (var spec in new[] { ("VongAmMark", 8f / 12f, true), ("VongAmBurst", 8f / 24f, false), ("VongAmGuard", 8f / 12f, true), ("VongAmGuardBreak", 6f / 24f, false) })
        {
            var obj = (GameObject)Call(pool, "GetFromPool", spec.Item1, new Vector3(1000, 1000, 0), Quaternion.identity);
            AnimationClip clip = obj.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single();
            Assert.That(clip.length, Is.EqualTo(spec.Item2).Within(0.0001f));
            Assert.AreEqual(spec.Item3, clip.isLooping);
            Assert.AreEqual(32f, obj.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit);
            if (spec.Item1 == "VongAmBurst")
                Assert.That(clip.events.Single(e => e.functionName == "Impact").time, Is.EqualTo(2f / 24f).Within(0.0001f));
            obj.SetActive(false);
        }
        var loop = (GameObject)Call(pool, "GetFromPool", "VongAmGuard", player.transform.position, Quaternion.identity);
        var fx = loop.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "VongAmEffect");
        Call(fx, "Play", null, null, Vector3.zero);
        yield return new WaitForSeconds(0.2f);
        Assert.AreNotEqual("GuardLoop_00", loop.GetComponent<SpriteRenderer>().sprite.name);
        Call(fx, "Release");
        Assert.AreSame(loop, Call(pool, "GetFromPool", "VongAmGuard", player.transform.position, Quaternion.identity));
        Call(fx, "Play", null, null, Vector3.zero);
        Assert.AreEqual("GuardLoop_00", loop.GetComponent<SpriteRenderer>().sprite.name);
        Call(fx, "Release");
    }

    [UnityTest]
    public IEnumerator ArcaneLayersStayAlignedAndDealDamageOnlyAtFrameFour()
    {
        var target = Spawn(new Vector2(1.85f, 0f));
        var far = Spawn(new Vector2(2.8f, 0f));
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        Call(spear, "Attack");
        var fx = ActiveLance();
        var animator = fx.GetComponent<Animator>();
        var clip = animator.runtimeAnimatorController.animationClips.Single();
        Assert.That(clip.length, Is.EqualTo(0.4f).Within(0.0001f));
        Assert.That(clip.events.Single(e => e.functionName == "Impact").time, Is.EqualTo(4f / 30f).Within(0.0001f));
        var core = fx.GetComponent<SpriteRenderer>();
        var glow = fx.transform.Find("Glow").GetComponent<SpriteRenderer>();
        Assert.AreEqual(FilterMode.Point, core.sprite.texture.filterMode);
        Assert.AreEqual(FilterMode.Bilinear, glow.sprite.texture.filterMode);
        Assert.AreEqual("Erevale/ArcaneLanceGlow", glow.sharedMaterial.shader.name);
        Assert.IsTrue(glow.sharedMaterial.shader.isSupported);
        Assert.AreEqual(new Vector2(48f, 48f), core.sprite.pivot);
        Assert.AreEqual(core.sprite.pivot, glow.sprite.pivot);
        Assert.AreEqual(new Vector2(160f, 96f), core.sprite.rect.size);
        animator.Update(0.12f);
        Call(spear, "OnAnimationAttackEvent");
        Assert.AreEqual(100, Hp(target));
        animator.Update(0.014f);
        Assert.AreEqual("Lance_Core_04", core.sprite.name);
        Assert.AreEqual("Lance_Glow_04", glow.sprite.name);
        Assert.AreEqual(70, Hp(target));
        Assert.AreEqual(100, Hp(far));
        Call(fx, "Impact");
        Call(spear, "OnAnimationAttackEvent");
        Assert.AreEqual(70, Hp(target));
        animator.Update(0.38f - 0.134f);
        Assert.AreEqual("Lance_Core_11", core.sprite.name);
        Assert.AreEqual("Lance_Glow_11", glow.sprite.name);
        animator.Update(0.04f);
        Assert.IsFalse(fx.gameObject.activeSelf);
        var body = player.transform.Find("Visuals").GetComponent<Animator>();
        var overrides = body.runtimeAnimatorController as AnimatorOverrideController;
        Assert.IsNotNull(overrides);
        var attackClips = overrides.animationClips.Where(c => c.name.StartsWith("Arcane_Attack_Spear_")).ToArray();
        Assert.AreEqual(8, attackClips.Length);
        foreach (var attack in attackClips)
        {
            Assert.IsFalse(attack.isLooping);
            Assert.That(attack.length, Is.EqualTo(20f / 30f).Within(0.0001f));
            Assert.IsEmpty(attack.events, "Only the VFX owns damage timing.");
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator ArcanePauseFreezesImpactAndSwitchCancelsPendingHit()
    {
        var target = Spawn(new Vector2(1.5f, 0f));
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        Call(spear, "Attack");
        yield return new WaitForSeconds(0.04f);
        Call(game, "TogglePause");
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual(100, Hp(target));
        Assert.IsTrue(ActiveLance().gameObject.activeSelf);
        Call(game, "TogglePause");
        yield return new WaitForSeconds(0.14f);
        Assert.AreEqual(70, Hp(target));
        Set(spear, "nextAttackTime", 0f);
        Call(spear, "Attack");
        Call(combat, "SwitchWeapon", Find("GunWeapon"));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmLance"));
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(70, Hp(target));
    }

    [UnityTest]
    public IEnumerator ArcaneFullPoolRetainsDelayedDamageAndFallbackCanBeCancelled()
    {
        for (int i = 0; i < 4; i++)
            Assert.IsNotNull(Call(pool, "GetFromPool", "VongAmLance", new Vector3(1000, 1000, 0), Quaternion.identity));
        var target = Spawn(new Vector2(1.5f, 0f));
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        Call(spear, "Attack");
        Assert.IsNull(Read<object>(spear, "activeLance"));
        Assert.AreEqual(100, Hp(target));
        yield return new WaitForSeconds(0.17f);
        Assert.AreEqual(70, Hp(target));
        Set(spear, "nextAttackTime", 0f);
        Call(spear, "Attack");
        Call(combat, "SwitchWeapon", Find("GunWeapon"));
        yield return new WaitForSeconds(0.17f);
        Assert.AreEqual(70, Hp(target));
    }

    [UnityTest]
    public IEnumerator ArcaneDirectionIsLockedAndEndingCancelsPendingHit()
    {
        var right = Spawn(new Vector2(1.85f, 0f));
        var up = Spawn(new Vector2(0f, 1.85f));
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        Call(spear, "Attack");
        Aim(Vector2.up);
        Assert.AreEqual(Vector2.right, Read<Vector2>(spear, "ThrustDirection"));
        yield return new WaitForSeconds(0.17f);
        Assert.AreEqual(70, Hp(right));
        Assert.AreEqual(100, Hp(up));
        Set(spear, "nextAttackTime", 0f);
        Call(spear, "Attack");
        Call(game, "EndGame");
        yield return new WaitForSecondsRealtime(0.8f);
        Assert.AreEqual(100, Hp(up));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmLance"));
        Assert.IsFalse(Read<bool>(spear, "IsArcaneThrustActive"));
    }

    [UnityTest]
    public IEnumerator CaptureMarkedEnemySpearBurstAndGuardInTheRealScene()
    {
        var target = Spawn(new Vector2(1.1f, 0f));
        Call(combo, "ApplyMark", Enemy(target));
        Call(combo, "ApplyMark", Enemy(Spawn(new Vector2(-2f, 1f), "Vampire")));
        yield return new WaitForSeconds(0.1f);
        SurvivalDemoTests.Capture("vongam-mark", 1280, 720);
        var spear = Find("SpearWeapon");
        Call(combat, "SwitchWeapon", spear);
        Call(spear, "Attack");
        Call(spear, "OnAnimationAttackEvent");
        yield return new WaitForSeconds(0.14f);
        SurvivalDemoTests.Capture("vongam-spear-reach", 1280, 720);
        yield return new WaitForSeconds(Read<float>(combo, "impactDelay") + 0.02f);
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"));
        SurvivalDemoTests.Capture("vongam-burst-guard", 1280, 720);
        SurvivalDemoTests.Capture("vongam-burst-guard-small", 960, 540);
        Call(Find("PlayerHealth"), "TakeDamage", 10);
        yield return new WaitForSeconds(0.1f);
        SurvivalDemoTests.Capture("vongam-guard-break", 1280, 720);
    }

    [UnityTest]
    public IEnumerator MouseCombatPrioritisesSpearThenResumesHeldGunWithoutRefillingAmmo()
    {
        var gun = Find("GunWeapon");
        var spear = Find("SpearWeapon");
        var target = Spawn(new Vector2(1.5f, 0f));
        int ammo = Read<int>(gun, "CurrentAmmo");
        Assert.IsTrue(Read<bool>(combat, "UsesMouseCombat"));
        Call(combat, "HandleMouseCombat", true, true, false);
        Assert.AreSame(spear, Read<object>(combat, "currentWeapon"));
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"), "RMB wins when both buttons arrive together.");
        Assert.IsTrue(Read<bool>(combat, "IsQuickThrustActive"));
        yield return new WaitForSeconds(0.18f);
        Assert.AreEqual(70, Hp(target));
        Call(combat, "HandleMouseCombat", true, true, false);
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"), "No gun shots during the 0.4-second thrust.");
        Assert.That(Read<float>(combat, "SecondaryCooldownRemaining"), Is.InRange(2.7f, 2.9f));
        yield return new WaitForSeconds(0.27f);
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Call(combat, "HandleMouseCombat", true, true, false);
        Assert.AreEqual(ammo - 1, Read<int>(gun, "CurrentAmmo"), "A rejected RMB must still allow held LMB to fire.");
        Assert.IsFalse(Read<bool>(combat, "IsQuickThrustActive"));
    }

    [UnityTest]
    public IEnumerator MouseCombatUiPauseAndNumberKeysDoNotStartAttacksOrResetCooldown()
    {
        var gun = Find("GunWeapon");
        var spear = Find("SpearWeapon");
        int ammo = Read<int>(gun, "CurrentAmmo");
        Call(combat, "HandleMouseCombat", true, true, true);
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"));
        Assert.AreEqual(0f, Read<float>(combat, "SecondaryCooldownRemaining"));
        Set(Find("InputHandler"), "isWeapon2KeyDown", true);
        yield return null;
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Call(combat, "HandleMouseCombat", false, true, false);
        float remaining = Read<float>(combat, "SecondaryCooldownRemaining");
        Call(game, "TogglePause");
        Call(combat, "HandleMouseCombat", true, true, false);
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(Read<float>(combat, "SecondaryCooldownRemaining"), Is.EqualTo(remaining).Within(0.001f));
        Assert.AreSame(spear, Read<object>(combat, "currentWeapon"));
        Call(game, "TogglePause");
        yield return new WaitForSeconds(0.45f);
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Call(combat, "SwitchWeapon", spear);
        Call(combat, "SwitchWeapon", gun);
        Call(combat, "HandleMouseCombat", false, true, false);
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Assert.That(Read<float>(combat, "SecondaryCooldownRemaining"), Is.GreaterThan(2f));
        Set(spear, "nextAttackTime", Time.time + 0.1f);
        yield return new WaitForSeconds(0.12f);
        Call(combat, "HandleMouseCombat", false, true, false);
        Assert.IsTrue(Read<bool>(combat, "IsQuickThrustActive"));
    }

    [UnityTest]
    public IEnumerator MouseSpearInterruptsReloadAndGunRestartsReloadAfterRecovery()
    {
        var gun = Find("GunWeapon");
        Set(gun, "currentAmmo", 0);
        Call(combat, "HandleMouseCombat", true, false, false);
        Assert.IsTrue(Read<bool>(gun, "IsReloading"));
        Call(combat, "HandleMouseCombat", true, true, false);
        Assert.IsFalse(Read<bool>(gun, "IsReloading"));
        yield return new WaitForSeconds(0.45f);
        Call(combat, "HandleMouseCombat", true, false, false);
        Assert.AreEqual(0, Read<int>(gun, "CurrentAmmo"));
        Assert.IsTrue(Read<bool>(gun, "IsReloading"));
        yield return new WaitForSeconds(1.4f);
        Assert.AreEqual(Read<int>(gun, "MagazineSize"), Read<int>(gun, "CurrentAmmo"));
    }

    [UnityTest]
    public IEnumerator AwakeningDuringMouseThrustCancelsHitAndAlwaysRestoresGun()
    {
        var target = Spawn(new Vector2(1.5f, 0f));
        var gun = Find("GunWeapon");
        var ultimate = Find("UltimateController");
        int ammo = Read<int>(gun, "CurrentAmmo");
        Call(combat, "HandleMouseCombat", false, true, false);
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        Assert.IsFalse(Read<bool>(combat, "IsQuickThrustActive"));
        Assert.AreEqual(0, Call(pool, "GetActiveCount", "VongAmLance"));
        Call(combat, "HandleMouseCombat", true, true, false);
        Assert.IsNull(Read<object>(combat, "currentWeapon"));
        // Prevent automatic ultimate bullets from obscuring whether the cancelled spear hit.
        Set(ultimate, "fireTimer", 100f);
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(100, Hp(target));
        Call(ultimate, "CancelUltimate");
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Assert.AreEqual(ammo, Read<int>(gun, "CurrentAmmo"));
        Assert.That(Read<float>(combat, "SecondaryCooldownRemaining"), Is.GreaterThan(2.7f));
    }
}
