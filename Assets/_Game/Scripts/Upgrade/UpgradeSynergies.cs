using System;

/// <summary>Pairs of cards that do something extra together. The card that completes a pair says so.</summary>
public static class UpgradeSynergies
{
    private readonly struct Pair
    {
        public readonly string a, b, line;
        public readonly int levelA, levelB;
        public Pair(string a, int levelA, string b, int levelB, string line) { this.a = a; this.levelA = levelA; this.b = b; this.levelB = levelB; this.line = line; }
    }
    private static readonly Pair[] Pairs =
    {
        new Pair("ammo_pin", 1, "storm", 1, "COMBO: lightning links pinned enemies"),
        new Pair("gravity_well", 1, "04", 3, "COMBO: the vortex burns enemies"),
        new Pair("snow_spirit", 1, "04", 3, "COMBO: fire on ice makes steam that slows enemy shots"),
    };
    /// <summary>The line for a card that reaches nextLevel, or null when it completes nothing. active gives the levels in use now.</summary>
    public static string LineFor(string id, int nextLevel, Func<string, int> active)
    {
        foreach (Pair pair in Pairs)
        {
            bool first = pair.a == id;
            if (!first && pair.b != id) continue;
            int needed = first ? pair.levelA : pair.levelB;
            bool otherReady = first ? active(pair.b) >= pair.levelB : active(pair.a) >= pair.levelA;
            if (otherReady && nextLevel >= needed && active(id) < needed) return pair.line;
        }
        return null;
    }
}
