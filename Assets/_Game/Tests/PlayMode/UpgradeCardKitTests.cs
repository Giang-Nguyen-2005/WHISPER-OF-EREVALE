using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[Category("CardKit")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class UpgradeCardKitTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private MonoBehaviour manager, game;
    private MonoBehaviour[] cards;
    static object Read(object o, string n) => o.GetType().GetProperty(n, Flags)?.GetValue(o) ?? o.GetType().GetField(n, Flags).GetValue(o);
    static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, Flags).Invoke(o, a);
    static MonoBehaviour Find(string n) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(o => o.GetType().Name == n);
    static void Refresh(TMP_Text text) { Call(text.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "LocalizedText"), "Refresh"); text.ForceMeshUpdate(); }

    [UnitySetUp]
    public IEnumerator Load()
    {
        yield return new VongAmCombatTests().LoadDemo();
        manager = Find("LevelUpManager");
        game = Find("GameManager");
        Call(manager, "QueueChoice", 2);
        yield return null;
        cards = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(o => o.GetType().Name == "UpgradeUI").ToArray();
        Assert.AreEqual(3, cards.Length);
    }

    [UnityTearDown]
    public IEnumerator Restore() { Time.timeScale = 1; ErevaleTestEnvironment.ResetControls(); yield return null; }

    [UnityTest]
    public IEnumerator AllFourFramesSwapSculptedBackgroundAndFrameAndReuseTheirObjects()
    {
        var upgrades = ((IEnumerable)Read(manager, "allUpgrades")).Cast<object>().ToArray();
        var card = cards[0];
        var root = (RectTransform)card.transform;
        var simple = upgrades.Single(u => (string)Read(u, "upgradeID") == "01");
        var snow = upgrades.Single(u => (string)Read(u, "upgradeID") == "snow_spirit");
        int children = root.childCount;
        foreach (var spec in new (object data, int rank, string rarity)[] { (simple, 1, "Common"), (snow, 1, "Rare"), (snow, 3, "Epic"), (snow, 5, "Legendary") })
        {
            Call(card, "Setup", spec.data, manager, spec.rank);
            Canvas.ForceUpdateCanvases();
            var skin = card.GetComponents<MonoBehaviour>().Single(o => o.GetType().Name == "UpgradeCardSkin");
            Assert.AreEqual(spec.rarity, Read(skin, "Rarity").ToString());
            var vis = root.Find("Card visual");
            Assert.IsNotNull(vis);
            var body = vis.Find("Card background").GetComponent<Image>();
            Assert.AreEqual(Image.Type.Simple, body.type);
            Assert.AreEqual("CardBG_" + spec.rarity, body.sprite.name);
            var frame = vis.Find("Card frame").GetComponent<Image>();
            Assert.AreEqual(Image.Type.Simple, frame.type);
            Assert.AreEqual("CardFrame_" + spec.rarity, frame.sprite.name);
            Assert.IsFalse(vis.Find("Left edge ornament").GetComponent<Image>().enabled);
            Assert.IsFalse(vis.Find("Right edge ornament").GetComponent<Image>().enabled);
            Assert.AreEqual(children, root.childCount, "Repeated Setup created extra art layers.");
            Assert.IsFalse(card.GetComponent<Animator>().enabled);
            Assert.AreEqual(Selectable.Transition.None, card.GetComponent<Button>().transition);
        }
        Call(cards[0], "Setup", simple, manager, 1);
        Call(cards[1], "Setup", snow, manager, 1);
        Call(cards[2], "Setup", snow, manager, 5);
        yield return null;
        Canvas.ForceUpdateCanvases();
        SurvivalDemoTests.Capture("card-kit-common-rare-legendary", 1280, 720);
    }

    [UnityTest]
    public IEnumerator RarityLabelSwitchesLanguagesAndButtonStillSelectsImmediately()
    {
        var card = cards[0];
        var skin = card.GetComponents<MonoBehaviour>().Single(o => o.GetType().Name == "UpgradeCardSkin");
        var label = card.transform.Find("Card visual/Card rarity").GetComponent<TextMeshProUGUI>();
        string rarity = Read(skin, "Rarity").ToString();
        var profile = game.GetType().Assembly.GetType("PlayerProfile");
        object[] args = { "en", null };
        Assert.IsTrue((bool)profile.GetMethod("SaveLanguage").Invoke(null, args));
        Refresh(label);
        Assert.AreEqual(rarity, label.text);
        args = new object[] { "vi", null };
        Assert.IsTrue((bool)profile.GetMethod("SaveLanguage").Invoke(null, args));
        Refresh(label);
        string expected = new[] { "Thường", "Hiếm", "Sử thi", "Huyền thoại" }[(int)Convert.ChangeType(Read(skin, "Rarity"), typeof(int))];
        Assert.AreEqual(expected, label.text);
        Assert.IsFalse(label.isTextOverflowing);
        var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, card.transform.position) };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.IsTrue(hits.Count > 0 && hits[0].gameObject == card.gameObject);
        var data = Read(card, "upgradeData");
        int before = (int)Call(manager, "GetUpgradeLevel", Read(data, "upgradeID"));
        card.GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(before + 1, Call(manager, "GetUpgradeLevel", Read(data, "upgradeID")));
        Assert.AreEqual("Playing", Read(game, "State").ToString());
        Assert.AreEqual(1, Time.timeScale);
        yield return null;
    }
}
