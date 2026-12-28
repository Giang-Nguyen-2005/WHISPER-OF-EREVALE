/// <summary>What the merchant sells, without any UI. Prices and ranks live in PlayerProfile.</summary>
public static class UpgradeShop
{
    public enum Offer { Affordable, TooExpensive, Maxed }
    public const int Count = 6;
    private static readonly string[] Names = { "Vitality", "Gem reach", "Arcane spark", "Sharpened arms", "Quick reload", "Quickstep" };
    private static readonly string[] Effects = { "Maximum health", "Gem pickup radius", "Mana at the start of a run", "Weapon damage", "Reload time", "Dash lance cooldown" };

    public static PlayerProfile.Upgrade Kind(int index) => (PlayerProfile.Upgrade)index;
    public static string Name(int index) => Names[index];
    public static string Effect(int index) => Effects[index];
    public static int Rank(int index) => PlayerProfile.Rank(Kind(index));
    public static int Price(int index) => PlayerProfile.Price(Kind(index));
    public static Offer State(int index) => Rank(index) >= PlayerProfile.MaxRank ? Offer.Maxed : PlayerProfile.Current.coins >= Price(index) ? Offer.Affordable : Offer.TooExpensive;
    public static bool Buy(int index, out string error) => PlayerProfile.Purchase(Kind(index), out error);

    /// <summary>The total bonus at a rank, as it is applied when a run starts.</summary>
    public static string Bonus(int index, int rank)
    {
        switch (index)
        {
            case 1: return "+" + (rank * 0.35f).ToString("0.00");
            case 3: return "+" + rank * 2;
            case 4: return "-" + rank * 8 + "%";
            case 5: return "-" + (rank * 0.5f).ToString("0.0") + "s";
            default: return "+" + rank * 5;
        }
    }
}
