using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// What a level-up offers, what each card does to the build, and what it says.
[Category("Portfolio")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class UpgradeBuildTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const int Picks = 12;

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
    private static Type GameType(string name) => Find("GameManager").GetType().Assembly.GetType(name, true);

    private MonoBehaviour levels, player, combat;
    private object[] cards;
    private object rules;

    [UnitySetUp]
    public IEnumerator Load()
    {
        yield return new VongAmCombatTests().LoadDemo();
        levels = Find("LevelUpManager"); player = Find("PlayerManager"); combat = Find("PlayerCombat");
        cards = Read<IEnumerable>(levels, "allUpgrades").Cast<object>().ToArray();
        rules = Read<object>(levels, "offerRules");
        Find("EnemySpawner").enabled = false;
    }
    [TearDown] public void Restore() { Time.timeScale = 1f; ErevaleTestEnvironment.ResetControls(); }

    private object Card(string id) => cards.Single(c => Id(c) == id);
    private static string Id(object card) => Read<string>(card, "upgradeID");
    private void Take(string id, int level) =>
        Call(Read<object>(Card(id), "modifier"), "Apply", player, Call(Card(id), "GetValueForLevel", level));

    // ---- Offers

    private static int Level(Dictionary<string, int> owned, string id) => owned.TryGetValue(id, out int level) ? level : 0;
    private Func<Dictionary<string, int>, List<object>> Roller(System.Random dice)
    {
        MethodInfo roll = GameType("UpgradeOffer").GetMethod("Roll");
        object all = Read<object>(levels, "allUpgrades");
        Func<float> random = () => (float)dice.NextDouble();
        return owned => ((IEnumerable)roll.Invoke(null, new[] { all, (Func<string, int>)(id => Level(owned, id)), 3, rules, random })).Cast<object>().ToList();
    }

    [UnityTest]
    public IEnumerator EveryOfferIsDistinctHasSomethingNewAndKeepsTheBuildToFiveLines()
    {
        var dice = new System.Random(7);
        var roll = Roller(dice);
        int total = cards.Sum(c => Read<int>(c, "maxLevel"));
        for (int run = 0; run < 200; run++)
        {
            var owned = new Dictionary<string, int>();
            for (int pick = 0; pick < total; pick++)
            {
                var offer = roll(owned);
                var lines = cards.Where(c => Read<bool>(c, "countsAsLine") && Level(owned, Id(c)) > 0).ToArray();
                bool full = lines.Length == 5 && lines.Any(c => Level(owned, Id(c)) < Read<int>(c, "maxLevel"));
                Assert.IsNotEmpty(offer, "Cards are left but none was offered.");
                Assert.AreEqual(offer.Count, offer.Select(Id).Distinct().Count());
                Assert.IsTrue(offer.All(c => Level(owned, Id(c)) < Read<int>(c, "maxLevel")));
                if (full) Assert.IsTrue(offer.All(lines.Contains), "A full build must not grow wider.");
                else if (cards.Any(c => Level(owned, Id(c)) == 0)) Assert.IsTrue(offer.Any(c => Level(owned, Id(c)) == 0), "One card must be new.");
                string id = Id(offer[dice.Next(offer.Count)]);
                owned[id] = Level(owned, id) + 1;
            }
            Assert.IsEmpty(roll(owned), "Every card is maxed.");
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator OwnedLinesWeighMoreTheHigherTheyAre()
    {
        MethodInfo weight = GameType("UpgradeOffer").GetMethod("Weight");
        float previous = 0f;
        for (int level = 0; level < 5; level++)
        {
            float value = (float)weight.Invoke(null, new[] { level, rules });
            Assert.Greater(value, previous);
            previous = value;
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator TwentyThousandRunsUsuallyEvolveALineByTheBoss()
    {
        const int runs = 20000;
        var dice = new System.Random(2026);
        var roll = Roller(dice);
        var maxed = new Dictionary<bool, float>();
        foreach (bool focused in new[] { true, false })
        {
            int evolved = 0;
            for (int run = 0; run < runs; run++)
            {
                var owned = new Dictionary<string, int>();
                for (int pick = 0; pick < Picks; pick++)
                {
                    var offer = roll(owned);
                    object card = focused ? offer.OrderByDescending(c => Level(owned, Id(c))).First() : offer[dice.Next(offer.Count)];
                    owned[Id(card)] = Level(owned, Id(card)) + 1;
                }
                if (owned.Values.Any(level => level >= 5)) evolved++;
            }
            maxed[focused] = evolved / (float)runs;
        }
        TestContext.Progress.WriteLine($"OFFER_SIMULATION focused={maxed[true]:P1} random={maxed[false]:P1}");
        Debug.Log($"OFFER_SIMULATION focused={maxed[true]:P1} random={maxed[false]:P1}");
        Assert.GreaterOrEqual(maxed[true], 0.90f);
        Assert.GreaterOrEqual(maxed[false], 0.35f);
        yield return null;
    }

    // ---- What the cards do

    [UnityTest]
    public IEnumerator StormEndsWithTheStatsOfTheFiveOldCards()
    {
        var smite = Find("SmiteController");
        float cooldown = Read<float>(smite, "cooldown"); int damage = Read<int>(smite, "baseDamage"), strikes = Read<int>(smite, "strikeCount");
        Assert.IsFalse(cards.Any(c => Id(c).StartsWith("smite_")), "The old chain must be gone from the pool.");
        Take("storm", 1);
        Assert.IsTrue(Read<bool>(smite, "isUnlocked")); Assert.AreEqual(damage + 50, Read<int>(smite, "baseDamage"));
        Take("storm", 2); Assert.AreEqual(cooldown - 1f, Read<float>(smite, "cooldown"), 0.001f);
        Take("storm", 3); Assert.AreEqual(strikes + 1, Read<int>(smite, "strikeCount"));
        Assert.IsFalse(Read<bool>(smite, "isChainLightning"));
        Take("storm", 4); Assert.AreEqual(damage + 100, Read<int>(smite, "baseDamage"));
        Take("storm", 5); Assert.IsTrue(Read<bool>(smite, "isChainLightning"));
        Assert.AreEqual(cooldown - 1f, Read<float>(smite, "cooldown"), 0.001f); Assert.AreEqual(strikes + 1, Read<int>(smite, "strikeCount"));
        yield return null;
    }

    private int Scale(float baseDamage, float flatShare = 1f) => (int)Call(combat, "ScaleDamage", baseDamage, flatShare);

    [UnityTest]
    public IEnumerator PowerIsAPercentageOfEverySourceAndKeepsTheShopBonus()
    {
        for (int level = 1; level <= 5; level++) Take("01", level);
        Assert.AreEqual(1.5f, Read<float>(combat, "bonusDamagePercent"), 0.001f);
        Assert.AreEqual(0, Read<int>(combat, "bonusDamage"));
        Assert.AreEqual(125, Scale(50f), "The gun is as strong as with the old +75.");
        Assert.AreEqual(38, Scale(15f), "A fire orb gains its own 150%, not the gun's 75.");
        Set(combat, "bonusDamage", 6);
        Assert.AreEqual(140, Scale(50f));
        Assert.AreEqual(20, Scale(8f, 0f), "Ground ticks skip the flat bonus.");
        yield return null;
    }

    [UnityTest]
    public IEnumerator OneShotAndOneBurnTickAreScaledExactlyOnce()
    {
        Set(combat, "bonusDamagePercent", 1f);
        var pool = Find("ObjectPooler");
        MonoBehaviour Spawn(Vector2 offset)
        {
            var obj = (GameObject)Call(pool, "GetFromPool", "Encounter_Bulwark", player.transform.position + (Vector3)offset, Quaternion.identity);
            return obj.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "MeleeEnemy");
        }
        var loadout = Find("AmmoLoadout");
        var target = Spawn(new Vector2(20f, 0f));
        int before = Read<int>(target, "CurrentHealth");
        object ricochet = Enum.Parse(GameType("AmmoLoadout").GetNestedType("AmmoKind"), "Ricochet");
        Call(loadout, "Hit", target, ricochet, (float)Scale(50f), Vector2.right, (Vector2)target.transform.position, false);
        Assert.AreEqual(100, before - Read<int>(target, "CurrentHealth"));
        Assert.AreEqual(10, Read<int>(Find("ElementalSkills"), "BurnTick"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator AmmoCardsWorkInBothAimingModesAndReplaceEachOther()
    {
        var loadout = Find("AmmoLoadout"); var gun = Read<MonoBehaviour>(combat, "gunWeapon");
        var profile = GameType("PlayerProfile");
        foreach (bool simple in new[] { true, false })
        {
            profile.GetField("SimpleControlsOverride", Flags).SetValue(null, simple);
            Take("ammo_pin", 1);
            yield return null; yield return null;
            Assert.AreEqual("Pin", Read<object>(loadout, "Kind").ToString(), "simple=" + simple);
            Assert.AreEqual(8, Read<int>(gun, "MagazineSize"));
            Take("ammo_return", 1);
            yield return null; yield return null;
            Assert.AreEqual("Return", Read<object>(loadout, "Kind").ToString(), "simple=" + simple);
            Assert.AreEqual(6, Read<int>(gun, "MagazineSize"));
        }
    }

    [UnityTest]
    public IEnumerator ToughnessRaisesMaximumHealthAndHealsALittleWhileTheCardsAreOpen()
    {
        var health = Find("PlayerHealth");
        int max = (int)Call(health, "GetTotalMaxHealth");
        Set(health, "currentHealth", 10);
        Call(levels, "QueueChoice", 2);
        Assert.AreEqual("Upgrading", Read<object>(Find("GameManager"), "State").ToString());
        Take("toughness", 1);
        Assert.AreEqual(max + 8, Call(health, "GetTotalMaxHealth"));
        Assert.AreEqual(24, Read<int>(health, "CurrentHealth"));
        for (int level = 2; level <= 5; level++) Take("toughness", level);
        Assert.AreEqual(max + 40, Call(health, "GetTotalMaxHealth"));
        Assert.LessOrEqual(Read<int>(health, "CurrentHealth"), max + 40);
        yield return null;
    }

    // ---- What the cards say

    [UnityTest]
    public IEnumerator SynergyLineAppearsOnlyOnTheCardThatCompletesAPair()
    {
        MethodInfo line = GameType("UpgradeSynergies").GetMethod("LineFor");
        string Line(string id, int next, params (string id, int level)[] owned) =>
            (string)line.Invoke(null, new object[] { id, next, (Func<string, int>)(x => owned.FirstOrDefault(o => o.id == x).level) });
        Assert.IsNull(Line("storm", 1));
        StringAssert.Contains("lightning", Line("storm", 1, ("ammo_pin", 1)));
        StringAssert.Contains("lightning", Line("ammo_pin", 1, ("storm", 2)));
        Assert.IsNull(Line("storm", 2, ("storm", 1), ("ammo_pin", 1)), "Already complete.");
        Assert.IsNull(Line("04", 2, ("04", 1), ("gravity_well", 1)));
        StringAssert.Contains("vortex", Line("04", 3, ("04", 2), ("gravity_well", 1)));
        StringAssert.Contains("steam", Line("snow_spirit", 1, ("04", 3)));

        // Replaced ammo no longer counts.
        var ranks = Read<IDictionary>(levels, "playerUpgradeLevels");
        ranks["ammo_pin"] = 1; Take("ammo_pin", 1);
        Assert.AreEqual(1, Call(levels, "GetActiveLevel", "ammo_pin"));
        Take("ammo_return", 1);
        Assert.AreEqual(0, Call(levels, "GetActiveLevel", "ammo_pin"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator EveryCardIsTranslatedHasItsGlyphsAndFitsWithTagsAndSynergy()
    {
        var pairs = (Array)GameType("UpgradeSynergies").GetField("Pairs", Flags).GetValue(null);
        string[] synergies = pairs.Cast<object>().Select(p => Read<string>(p, "line")).ToArray();
        string longest = synergies.OrderByDescending(s => s.Length).First();
        var localization = GameType("GameLocalization");
        var catalog = (IReadOnlyDictionary<string, string>)localization.GetProperty("Catalog").GetValue(null);
        var font = (TMP_FontAsset)localization.GetProperty("VietnameseFont").GetValue(null);
        var texts = new HashSet<string>(synergies) { "NEW", "EVOLVES", "MAX" };
        foreach (object card in cards)
        {
            texts.Add(Read<string>(card, "upgradeName"));
            for (int rank = 1; rank <= Read<int>(card, "maxLevel"); rank++)
            {
                string text = (string)Call(card, "GetDescriptionForLevel", rank);
                StringAssert.Contains("<color=", text, Id(card) + " does not highlight what changes.");
                texts.Add(text);
            }
        }
        foreach (string text in texts)
        {
            Assert.IsTrue(catalog.TryGetValue(text, out string vietnamese), "Not translated: " + text);
            foreach (string version in new[] { text, vietnamese })
                foreach (char c in Regex.Replace(version, "<[^>]*>", ""))
                    Assert.IsTrue(c == ' ' || font.HasCharacter(c), $"Missing glyph '{c}' in {version}");
        }

        Call(levels, "QueueChoice", 2);
        yield return null;
        var ui = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "UpgradeUI");
        var skin = ui.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == "UpgradeCardSkin");
        var theme = GameType("UpgradeCardTheme").GetProperty("Current").GetValue(null);
        foreach (string language in new[] { "en", "vi" })
        {
            Assert.IsTrue((bool)GameType("PlayerProfile").GetMethod("SaveLanguage").Invoke(null, new object[] { language, null }));
            foreach (object card in cards)
                for (int rank = 1; rank <= Read<int>(card, "maxLevel"); rank++)
                {
                    Call(ui, "Setup", card, levels, rank);
                    var description = Read<TextMeshProUGUI>(ui, "descriptionText"); var level = Read<TextMeshProUGUI>(ui, "levelBadgeText");
                    Call(skin, "Apply", theme, card, rank, Read<object>(ui, "iconImage"), Read<object>(ui, "nameText"), description, level, longest);
                    Canvas.ForceUpdateCanvases();
                    foreach (var label in new[] { Read<TextMeshProUGUI>(ui, "nameText"), description, level, Read<TextMeshProUGUI>(skin, "rarityLabel"), Read<TextMeshProUGUI>(skin, "tagLabel"), Read<TextMeshProUGUI>(skin, "synergyLabel") })
                    {
                        if (!label.enabled || string.IsNullOrEmpty(label.text)) continue;
                        Call(label.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "LocalizedText"), "Refresh");
                        label.ForceMeshUpdate();
                        string context = $"{language} {Id(card)} {rank} '{label.text}'";
                        Assert.IsFalse(label.isTextOverflowing, context);
                        Assert.LessOrEqual(label.textBounds.size.y, label.rectTransform.rect.height + 1f, context);
                    }
                    var tag = Read<TextMeshProUGUI>(skin, "tagLabel");
                    int max = Read<int>(card, "maxLevel");
                    Assert.AreEqual(rank == 1 || rank == max, tag.enabled, Id(card) + " " + rank);
                    Assert.AreEqual(max > 1 ? max : 0, ((IEnumerable)Read<object>(skin, "pips")).Cast<UnityEngine.UI.Image>().Count(p => p.enabled));
                }
        }
        yield return null;
    }
}
