namespace SlinkyEscape.Core.Shop;

/// <summary>Color of the snake's scales.</summary>
public enum Skin
{
    /// <summary>Emerald green (free).</summary>
    Emerald,

    /// <summary>Coral red.</summary>
    Coral,

    /// <summary>Banana yellow.</summary>
    Banana,

    /// <summary>Ocean blue.</summary>
    Ocean,

    /// <summary>Grape purple.</summary>
    Grape,

    /// <summary>Albino: white with pink eyes.</summary>
    Albino,

    /// <summary>Almost black, with a blue shine.</summary>
    Midnight,

    /// <summary>Every color, flowing along the body.</summary>
    Rainbow,

    /// <summary>Solid gold.</summary>
    Gold,
}

/// <summary>Markings drawn on the body.</summary>
public enum Pattern
{
    /// <summary>No markings (free).</summary>
    Plain,

    /// <summary>Dark bands across the body.</summary>
    Stripes,

    /// <summary>Round spots.</summary>
    Spots,

    /// <summary>Diamonds along the back, like a python.</summary>
    Diamonds,

    /// <summary>Bright rings, like a coral snake.</summary>
    Rings,

    /// <summary>A zigzag along the back.</summary>
    Zigzag,
}

/// <summary>Something on the snake's head.</summary>
public enum Hat
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>A baseball cap.</summary>
    Cap,

    /// <summary>A wool beanie with a pompom.</summary>
    Beanie,

    /// <summary>A striped party cone.</summary>
    PartyHat,

    /// <summary>A tall black top hat.</summary>
    TopHat,

    /// <summary>A big ribbon bow.</summary>
    Bow,

    /// <summary>A golden crown.</summary>
    Crown,
}

/// <summary>How the snake's eyes look.</summary>
public enum Eyes
{
    /// <summary>Plain round eyes (free).</summary>
    Normal,

    /// <summary>Half-closed, unimpressed.</summary>
    Sleepy,

    /// <summary>Dark sunglasses.</summary>
    Sunglasses,

    /// <summary>Big wobbly googly eyes.</summary>
    Googly,

    /// <summary>Heart-shaped eyes.</summary>
    Hearts,

    /// <summary>Long eyelashes.</summary>
    Lashes,
}

/// <summary>What the snake leaves behind as it slithers.</summary>
public enum Trail
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Aquarium bubbles.</summary>
    Bubbles,

    /// <summary>Twinkling sparkles.</summary>
    Sparkles,

    /// <summary>Little hearts.</summary>
    Hearts,

    /// <summary>Cookie crumbs.</summary>
    Crumbs,
}

/// <summary>Everything the snake wears.</summary>
/// <param name="Skin">Scale color.</param>
/// <param name="Pattern">Markings.</param>
/// <param name="Hat">Head item.</param>
/// <param name="Eyes">Eye style.</param>
/// <param name="Trail">Trail behind the snake.</param>
public readonly record struct SnakeLook(Skin Skin, Pattern Pattern, Hat Hat, Eyes Eyes, Trail Trail)
{
    /// <summary>A plain green snake.</summary>
    public static SnakeLook Plain => new(Skin.Emerald, Pattern.Plain, Hat.None, Eyes.Normal, Trail.None);
}
