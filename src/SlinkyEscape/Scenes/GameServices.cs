using System;
using Microsoft.Xna.Framework;
using SlinkyEscape.Audio;
using SlinkyEscape.Core.Shop;
using SlinkyEscape.Core.Stages;
using SlinkyEscape.Input;
using SlinkyEscape.Localization;
using SlinkyEscape.Platform;
using SlinkyEscape.Rendering;
using SlinkyEscape.Settings;

namespace SlinkyEscape.Scenes;

/// <summary>
/// Everything a scene may use, created once in <see cref="SlinkyEscapeGame"/> (the composition root).
/// Scenes receive this object instead of reaching for globals, which keeps dependencies visible.
/// Methods that change settings also apply and save them, so scenes stay simple.
/// </summary>
public sealed class GameServices
{
    private readonly SlinkyEscapeGame _game;
    private readonly JsonFileStore<GameSettings> _settingsStore;
    private readonly JsonFileStore<StoryProgress> _storyStore;
    private readonly JsonFileStore<ShopProgress> _shopStore;

    /// <summary>Wires the services together.</summary>
    /// <param name="game">The MonoGame game (window, fullscreen, exit).</param>
    /// <param name="platform">What this system can do.</param>
    /// <param name="settings">Loaded settings.</param>
    /// <param name="settingsStore">Persists the settings.</param>
    /// <param name="story">Loaded story progress.</param>
    /// <param name="storyStore">Persists the story progress.</param>
    /// <param name="shop">Loaded wallet and wardrobe.</param>
    /// <param name="shopStore">Persists the wallet and wardrobe.</param>
    /// <param name="localizer">Translations.</param>
    /// <param name="audio">Sound effects.</param>
    /// <param name="music">Menu music.</param>
    /// <param name="renderer">Drawing.</param>
    /// <param name="input">Input snapshot.</param>
    /// <param name="scenes">Scene state machine.</param>
    public GameServices(
        SlinkyEscapeGame game,
        IGamePlatform platform,
        GameSettings settings,
        JsonFileStore<GameSettings> settingsStore,
        StoryProgress story,
        JsonFileStore<StoryProgress> storyStore,
        ShopProgress shop,
        JsonFileStore<ShopProgress> shopStore,
        Localizer localizer,
        AudioService audio,
        MusicService music,
        Renderer renderer,
        InputState input,
        SceneManager scenes)
    {
        _game = game;
        Platform = platform;
        _settingsStore = settingsStore;
        _storyStore = storyStore;
        _shopStore = shopStore;
        Settings = settings;
        Story = story;
        Shop = shop;
        Localizer = localizer;
        Audio = audio;
        Music = music;
        Renderer = renderer;
        Input = input;
        Scenes = scenes;
        Backdrop = new Backdrop(renderer.Width, renderer.Height);

        if (platform.DefaultControl == ControlScheme.Touch)
        {
            input.ExpectTouch();
        }
    }

    /// <summary>What this system can do.</summary>
    public IGamePlatform Platform { get; }

    /// <summary>Player preferences.</summary>
    public GameSettings Settings { get; }

    /// <summary>Story progress: stars and records per stage.</summary>
    public StoryProgress Story { get; private set; }

    /// <summary>Coins and cosmetics.</summary>
    public ShopProgress Shop { get; }

    /// <summary>Translations.</summary>
    public Localizer Localizer { get; }

    /// <summary>Sound effects.</summary>
    public AudioService Audio { get; }

    /// <summary>Menu music.</summary>
    public MusicService Music { get; }

    /// <summary>Drawing.</summary>
    public Renderer Renderer { get; }

    /// <summary>Input snapshot.</summary>
    public InputState Input { get; }

    /// <summary>Scene state machine.</summary>
    public SceneManager Scenes { get; }

    /// <summary>Animated background shared by the menus, so it doesn't restart between screens.</summary>
    public Backdrop Backdrop { get; }

    /// <summary>What the player's snake wears.</summary>
    public SnakeLook PlayerLook => Shop.Look;

    /// <summary>A random seed for a new escape.</summary>
    public static int NewSeed() => Random.Shared.Next();

    /// <summary>
    /// A hint about which key to press, or its touch version ("tap...") while the player is
    /// using a finger.
    /// </summary>
    /// <param name="key">Translation key; the touch version is <c>key.touch</c>.</param>
    public string Hint(string key) => Localizer.Get(Input.UsingTouch ? key + ".touch" : key);

    /// <summary>Changes the language and saves it.</summary>
    /// <param name="languageCode">Culture code.</param>
    public void SetLanguage(string languageCode)
    {
        Settings.Language = languageCode;
        Localizer.SetLanguage(languageCode);
        SaveSettings();
    }

    /// <summary>Changes the three volumes, applies and saves them.</summary>
    /// <param name="master">Overall volume.</param>
    /// <param name="music">Music volume.</param>
    /// <param name="sfx">Effects volume.</param>
    public void SetVolumes(int master, int music, int sfx)
    {
        Settings.MasterVolume = Math.Clamp(master, 0, GameSettings.MaxVolume);
        Settings.MusicVolume = Math.Clamp(music, 0, GameSettings.MaxVolume);
        Settings.SfxVolume = Math.Clamp(sfx, 0, GameSettings.MaxVolume);
        Audio.ApplySettings(Settings);
        Music.ApplySettings(Settings);
        SaveSettings();
    }

    /// <summary>Changes the control scheme and saves it.</summary>
    /// <param name="scheme">New device.</param>
    public void SetControl(ControlScheme scheme)
    {
        Settings.Control = scheme;
        SaveSettings();
    }

    /// <summary>Changes the theme, applies and saves it.</summary>
    /// <param name="theme">New theme.</param>
    public void SetTheme(ThemeId theme)
    {
        Settings.Theme = theme;
        Renderer.Theme = ThemeCatalog.Get(theme);
        SaveSettings();
    }

    /// <summary>Turns motion effects on or off and saves it.</summary>
    /// <param name="enabled">True to enable screen shake and particles.</param>
    public void SetVisualEffects(bool enabled)
    {
        Settings.VisualEffects = enabled;
        SaveSettings();
    }

    /// <summary>Switches between window and fullscreen and saves it.</summary>
    /// <param name="fullscreen">True for fullscreen.</param>
    public void SetFullscreen(bool fullscreen)
    {
        Settings.Fullscreen = fullscreen;
        _game.SetFullscreen(fullscreen);
        SaveSettings();
    }

    /// <summary>Saves the current settings (used after editing the quick play options).</summary>
    public void SaveSettings() => _settingsStore.Save(Settings);

    /// <summary>Saves the story progress.</summary>
    public void SaveStory() => _storyStore.Save(Story);

    /// <summary>Saves the wallet and wardrobe.</summary>
    public void SaveShop() => _shopStore.Save(Shop);

    /// <summary>Erases the story progress (stars and records). Coins and cosmetics are kept.</summary>
    public void ResetStory()
    {
        Story = new StoryProgress();
        SaveStory();
    }

    /// <summary>Shows or hides the mouse cursor.</summary>
    /// <param name="visible">True to show it.</param>
    public void SetMouseVisible(bool visible) => _game.IsMouseVisible = visible;

    /// <summary>Closes the game.</summary>
    public void Quit() => Platform.Quit(_game);
}
