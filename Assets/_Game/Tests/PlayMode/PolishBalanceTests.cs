using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;

// Guards for the CV polish pass: tutorial text must render with the static bilingual
// atlas, and the campaign difficulty curve must never get easier from one stage to the next.
// Gameplay lives in Assembly-CSharp, so types are reached through reflection like the other suites.
[Category("Portfolio")]
public class PolishBalanceTests
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Regex RichText = new Regex("<[^>]*>");

    private static Type GameType(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType(name)).FirstOrDefault(t => t != null) ?? throw new InvalidOperationException(name + " not found");

    [Test]
    public void ContextTipsHaveBothLanguagesAndRenderWithBilingualFont()
    {
        var font = Resources.Load<TMP_FontAsset>("UI/BilingualFont");
        Assert.IsNotNull(font, "Bilingual font is missing from Resources/UI.");
        Type tips = GameType("ContextTipsUI");
        var ids = (IEnumerable<string>)tips.GetProperty("TipIds", Static).GetValue(null);
        MethodInfo text = tips.GetMethod("TipText", Static);
        Assert.IsNotEmpty(ids.ToArray());
        foreach (string id in ids)
            foreach (bool vietnamese in new[] { false, true })
            {
                string value = (string)text.Invoke(null, new object[] { id, vietnamese });
                Assert.IsFalse(string.IsNullOrWhiteSpace(value), $"Tip '{id}' has no {(vietnamese ? "Vietnamese" : "English")} text.");
                string plain = RichText.Replace(value, "");
                string missing = new string(plain.Where(c => !char.IsWhiteSpace(c) && !font.HasCharacter(c)).Distinct().ToArray());
                Assert.IsEmpty(missing, $"Tip '{id}' uses glyphs missing from the static atlas: {missing}");
            }
    }

    [Test]
    public void StageDifficultyIsNeutralOutsideCampaignStages()
    {
        Type difficulty = GameType("StageDifficulty");
        Assert.AreEqual(60, (int)difficulty.GetMethod("ScaleHealth", Static).Invoke(null, new object[] { 60 }));
        Assert.AreEqual(12, (int)difficulty.GetMethod("ScaleDamage", Static).Invoke(null, new object[] { 12 }));
        Assert.AreEqual(0, (int)difficulty.GetMethod("ScaleDamage", Static).Invoke(null, new object[] { 0 }));
    }

#if UNITY_EDITOR
    [Test]
    public void CampaignDifficultyNeverDecreases()
    {
        var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Game/Data/Encounter/Campaign.asset");
        Assert.IsNotNull(catalog);
        var stages = (Array)catalog.GetType().GetField("stages").GetValue(catalog);
        Assert.GreaterOrEqual(stages.Length, 2);
        float Read(object stage, string field) => Convert.ToSingle(stage.GetType().GetField(field).GetValue(stage));
        for (int i = 1; i < stages.Length; i++)
        {
            object previous = stages.GetValue(i - 1), current = stages.GetValue(i);
            Assert.GreaterOrEqual(Read(current, "enemyHealth"), Read(previous, "enemyHealth"), $"Stage {i} enemy HP drops.");
            Assert.GreaterOrEqual(Read(current, "enemyDamage"), Read(previous, "enemyDamage"), $"Stage {i} enemy damage drops.");
            Assert.LessOrEqual(Read(current, "spawnInterval"), Read(previous, "spawnInterval"), $"Stage {i} spawns slower.");
            Assert.GreaterOrEqual(Read(current, "victoryGoldBonus"), Read(previous, "victoryGoldBonus"), $"Stage {i} pays less.");
        }
    }
#endif
}
