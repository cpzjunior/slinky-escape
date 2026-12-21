namespace SlinkyEscape.Core.Shop;

/// <summary>
/// How escapes turn into coins. Every escape pays something, even a failed one, so a player
/// who is stuck still moves toward the next cosmetic; escaping and stars pay the most.
/// </summary>
public static class Coins
{
    /// <summary>Coins per food in the hunger meter at the end.</summary>
    public const int PerFood = 4;

    /// <summary>Coins for escaping.</summary>
    public const int EscapeBonus = 25;

    /// <summary>Coins per star earned in this escape (not only new stars).</summary>
    public const int PerStar = 10;

    /// <summary>Coins earned by an escape.</summary>
    /// <param name="result">How it went.</param>
    public static int ForEscape(EscapeResult result) =>
        result.FoodEaten * PerFood + (result.Escaped ? EscapeBonus : 0) + result.Stars * PerStar;
}
