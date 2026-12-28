using System;
using System.Collections.Generic;

/// <summary>
/// Decides which cards a level-up shows. A run only has about 12 picks, so owned lines come back often enough to
/// evolve, one card is always something new while anything new exists, and a build stops growing wider at maxLines.
/// </summary>
public static class UpgradeOffer
{
    [Serializable]
    public class Rules
    {
        public float newCard = 1f, ownedLine = 1f;
        [UnityEngine.Tooltip("Added to an owned line's weight for every level it already has.")]
        public float perOwnedLevel = 4f;
        [UnityEngine.Min(1)] public int maxLines = 5;
    }

    public static List<UpgradeData> Roll(IEnumerable<UpgradeData> all, Func<string, int> level, int count, Rules rules, Func<float> random)
    {
        var candidates = Candidates(all, level, rules);
        var offer = new List<UpgradeData>();
        var fresh = candidates.FindAll(u => level(u.upgradeID) == 0);
        if (fresh.Count > 0 && count > 0) Take(fresh[Index(random(), fresh.Count)]);
        while (offer.Count < count && candidates.Count > 0)
        {
            float total = 0f;
            foreach (var data in candidates) total += Weight(level(data.upgradeID), rules);
            float roll = random() * total;
            int pick = 0;
            while (pick < candidates.Count - 1 && (roll -= Weight(level(candidates[pick].upgradeID), rules)) >= 0f) pick++;
            Take(candidates[pick]);
        }
        // The guaranteed new card must not always sit in the first slot.
        for (int i = offer.Count - 1; i > 0; i--)
        {
            int j = Index(random(), i + 1);
            (offer[i], offer[j]) = (offer[j], offer[i]);
        }
        return offer;

        void Take(UpgradeData data) { offer.Add(data); candidates.Remove(data); }
    }

    public static float Weight(int level, Rules rules) => Math.Max(0.0001f, level == 0 ? rules.newCard : rules.ownedLine + rules.perOwnedLevel * level);

    private static List<UpgradeData> Candidates(IEnumerable<UpgradeData> all, Func<string, int> level, Rules rules)
    {
        var open = new List<UpgradeData>();
        var ownedOpen = new List<UpgradeData>();
        var seen = new HashSet<string>();
        int lines = 0;
        foreach (UpgradeData data in all)
        {
            if (data == null || string.IsNullOrEmpty(data.upgradeID) || data.modifier == null || data.maxLevel < 1 || !seen.Add(data.upgradeID)) continue;
            int owned = level(data.upgradeID);
            bool ownedLine = data.countsAsLine && owned > 0;
            if (ownedLine) lines++;
            if (owned >= data.maxLevel) continue;
            if (!string.IsNullOrEmpty(data.requiredUpgradeID) && level(data.requiredUpgradeID) == 0) continue;
            open.Add(data);
            if (ownedLine) ownedOpen.Add(data);
        }
        // A full build only deepens. Once all of it is maxed the limit is lifted, so a long run never runs dry early.
        return lines == rules.maxLines && ownedOpen.Count > 0 ? ownedOpen : open;
    }
    private static int Index(float value, int count) => Math.Min(count - 1, (int)(value * count));
}
