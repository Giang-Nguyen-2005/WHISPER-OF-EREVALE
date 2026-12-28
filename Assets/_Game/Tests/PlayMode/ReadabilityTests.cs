using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// What the player must be able to see: themselves, the dash, the boss and one clear button.
[Category("Portfolio")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class ReadabilityTests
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

    [UnitySetUp] public IEnumerator Load() { yield return new VongAmCombatTests().LoadDemo(); }
    [TearDown] public void Restore() { Time.timeScale = 1f; ErevaleTestEnvironment.ResetControls(); }

    [UnityTest]
    public IEnumerator EnemiesSpawnJustOutsideTheViewWithoutALongerWalk()
    {
        var spawner = Find("EnemySpawner");
        var player = Read<Transform>(spawner, "player");
        Camera view = Camera.main;
        Assert.AreEqual(Read<float>(Find("ManualCameraControl"), "ViewSize"), view.orthographicSize, 0.001f);
        try
        {
            foreach (float aspect in new[] { 16f / 9f, 21f / 9f })
            {
                view.aspect = aspect;
                float height = view.orthographicSize, width = height * aspect, total = 0f;
                const int count = 2000;
                for (int i = 0; i < count; i++)
                {
                    var offset = (Vector2)Call(spawner, "SpawnOffset");
                    total += offset.magnitude;
                    Vector2 onScreen = (Vector2)player.position + offset - (Vector2)view.transform.position;
                    Assert.IsTrue(Mathf.Abs(onScreen.x) > width + 0.8f || Mathf.Abs(onScreen.y) > height + 0.8f, $"Visible spawn {onScreen} at aspect {aspect}");
                }
                Assert.That(total / count, Is.InRange(9.5f, 11.5f), "The walk to the player should stay close to the old 10.5 units.");
            }
        }
        finally { view.ResetAspect(); }
        yield return null;
    }

    [UnityTest]
    public IEnumerator PlayerHasNoOutlineAndDashReusesItsGhosts()
    {
        var fx = Find("PlayerSpriteFx");
        var body = Read<SpriteRenderer>(fx, "body");
        yield return null;
        Assert.IsFalse(fx.GetComponentsInChildren<SpriteRenderer>(true).Any(r => r.name == "Outline"));
        Assert.AreNotEqual("Erevale/SpriteSilhouette", body.sharedMaterial.shader.name);

        var root = Read<GameObject>(fx, "worldRoot");
        int objects = root.transform.childCount;
        var movement = Find("PlayerMovement");
        for (int dash = 0; dash < 3; dash++)
        {
            Set(movement, "nextDashTime", 0f);
            Assert.IsTrue((bool)Call(movement, "TryDash"));
            yield return new WaitForSeconds(0.14f);
            Assert.GreaterOrEqual(root.GetComponentsInChildren<SpriteRenderer>().Count(r => r.enabled && r.name == "Ghost"), 3, "Afterimages must show the path.");
            var group = body.GetComponentInParent<UnityEngine.Rendering.SortingGroup>();
            int playerOrder = group != null ? group.sortingOrder : body.sortingOrder;
            Assert.IsTrue(root.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled).All(r => r.sortingOrder < playerOrder), "The trail must not cover the player.");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0, root.GetComponentsInChildren<SpriteRenderer>().Count(r => r.enabled), "The trail must fade out.");
        }
        Assert.AreEqual(objects, root.transform.childCount, "Dashes must reuse the same objects.");
    }

    [UnityTest]
    public IEnumerator HurtFlashIsWhiteAndEnds()
    {
        var root = Read<GameObject>(Find("PlayerSpriteFx"), "worldRoot");
        Call(Find("PlayerHealth"), "TakeDamage", 5);
        yield return null;
        var flash = root.GetComponentsInChildren<SpriteRenderer>().Single(r => r.enabled);
        Assert.AreEqual(Color.white, flash.color);
        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(flash.enabled);
    }

    [UnityTest]
    public IEnumerator BossFightShowsOneBarAndHidesClockAndChecklist()
    {
        var game = Find("GameManager");
        var ui = Find("SurvivalRunUI");
        Assert.IsTrue(Read<GameObject>(ui, "clockRoot").activeSelf);
        Find("EnemySpawner").enabled = true;
        Set(game, "<ElapsedTime>k__BackingField", Read<float>(game, "SurvivalDuration"));
        for (int i = 0; i < 5; i++) yield return null;
        var boss = Read<MonoBehaviour>(game, "ActiveBoss");
        Assert.IsNotNull(boss);
        Assert.IsTrue(Read<GameObject>(ui, "bossBar").activeSelf);
        Assert.IsFalse(Read<GameObject>(ui, "clockRoot").activeSelf);
        var checklist = Read<GameObject>(Find("CombatOnboardingHUD"), "canvasRoot");
        Assert.IsTrue(checklist == null || !checklist.activeSelf);

        // Ground warnings must stay under the player even though the boss sorts as one group.
        var areas = boss.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.name.StartsWith("Attack warning area")).ToArray();
        Assert.IsNotEmpty(areas);
        foreach (var area in areas)
        {
            var group = area.GetComponent<UnityEngine.Rendering.SortingGroup>();
            Assert.IsTrue(group.sortAtRoot);
            Assert.AreEqual("Default", group.sortingLayerName);
        }

        var warning = Read<GameObject>(ui, "bossWarning");
        Assert.IsFalse(warning.activeSelf);
        for (float left = 8f; left > 0f && !Read<bool>(boss, "AttackIncoming"); left -= Time.deltaTime) yield return null;
        yield return null;
        Assert.IsTrue(warning.activeSelf, "A telegraphed attack must be announced.");
        Assert.AreEqual(Read<string>(boss, "ActionLabel"), Read<string>(ui, "warningText"));
    }

    [UnityTest]
    public IEnumerator ResultsHaveOnePrimaryButtonAndKeepButtonsInsideTheFrame()
    {
        var front = Find("FrontEndUI");
        var layout = front.GetType().GetMethod("LayoutResultButtons", Flags);
        var pages = (IDictionary)Field(front, "pages").GetValue(front);
        var page = pages.Cast<object>().Select(p => (GameObject)p.GetType().GetProperty("Value").GetValue(p)).First(p => p.name == "Results").transform;
        var kit = Resources.Load<ScriptableObject>("UI/GothicUIKit");
        var primary = Read<Sprite>(kit, "buttonPrimary");
        foreach (bool hasNext in new[] { true, false })
        {
            // As in the game: the page opens first, then the buttons are laid out, then their hover motion runs.
            page.gameObject.SetActive(true);
            page.Find("Next stage").gameObject.SetActive(hasNext);
            layout.Invoke(null, new object[] { page, hasNext });
            for (int i = 0; i < 10; i++) yield return null;
            var buttons = page.GetComponentsInChildren<Button>(true).Where(b => b.gameObject.activeSelf && b.name != "Retry save").ToArray();
            Assert.AreEqual(hasNext ? 4 : 3, buttons.Length);
            Assert.AreEqual(hasNext ? "Next stage" : "Play again", buttons.Single(b => b.GetComponent<Image>().sprite == primary).name);
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform;
                Assert.LessOrEqual(Mathf.Abs(rect.anchoredPosition.x) + rect.sizeDelta.x * 0.5f, 490f, button.name);
                Assert.LessOrEqual(Mathf.Abs(rect.anchoredPosition.y) + rect.sizeDelta.y * 0.5f, 210f, button.name);
                Assert.AreEqual(-170f, rect.anchoredPosition.y, 1f, button.name + " must stay in the row.");
            }
        }
        yield return null;
    }
}
