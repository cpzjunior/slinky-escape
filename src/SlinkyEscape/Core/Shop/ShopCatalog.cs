using System;
using System.Collections.Generic;
using System.Linq;

namespace SlinkyEscape.Core.Shop;

/// <summary>The shelves of the shop.</summary>
public enum ShopCategory
{
    /// <summary>Scale colors.</summary>
    Skin,

    /// <summary>Body markings.</summary>
    Pattern,

    /// <summary>Hats.</summary>
    Hat,

    /// <summary>Eye styles.</summary>
    Eyes,

    /// <summary>Trails.</summary>
    Trail,
}

/// <summary>Something sold in the shop.</summary>
/// <param name="Category">Shelf it is on.</param>
/// <param name="Name">Name of the enum value (e.g. "Crown"); with the category it forms the id.</param>
/// <param name="Price">Cost in coins; 0 for the free starting items.</param>
public sealed record ShopItem(ShopCategory Category, string Name, int Price)
{
    /// <summary>Unique id, also the end of its translation key ("Hat.Crown" → "item.Hat.Crown").</summary>
    public string Id => $"{Category}.{Name}";

    /// <summary>True for the items every player owns from the start.</summary>
    public bool IsFree => Price == 0;
}

/// <summary>
/// Everything for sale, with prices. Prices are data: they were chosen so a player who plays
/// normally can buy the whole shop in about two hours (see <see cref="Coins"/> and the stages
/// and shop chapter of the docs for the numbers).
/// </summary>
public static class ShopCatalog
{
    private static readonly Dictionary<Skin, int> SkinPrices = new()
    {
        [Skin.Emerald] = 0,
        [Skin.Coral] = 100,
        [Skin.Banana] = 100,
        [Skin.Ocean] = 150,
        [Skin.Grape] = 150,
        [Skin.Albino] = 200,
        [Skin.Midnight] = 250,
        [Skin.Rainbow] = 550,
        [Skin.Gold] = 700,
    };

    private static readonly Dictionary<Pattern, int> PatternPrices = new()
    {
        [Pattern.Plain] = 0,
        [Pattern.Stripes] = 120,
        [Pattern.Spots] = 120,
        [Pattern.Diamonds] = 150,
        [Pattern.Rings] = 200,
        [Pattern.Zigzag] = 250,
    };

    private static readonly Dictionary<Hat, int> HatPrices = new()
    {
        [Hat.None] = 0,
        [Hat.Cap] = 100,
        [Hat.Beanie] = 120,
        [Hat.PartyHat] = 150,
        [Hat.TopHat] = 220,
        [Hat.Bow] = 160,
        [Hat.Crown] = 450,
    };

    private static readonly Dictionary<Eyes, int> EyesPrices = new()
    {
        [Eyes.Normal] = 0,
        [Eyes.Sleepy] = 80,
        [Eyes.Sunglasses] = 150,
        [Eyes.Googly] = 120,
        [Eyes.Hearts] = 180,
        [Eyes.Lashes] = 120,
    };

    private static readonly Dictionary<Trail, int> TrailPrices = new()
    {
        [Trail.None] = 0,
        [Trail.Bubbles] = 180,
        [Trail.Sparkles] = 250,
        [Trail.Hearts] = 220,
        [Trail.Crumbs] = 130,
    };

    /// <summary>Every item, shelf by shelf, cheapest first inside each shelf.</summary>
    public static IReadOnlyList<ShopItem> All { get; } =
        Items(ShopCategory.Skin, SkinPrices)
            .Concat(Items(ShopCategory.Pattern, PatternPrices))
            .Concat(Items(ShopCategory.Hat, HatPrices))
            .Concat(Items(ShopCategory.Eyes, EyesPrices))
            .Concat(Items(ShopCategory.Trail, TrailPrices))
            .ToArray();

    /// <summary>Coins needed to buy everything.</summary>
    public static int TotalPrice => All.Sum(item => item.Price);

    /// <summary>Items of one shelf.</summary>
    /// <param name="category">The shelf.</param>
    public static IEnumerable<ShopItem> InCategory(ShopCategory category) => All.Where(item => item.Category == category);

    /// <summary>Finds an item by id, or null.</summary>
    /// <param name="id">Item id, e.g. "Hat.Crown".</param>
    public static ShopItem? Find(string id) => All.FirstOrDefault(item => item.Id == id);

    /// <summary>The item that a look wears on a shelf.</summary>
    /// <param name="look">The look.</param>
    /// <param name="category">The shelf.</param>
    public static ShopItem ItemOf(SnakeLook look, ShopCategory category) => category switch
    {
        ShopCategory.Skin => Get(category, look.Skin.ToString()),
        ShopCategory.Pattern => Get(category, look.Pattern.ToString()),
        ShopCategory.Hat => Get(category, look.Hat.ToString()),
        ShopCategory.Eyes => Get(category, look.Eyes.ToString()),
        _ => Get(category, look.Trail.ToString()),
    };

    /// <summary>Returns the look with one item swapped in.</summary>
    /// <param name="look">Current look.</param>
    /// <param name="item">Item to wear.</param>
    public static SnakeLook Wear(SnakeLook look, ShopItem item) => item.Category switch
    {
        ShopCategory.Skin => look with { Skin = Enum.Parse<Skin>(item.Name) },
        ShopCategory.Pattern => look with { Pattern = Enum.Parse<Pattern>(item.Name) },
        ShopCategory.Hat => look with { Hat = Enum.Parse<Hat>(item.Name) },
        ShopCategory.Eyes => look with { Eyes = Enum.Parse<Eyes>(item.Name) },
        _ => look with { Trail = Enum.Parse<Trail>(item.Name) },
    };

    /// <summary>One item per enum value, in enum order, with its price.</summary>
    private static IEnumerable<ShopItem> Items<T>(ShopCategory category, IReadOnlyDictionary<T, int> prices)
        where T : struct, Enum =>
        Enum.GetValues<T>().Select(value => new ShopItem(category, value.ToString(), prices[value]));

    /// <summary>An item that must exist.</summary>
    private static ShopItem Get(ShopCategory category, string name) =>
        Find($"{category}.{name}") ?? throw new InvalidOperationException($"No item {category}.{name}.");
}
