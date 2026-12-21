using System;
using System.Linq;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Events;
using SlinkyEscape.Core.Shop;
using Xunit;

namespace SlinkyEscape.Tests;

public class ShopTests
{
    private static ShopItem Item(string id) => ShopCatalog.Find(id)!;

    [Fact]
    public void Every_shelf_has_one_free_item_and_every_enum_value_is_for_sale()
    {
        foreach (var category in Enum.GetValues<ShopCategory>())
        {
            Assert.Single(ShopCatalog.InCategory(category), item => item.IsFree);
        }

        var expected = Enum.GetValues<Skin>().Length + Enum.GetValues<Pattern>().Length + Enum.GetValues<Hat>().Length
            + Enum.GetValues<Eyes>().Length + Enum.GetValues<Trail>().Length;
        Assert.Equal(expected, ShopCatalog.All.Count);
        Assert.Equal(ShopCatalog.All.Count, ShopCatalog.All.Select(item => item.Id).Distinct().Count());
    }

    [Fact]
    public void The_free_items_make_the_plain_look()
    {
        var shop = new ShopProgress();

        Assert.Equal(SnakeLook.Plain, shop.Look);
        Assert.All(Enum.GetValues<ShopCategory>(), category => Assert.True(shop.IsWearing(ShopCatalog.ItemOf(SnakeLook.Plain, category))));
    }

    [Fact]
    public void Buying_spends_coins_and_wears_the_item()
    {
        var shop = new ShopProgress();
        shop.Earn(500);

        Assert.Equal(PurchaseResult.Bought, shop.Buy(Item("Hat.TopHat")));

        Assert.Equal(280, shop.Coins);
        Assert.Equal(Hat.TopHat, shop.Look.Hat);
        Assert.True(shop.Owns(Item("Hat.TopHat")));
    }

    [Fact]
    public void Items_cost_their_price_only_once()
    {
        var shop = new ShopProgress();
        shop.Earn(500);
        shop.Buy(Item("Hat.TopHat"));
        shop.Wear(Item("Hat.None"));

        Assert.Equal(PurchaseResult.AlreadyOwned, shop.Buy(Item("Hat.TopHat")));
        Assert.Equal(280, shop.Coins);
        Assert.Equal(Hat.TopHat, shop.Look.Hat);
    }

    [Fact]
    public void Nothing_happens_without_enough_coins()
    {
        var shop = new ShopProgress();
        shop.Earn(100);

        Assert.Equal(PurchaseResult.TooExpensive, shop.Buy(Item("Hat.Crown")));
        Assert.Equal(100, shop.Coins);
        Assert.Equal(Hat.None, shop.Look.Hat);
    }

    [Fact]
    public void Items_not_owned_cannot_be_worn()
    {
        var shop = new ShopProgress();

        shop.Wear(Item("Skin.Gold"));

        Assert.Equal(Skin.Emerald, shop.Look.Skin);
    }

    [Fact]
    public void Sanitize_drops_unknown_items_and_takes_off_what_is_not_owned()
    {
        var shop = new ShopProgress
        {
            Coins = -10,
            Owned = { "Hat.Crown", "Hat.Crown", "Spaceship.Rocket" },
            Look = new SnakeLook(Skin.Gold, (Pattern)77, Hat.Crown, Eyes.Normal, Trail.None),
        };

        shop.Sanitize();

        Assert.Equal(0, shop.Coins);
        Assert.Equal(new[] { "Hat.Crown" }, shop.Owned);
        Assert.Equal(Skin.Emerald, shop.Look.Skin);
        Assert.Equal(Pattern.Plain, shop.Look.Pattern);
        Assert.Equal(Hat.Crown, shop.Look.Hat);
    }

    [Fact]
    public void Escapes_pay_for_food_escaping_and_stars()
    {
        var caught = new EscapeResult(EndCause.Caught, 5, 10, 3, 30f, 80f, 15, 0);
        var perfect = new EscapeResult(EndCause.Escaped, 13, 10, 3, 60f, 80f, 31, 0);

        Assert.Equal(5 * Coins.PerFood, Coins.ForEscape(caught));
        Assert.Equal(13 * Coins.PerFood + Coins.EscapeBonus + 3 * Coins.PerStar, Coins.ForEscape(perfect));
    }

    [Fact]
    public void The_whole_shop_takes_about_two_hours_of_play()
    {
        // A typical escape lasts about a minute and pays about 50 coins (see the balance
        // simulation in the stages chapter): 80 to 160 escapes is roughly 1.5 to 3 hours.
        const int typicalCoins = 50;
        var escapes = ShopCatalog.TotalPrice / typicalCoins;

        Assert.InRange(escapes, 80, 160);
    }
}
