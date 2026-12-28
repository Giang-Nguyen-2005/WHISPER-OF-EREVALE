using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The Space dash lance: one button that moves, protects, passes through enemies and thrusts.
[Category("Portfolio")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class DashLanceTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const float Impact = 0.45f; // The lance hit and the burst it triggers are both over by then.
    private MonoBehaviour player, movement, health, combat, combo, pool, input;
    private Collider2D body;
    private int enemyMask;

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
    private static MonoBehaviour Enemy(GameObject obj) => obj.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "MeleeEnemy");
    private static int Hp(GameObject obj) => Read<int>(Enemy(obj), "CurrentHealth");

    private bool Dash() => (bool)Call(movement, "TryDash");
    private bool Dashing => Read<bool>(movement, "isDashing");
    private int PlayerHp => Read<int>(health, "CurrentHealth");
    private void Hurt() => Call(health, "TakeDamage", 5);
    private void Aim(Vector2 direction)
    {
        Set(movement, "lastDirection", direction);
        Set(input, "mouseWorldPosition", (Vector2)player.transform.position + direction * 100f);
    }
    private GameObject Spawn(Vector2 offset)
    {
        var obj = (GameObject)Call(pool, "GetFromPool", "SlimeWater", player.transform.position + (Vector3)offset, Quaternion.identity);
        Enemy(obj).enabled = false;
        Physics2D.SyncTransforms();
        return obj;
    }
    private IEnumerator FinishDash()
    {
        for (int step = 0; step < 100 && Dashing; step++) yield return new WaitForFixedUpdate();
        Assert.IsFalse(Dashing, "The dash never ended.");
    }

    [UnitySetUp]
    public IEnumerator Load()
    {
        yield return new VongAmCombatTests().LoadDemo();
        player = Find("PlayerManager"); movement = Find("PlayerMovement"); health = Find("PlayerHealth");
        combat = Find("PlayerCombat"); combo = Find("VongAmCombat"); pool = Find("ObjectPooler"); input = Find("InputHandler");
        body = player.GetComponent<Collider2D>();
        enemyMask = Read<LayerMask>(Find("ElementalSkills"), "enemyLayer").value;
        Assert.AreNotEqual(0, enemyMask);
        // The lance the stages ship with: level 0 of the ascension path, 60 damage and 3 units of reach.
        var spear = Find("SpearWeapon");
        Set(spear, "useAscension", true); Set(spear, "useSpearSuiteV2", true); Set(spear, "ascensionLevel", 0);
        Aim(Vector2.right);
    }

    [TearDown]
    public void Restore() { Time.timeScale = 1f; ErevaleTestEnvironment.ResetControls(); }

    [UnityTest]
    public IEnumerator DashBlocksDamageUntilTheGraceEndsAndKeepsTheGuard()
    {
        int hp = PlayerHp;
        Set(combo, "guardLeft", 5f);
        Assert.IsTrue(Dash());
        Hurt();
        yield return new WaitForFixedUpdate();
        Hurt();
        yield return FinishDash();
        Hurt();
        Assert.AreEqual(hp, PlayerHp, "The dash and its grace must block every hit.");
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive"), "A blocked hit during the dash must not spend the Echo guard.");
        yield return new WaitForSeconds(0.15f);
        Assert.IsFalse(Read<bool>(movement, "IsInvulnerable"));
        Set(combo, "guardLeft", 0f);
        Hurt();
        Assert.AreEqual(hp - 5, PlayerHp, "Damage must work again after the grace.");
    }

    [UnityTest]
    public IEnumerator DashPassesThroughAnEnemyAndRestoresCollision()
    {
        LayerMask before = 1 << LayerMask.NameToLayer("UI");
        body.excludeLayers = before;
        var enemy = Spawn(new Vector2(1.2f, 0f));
        float start = player.transform.position.x;
        Assert.IsTrue(Dash());
        Assert.AreEqual(before.value | enemyMask, body.excludeLayers.value);
        yield return FinishDash();
        Assert.That(player.transform.position.x - start, Is.EqualTo(2.5f).Within(0.1f), "The enemy must not shorten the dash.");
        Assert.Less(enemy.transform.position.x, player.transform.position.x);
        Assert.AreEqual(before.value, body.excludeLayers.value, "The previous collision mask must come back.");
    }

    [UnityTest]
    public IEnumerator DashIsStillBlockedByWalls()
    {
        var wall = new GameObject("Test wall", typeof(BoxCollider2D));
        try
        {
            wall.transform.position = player.transform.position + Vector3.right * 1.5f;
            wall.GetComponent<BoxCollider2D>().size = new Vector2(0.4f, 4f);
            Physics2D.SyncTransforms();
            Assert.IsTrue(Dash());
            yield return FinishDash();
            Assert.Less(player.transform.position.x, wall.transform.position.x);
        }
        finally { Object.Destroy(wall); }
    }

    [UnityTest]
    public IEnumerator StoppingOrDisablingMidDashRestoresCollisionAndDamage()
    {
        int before = body.excludeLayers.value, hp = PlayerHp;
        Assert.IsTrue(Dash());
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(Dashing);
        Call(movement, "StopMovement");
        Assert.IsFalse(Dashing);
        Assert.AreEqual(before, body.excludeLayers.value);
        Hurt();
        Assert.AreEqual(hp - 5, PlayerHp, "An interrupted dash must not leave the player invulnerable.");

        Set(movement, "nextDashTime", 0f);
        Assert.IsTrue(Dash());
        Assert.AreNotEqual(before, body.excludeLayers.value);
        movement.enabled = false;
        Assert.IsFalse(Dashing);
        Assert.AreEqual(before, body.excludeLayers.value);
        movement.enabled = true;
    }

    [UnityTest]
    public IEnumerator DashDetonatesAMarkedEnemyAtTheStartOfItsPath()
    {
        var enemy = Spawn(new Vector2(0.6f, 0f));
        Call(combo, "ApplyMark", Enemy(enemy));
        int detonations = Read<int>(combo, "Detonations");
        Assert.IsTrue(Dash());
        yield return FinishDash();
        Assert.Greater(player.transform.position.x - enemy.transform.position.x, 1.2f, "The enemy must be behind the player when the lance hits.");
        yield return new WaitForSeconds(Impact);
        Assert.AreEqual(detonations + 1, Read<int>(combo, "Detonations"));
        Assert.AreEqual(0, Read<int>(combo, "MarkedEnemyCount"));
        Assert.AreEqual(100 - 60 - 35, Hp(enemy), "One thrust and one burst.");
        Assert.IsTrue(Read<bool>(combo, "IsGuardActive") || Read<float>(combo, "GuardCooldownRemaining") > 0f);
    }

    [UnityTest]
    public IEnumerator EachEnemyIsHitOncePerDash()
    {
        var overlap = Spawn(new Vector2(2.6f, 0f)); // Inside both the travelled path and the reach ahead.
        var ahead = Spawn(new Vector2(4.6f, 0f));
        var behind = Spawn(new Vector2(-1.5f, 0f));
        Assert.IsTrue(Dash());
        yield return new WaitForSeconds(0.8f);
        string state = $"player {player.transform.position}, overlap {overlap.transform.position} hp {Hp(overlap)}, " +
            $"ahead {ahead.transform.position} hp {Hp(ahead)}, behind {behind.transform.position} hp {Hp(behind)}";
        Assert.AreEqual(40, Hp(overlap), state);
        Assert.AreEqual(40, Hp(ahead), state);
        Assert.AreEqual(100, Hp(behind), state);
        Assert.AreSame(Read<object>(combat, "gunWeapon"), Read<object>(combat, "currentWeapon"), "The gun must come back after the thrust.");
    }

    private MonoBehaviour EmptyGunReloading()
    {
        var gun = Find("GunWeapon");
        Set(gun, "currentAmmo", 0);
        Call(combat, "HandleMouseCombat", true, false, false);
        Assert.IsTrue(Read<bool>(gun, "IsReloading"));
        return gun;
    }
    private Animator Body => Read<Animator>(Find("PlayerVisuals"), "playerAnimator");
    private static float ReloadTime(MonoBehaviour gun) => Read<float>(Read<object>(gun, "data"), "reloadTime");

    [UnityTest]
    public IEnumerator ReloadKeepsItsTimeThroughADash()
    {
        var gun = EmptyGunReloading();
        float started = Time.time, expected = ReloadTime(gun);
        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(Dash());
        Assert.IsTrue(Read<bool>(gun, "IsReloading"));
        Assert.IsFalse(Body.GetBool("isReloading"), "The thrust must not fight the reload pose.");
        yield return new WaitForSeconds(0.3f);
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Assert.IsTrue(Body.GetBool("isReloading"), "The reload pose must come back with the gun.");
        Assert.AreEqual(0, Read<int>(gun, "CurrentAmmo"));
        while (Read<bool>(gun, "IsReloading") && Time.time - started < 3f) yield return null;
        Assert.That(Time.time - started, Is.EqualTo(expected).Within(0.1f));
        Assert.AreEqual(Read<int>(gun, "MagazineSize"), Read<int>(gun, "CurrentAmmo"));
        Assert.IsFalse(Body.GetBool("isReloading"));
    }

    [UnityTest]
    public IEnumerator ReloadThatEndsDuringADashRefillsOnceAndUpdatesTheHud()
    {
        var gun = EmptyGunReloading();
        int size = Read<int>(gun, "MagazineSize");
        yield return new WaitForSeconds(ReloadTime(gun) - 0.08f);
        Assert.IsTrue(Read<bool>(gun, "IsReloading"));
        Assert.IsTrue(Dash());
        yield return new WaitForSeconds(0.12f);
        Assert.IsTrue(Dashing);
        Assert.IsFalse(Read<bool>(gun, "IsReloading"));
        Assert.AreEqual(size, Read<int>(gun, "CurrentAmmo"));
        yield return new WaitForSeconds(0.18f);
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Assert.IsFalse(Body.GetBool("isReloading"));
        Assert.AreEqual($"{size} / {size}", Read<string>(Read<object>(Find("InGameHUD"), "ammoText"), "text"));
        Call(combat, "HandleMouseCombat", true, false, false);
        yield return new WaitForSeconds(ReloadTime(gun));
        Assert.AreEqual(size - 1, Read<int>(gun, "CurrentAmmo"), "The magazine must not be refilled a second time.");
    }

    [UnityTest]
    public IEnumerator GunFiresAgainRightAfterTheDashAndTheThrustStillHitsOnce()
    {
        var gun = Find("GunWeapon");
        var spear = Find("SpearWeapon");
        var enemy = Spawn(new Vector2(1.2f, 0f));
        int ammo = Read<int>(gun, "CurrentAmmo");
        float started = Time.time;
        Assert.IsTrue(Dash());
        // Aim away from the enemy, so only the lance can hurt it.
        while (Read<int>(gun, "CurrentAmmo") == ammo && Time.time - started < 2f)
        {
            Assert.IsTrue(!Dashing || Read<object>(combat, "currentWeapon") == (object)spear);
            Aim(Vector2.up);
            Call(combat, "HandleMouseCombat", true, false, false);
            yield return null;
        }
        Assert.Less(Time.time - started, 0.3f);
        Assert.AreEqual(ammo - 1, Read<int>(gun, "CurrentAmmo"));
        Assert.AreEqual(40, Hp(enemy), "The thrust must land before the gun comes back.");
        Assert.IsTrue(Read<MonoBehaviour>(spear, "activeLance").gameObject.activeInHierarchy, "The lance art plays out.");
        yield return null;
        Assert.IsFalse(Body.GetCurrentAnimatorStateInfo(0).IsName("Attack_Spear"), "The gun must not fire from the thrust pose.");
        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(40, Hp(enemy), "One hit per dash.");
        Assert.IsFalse(Body.GetBool("Shoot"));
    }

    [UnityTest]
    public IEnumerator DashDoesNotBypassTheShotInterval()
    {
        var gun = Find("GunWeapon");
        int ammo = Read<int>(gun, "CurrentAmmo");
        float allowed = Time.time + 0.6f;
        Set(gun, "nextAttackTime", allowed);
        Assert.IsTrue(Dash());
        while (Read<int>(gun, "CurrentAmmo") == ammo && Time.time < allowed + 1f)
        {
            Call(combat, "HandleMouseCombat", true, false, false);
            if (Read<int>(gun, "CurrentAmmo") == ammo) yield return null;
        }
        Assert.AreEqual(ammo - 1, Read<int>(gun, "CurrentAmmo"));
        Assert.That(Time.time, Is.InRange(allowed, allowed + 0.1f));
    }

    [UnityTest]
    public IEnumerator DeathDuringADashStopsTheReload()
    {
        var gun = EmptyGunReloading();
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(Dash());
        yield return new WaitForFixedUpdate();
        Assert.AreSame(Find("SpearWeapon"), Read<object>(combat, "currentWeapon"));
        Call(health, "Die"); // The dash blocks damage, so death is forced.
        Assert.IsFalse(Read<bool>(gun, "IsReloading"));
        yield return new WaitForSecondsRealtime(ReloadTime(gun) + 0.1f);
        Assert.AreEqual(0, Read<int>(gun, "CurrentAmmo"));
        Assert.IsFalse(Body.GetBool("isReloading"));
    }

    [UnityTest]
    public IEnumerator AwakeningDuringADashStopsTheReloadAndLeavesNoPose()
    {
        var gun = EmptyGunReloading();
        var ultimate = Find("UltimateController");
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(Dash());
        yield return new WaitForFixedUpdate();
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        Assert.IsFalse(Read<bool>(gun, "IsReloading"));
        Assert.IsFalse(Read<bool>(combat, "IsQuickThrustActive"));
        yield return new WaitForSeconds(0.3f);
        Assert.IsNull(Read<object>(combat, "currentWeapon"));
        Call(ultimate, "CancelUltimate");
        Assert.AreSame(gun, Read<object>(combat, "currentWeapon"));
        Assert.AreEqual(0, Read<int>(gun, "CurrentAmmo"));
        foreach (string pose in new[] { "isReloading", "Shoot" }) Assert.IsFalse(Body.GetBool(pose), pose);
        yield return new WaitForSeconds(1f);
        Assert.IsFalse(Body.GetCurrentAnimatorStateInfo(0).IsName("Attack_Spear"));
        Call(combat, "HandleMouseCombat", true, false, false);
        Assert.IsTrue(Read<bool>(gun, "IsReloading"), "An empty gun must start a fresh reload.");
    }

    [UnityTest]
    public IEnumerator CooldownIsSharedAndQuickstepShortensItToOneSecondAtMost()
    {
        Set(movement, "<DashCooldownReduction>k__BackingField", 0f);
        Assert.IsTrue(Dash());
        Assert.That(Read<float>(movement, "DashCooldownRemaining"), Is.EqualTo(2.5f).Within(0.02f));
        yield return new WaitForSeconds(2.2f);
        Assert.IsFalse(Dash(), "Still on cooldown.");
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(Dash());
        yield return FinishDash();

        Set(movement, "<DashCooldownReduction>k__BackingField", 1.5f); // Quickstep rank 3.
        Set(movement, "nextDashTime", 0f);
        Assert.IsTrue(Dash());
        Assert.That(Read<float>(movement, "DashCooldownRemaining"), Is.EqualTo(1f).Within(0.02f));
        yield return new WaitForSeconds(1.05f);
        Assert.IsTrue(Dash());
        Set(movement, "<DashCooldownReduction>k__BackingField", 9f);
        Assert.AreEqual(1f, Read<float>(movement, "DashCooldown"));
    }

    [UnityTest]
    public IEnumerator DashFollowsMovementInputOrTheAimWhenStandingStill()
    {
        Aim(Vector2.up);
        Vector2 start = player.transform.position;
        Assert.IsTrue(Dash());
        yield return FinishDash();
        Vector2 moved = (Vector2)player.transform.position - start;
        Assert.That(moved.y, Is.EqualTo(2.5f).Within(0.1f));
        Assert.That(moved.x, Is.EqualTo(0f).Within(0.1f));

        Set(movement, "nextDashTime", 0f);
        Set(input, "moveInput", Vector2.left);
        start = player.transform.position;
        Assert.IsTrue(Dash());
        Set(input, "moveInput", Vector2.zero);
        yield return FinishDash();
        Assert.That(player.transform.position.x - start.x, Is.EqualTo(-2.5f).Within(0.1f), "Movement input wins over the aim.");
    }

    [UnityTest]
    public IEnumerator AwakeningKeepsTheDashButSkipsTheThrust()
    {
        var enemy = Spawn(new Vector2(1.2f, 0f));
        var ultimate = Find("UltimateController");
        Set(ultimate, "currentMana", Read<int>(ultimate, "maxMana"));
        Call(ultimate, "ActivateUltimate");
        Set(ultimate, "fireTimer", 100f); // Its own bullets would hide whether the lance hit.
        int hp = PlayerHp;
        float start = player.transform.position.x;
        Assert.IsTrue(Dash());
        Hurt();
        yield return FinishDash();
        Assert.AreEqual(hp, PlayerHp);
        Assert.Greater(player.transform.position.x - start, 2.4f);
        yield return new WaitForSeconds(Impact);
        Assert.AreEqual(100, Hp(enemy));
        Assert.IsFalse(Read<bool>(combat, "IsQuickThrustActive"));
        Call(ultimate, "CancelUltimate");
    }

    [Test]
    public void SaveWithoutManualAimLoadsAsAutoAim()
    {
        Type profile = ErevaleTestEnvironment.ProfileType;
        ErevaleTestEnvironment.UseMemoryProfile(mouseAim: false);
        string path = Path.Combine(Application.temporaryCachePath, "old-profile-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, "{\"version\":1,\"coins\":12,\"simpleControls\":false}");
            object data = profile.GetMethod("Read", Flags).Invoke(null, new object[] { path });
            Assert.AreEqual(12, Read<int>(data, "coins"));
            Assert.IsFalse(Read<bool>(data, "manualAim"));
            profile.GetField("current", Flags).SetValue(null, data);
            Assert.IsTrue((bool)profile.GetProperty("SimpleControls").GetValue(null));
            Assert.IsTrue((bool)profile.GetMethod("ToggleSimpleControls").Invoke(null, new object[] { null }));
            Assert.IsFalse((bool)profile.GetProperty("SimpleControls").GetValue(null), "The Settings button must switch to mouse aim.");
        }
        finally { File.Delete(path); }
    }
}
