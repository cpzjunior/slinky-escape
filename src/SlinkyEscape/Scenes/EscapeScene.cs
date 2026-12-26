using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SlinkyEscape.Audio;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Controllers;
using SlinkyEscape.Core.Events;
using SlinkyEscape.Core.Stages;
using SlinkyEscape.Input;
using SlinkyEscape.Rendering;
using SlinkyEscape.Settings;
using SlinkyEscape.UI;

namespace SlinkyEscape.Scenes;

/// <summary>What to play and where to go afterwards.</summary>
/// <param name="Stage">Stage (level and look).</param>
/// <param name="Rules">Rules (the stage's own, or changed by quick play).</param>
/// <param name="IsStory">True for story escapes: only these record stars.</param>
/// <param name="Seed">Seed of the escape.</param>
/// <param name="ReturnTo">Scene the result screen goes back to.</param>
public sealed record EscapeSetup(StageId Stage, EscapeRules Rules, bool IsStory, int Seed, IScene ReturnTo);

/// <summary>
/// Hosts one <see cref="EscapeRun"/>: feeds it the controller's commands, listens to its events
/// for sound and visual feedback, and draws it. The rules live in Core, not here.
/// </summary>
public sealed class EscapeScene : Scene
{
    private const float EndDelaySeconds = 1.8f;
    private const float BannerSeconds = 2f;
    private const float TrailPuffSeconds = 0.06f;

    /// <summary>How dark the arena is outside the light, from 0 to 1.</summary>
    private const float Darkness = 0.94f;

    /// <summary>Radius of the glow around whoever carries a flashlight, so the net is visible too.</summary>
    private const float CarrierGlow = 62f;

    /// <summary>How fast a flashlight swings toward where its owner looks, in radians per second.</summary>
    private const float FlashlightTurnSpeed = 5f;

    private readonly EscapeSetup _setup;
    private readonly EventBus _events = new();
    private readonly EscapeRun _run;
    private readonly Menu _pauseMenu;
    private readonly EscapeEffects _effects = new();
    private readonly List<IDisposable> _subscriptions = new();
    private readonly List<System.Numerics.Vector2> _sliding = new();
    private readonly List<Vector2> _segmentBuffer = new();
    private readonly float[] _flashlightAngles;
    private readonly List<LightSpot> _lights = new();
    private readonly List<LightRay> _rays = new();
    private readonly List<VertexPositionColor> _beams = new();

    private ISnakeController _controller = null!;
    private bool _paused;
    private float _time;
    private float _endTimer;
    private float _trailTimer;
    private string? _banner;
    private Color _bannerColor;
    private float _bannerTimer;
    private EscapeEnded? _ending;

    /// <summary>Creates the escape described by the setup.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What to play.</param>
    public EscapeScene(GameServices services, EscapeSetup setup)
        : base(services)
    {
        _setup = setup;
        _run = new EscapeRun(StageCatalog.Get(setup.Stage).CreateMap(), setup.Rules, _events, setup.Seed);
        _flashlightAngles = new float[_run.Chasers.Count];
        for (var i = 0; i < _flashlightAngles.Length; i++)
        {
            _flashlightAngles[i] = Geometry.AngleOf(_run.Chasers[i].Facing);
        }

        _pauseMenu = new Menu { Top = 300f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.restart"), Restart))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(_setup.ReturnTo)));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    /// <inheritdoc />
    public override void Enter()
    {
        // Re-read on every entry: the player may have changed controls in pause → options.
        _controller = SnakeControllerFactory.Create(Services.Settings.Control, Input);
        _effects.MotionEnabled = Services.Settings.VisualEffects;
        var theme = Services.Renderer.Theme;

        _subscriptions.Add(_events.Subscribe<CountdownTicked>(_ => Services.Audio.Play(SoundCue.Countdown)));
        _subscriptions.Add(_events.Subscribe<EscapeStarted>(_ => Services.Audio.Play(SoundCue.Go)));
        _subscriptions.Add(_events.Subscribe<ChasersWoke>(_ => ShowBanner(Text.Get(ChasersWokeKey()), theme.Bad)));
        _subscriptions.Add(_events.Subscribe<FoodEaten>(OnFoodEaten));
        _subscriptions.Add(_events.Subscribe<SpecialEaten>(OnSpecialEaten));
        _subscriptions.Add(_events.Subscribe<ExitOpened>(_ =>
        {
            Services.Audio.Play(SoundCue.ExitOpen);
            ShowBanner(Text.Get("escape.exitOpen"), theme.Good);
        }));
        _subscriptions.Add(_events.Subscribe<SnakeBumped>(bump =>
        {
            Services.Audio.Play(SoundCue.Bump);
            _effects.Shake(6f);
            _effects.Float(ArenaLayout.ToScreen(bump.Position), Text.Get("escape.minusFood"), theme.Bad);
        }));
        _subscriptions.Add(_events.Subscribe<TailCut>(cut =>
        {
            Services.Audio.Play(SoundCue.TailCut);
            _effects.Shake(5f);
            var at = ArenaLayout.ToScreen(cut.Position);
            _effects.Burst(at, SnakeArt.SkinColor(Services.PlayerLook.Skin, 0, _time), 14, 160f);
            _effects.Float(at, Text.Get("escape.minusFood"), theme.Bad);
            ShowBanner(Text.Get(cut.ByCar ? "escape.tailCar" : "escape.tailStepped"), theme.Bad);
        }));
        _subscriptions.Add(_events.Subscribe<DogBarked>(_ => Services.Audio.Play(SoundCue.Bark)));
        _subscriptions.Add(_events.Subscribe<EscapeEnded>(OnEnded));
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        Services.SetMouseVisible(true);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        var dt = MathF.Min(deltaSeconds, EscapeRun.MaxStepSeconds);
        Services.SetMouseVisible(_paused || Services.Settings.Control != ControlScheme.Mouse || _run.Phase == EscapePhase.Over);

        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if ((Input.Pause || PauseButtonTapped()) && _run.Phase != EscapePhase.Over)
        {
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && (Input.DebugForceWin || Input.DebugForceLoss))
        {
            _run.ForceEnd(Input.DebugForceWin);
        }

        _time += dt;
        _run.Update(dt, _controller.GetCommand(_run, dt));
        _effects.Update(dt);
        TurnFlashlights(dt);
        _bannerTimer = MathF.Max(0f, _bannerTimer - dt);
        LeaveTrail(dt);

        if (_ending is { } ending)
        {
            _endTimer += dt;
            if (_endTimer > EndDelaySeconds)
            {
                Services.Scenes.Switch(new ResultScene(Services, _setup, ending));
            }
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var shake = _effects.ShakeOffset;
        ArenaArt.DrawTiles(renderer, _run, _setup.Stage, _time, shake);
        ArenaArt.DrawExit(renderer, _run, _setup.Stage, _time, shake);
        _effects.DrawParticles(renderer);
        ArenaArt.DrawPickups(renderer, _run, _time, shake);
        DrawSnake(renderer, shake);
        ArenaArt.DrawWalkers(renderer, _run, _time, shake);
        ArenaArt.DrawVehicles(renderer, _run, shake);
        ArenaArt.DrawChasers(renderer, _run, _time, shake);

        if (_run.Rules.VisionRadius > 0f)
        {
            DrawDarkness(renderer, shake);
        }

        _effects.DrawTexts(renderer);
        EscapeHud.Draw(renderer, Text, _run, _setup, _time, hasPauseButton: ShowsTouchControls);
        DrawTouchControls(renderer);
        DrawCenterMessages(renderer);

        if (GameInfo.IsDebugBuild)
        {
            // On a dark strip: the walls of some stages are as light as the text.
            const float scale = 0.45f;
            var hint = Text.Get("debug.hint");
            var width = renderer.MeasureWidth(renderer.UiFont, hint, scale) + 16f;
            renderer.FillRect(1280f - width, 698f, width, 22f, Color.Black * 0.65f);
            renderer.DrawText(renderer.UiFont, hint, new Vector2(1272f, 700f), renderer.Theme.Accent, TextAlign.Right, scale);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 170f), renderer.Theme.Text, TextAlign.Center, 0.8f);
            _pauseMenu.Draw(renderer);
            ScreenDrawing.DrawFooter(renderer, Text.Get(ControlSchemes.HelpKey(Services.Settings.Control)));
        }
    }

    /// <summary>
    /// Swings every flashlight toward where its owner looks. A chaser turns at once when it picks
    /// another route; a beam that jumped with it would flicker across the whole tunnel.
    /// </summary>
    private void TurnFlashlights(float dt)
    {
        for (var i = 0; i < _flashlightAngles.Length; i++)
        {
            if (_run.Chasers[i].IsFrozen)
            {
                continue;
            }

            // WrapAngle picks the short way around.
            var turn = MathHelper.WrapAngle(Geometry.AngleOf(_run.Chasers[i].Facing) - _flashlightAngles[i]);
            _flashlightAngles[i] += Math.Clamp(turn, -FlashlightTurnSpeed * dt, FlashlightTurnSpeed * dt);
        }
    }

    /// <summary>
    /// The dark arena: a small glow around the snake's head and the flashlights of the chasers.
    /// Light only shows things to the player; the chasers know where the snake is without it.
    /// </summary>
    private void DrawDarkness(Renderer renderer, Vector2 shake)
    {
        _lights.Clear();
        _beams.Clear();
        _lights.Add(new LightSpot(ArenaLayout.ToScreen(_sliding[0]) + shake, _run.Rules.VisionRadius));

        if (_run.Rules.FlashlightRange > 0f)
        {
            Span<Vector2> ends = stackalloc Vector2[LightCone.RayCount];
            Span<float> strengths = stackalloc float[LightCone.RayCount];
            for (var i = 0; i < _run.Chasers.Count; i++)
            {
                var chaser = _run.Chasers[i];
                if (!chaser.Profile.CarriesFlashlight)
                {
                    continue;
                }

                LightCone.Trace(_run.Map, chaser.Position, _flashlightAngles[i], _run.Rules.FlashlightRange, _rays);
                for (var ray = 0; ray < _rays.Count; ray++)
                {
                    ends[ray] = ArenaLayout.ToScreen(_rays[ray].End) + shake;
                    strengths[ray] = _rays[ray].Strength;
                }

                var center = ArenaLayout.ToScreen(chaser.Position) + shake;
                _lights.Add(new LightSpot(center, CarrierGlow));
                Renderer.AddBeam(_beams, center, ends, strengths);
                ArenaArt.DrawFlashlight(renderer, center, _flashlightAngles[i]);
            }
        }

        renderer.DrawDarkness(ArenaLayout.Bounds, Darkness, _lights, _beams);
    }

    private void DrawSnake(Renderer renderer, Vector2 shake)
    {
        var snake = _run.Snake;

        // Blinks while protected after a bump (and while stopped, waiting for a direction).
        var blinking = _run.InvulnerableSecondsLeft > 0f || _run.IsStopped;
        var opacity = blinking && _time * 12f % 2f < 1f ? 0.35f : 1f;

        // The squares slide from the last step to the current one, so the snake glides.
        snake.Interpolate(_run.StepProgress, _sliding);
        _segmentBuffer.Clear();
        for (var i = 1; i < _sliding.Count; i++)
        {
            _segmentBuffer.Add(ArenaLayout.ToScreen(_sliding[i]) + shake);
        }

        var head = ArenaLayout.ToScreen(_sliding[0]) + shake;
        if (_run.ShieldSecondsLeft > 0f)
        {
            renderer.DrawRing(head, 20f + MathF.Sin(_time * 8f) * 2f, 3f, new Color(120, 200, 255) * 0.9f);
        }

        if (_run.PepperSecondsLeft > 0f)
        {
            renderer.FillCircle(head, 20f, new Color(255, 120, 40) * 0.35f);
        }

        SnakeArt.Draw(renderer, head, snake.Heading, _segmentBuffer, Services.PlayerLook, _time, opacity);
        if (_run.IsStopped)
        {
            // A hint that the snake waits for a direction.
            renderer.DrawTextCentered(renderer.UiFont, "?", head + new Vector2(0f, -28f), renderer.Theme.Accent, 0.8f);
        }
    }

    /// <summary>Opens the pause menu, unless the escape is over or already paused.</summary>
    public void Pause()
    {
        if (_paused || _run.Phase == EscapePhase.Over)
        {
            return;
        }

        _paused = true;
        _pauseMenu.Select(0);
        Services.Audio.Play(SoundCue.MenuBack);
    }

    /// <summary>True if the touch controls are on the screen.</summary>
    private bool ShowsTouchControls => Services.Settings.Control == ControlScheme.Touch || Input.UsingTouch;

    /// <summary>True on the frame a finger taps the pause button.</summary>
    private bool PauseButtonTapped() => Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position));

    /// <summary>The pause button and, only while a finger is down, the stick: the arena needs all the room.</summary>
    private void DrawTouchControls(Renderer renderer)
    {
        if (!ShowsTouchControls)
        {
            return;
        }

        if (!_paused && _controller is TouchSnakeController { Stick: { IsHeld: true } stick })
        {
            renderer.DrawRing(stick.Center, TouchStick.Radius, 4f, Color.White * 0.25f);
            renderer.FillCircle(stick.Finger, 24f, Color.White * 0.25f);
        }

        var theme = renderer.Theme;
        renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Line);
        renderer.FillRect(TouchLayout.Pause.X - 10f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
        renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
    }

    private void DrawCenterMessages(Renderer renderer)
    {
        var theme = renderer.Theme;
        if (_run.Phase == EscapePhase.Countdown)
        {
            var number = ((int)MathF.Ceiling(_run.CountdownLeft)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            renderer.DrawTextCentered(renderer.ScoreFont, number, new Vector2(640f, 380f), theme.Accent);
            renderer.DrawTextCentered(renderer.UiFont, Text.Get(ControlSchemes.HelpKey(Services.Settings.Control)), new Vector2(640f, 470f), theme.Text, 0.75f);
            return;
        }

        if (_run.ElapsedSeconds < 0.7f)
        {
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get("escape.go"), new Vector2(640f, 380f), theme.Accent);
        }

        if (_ending is { } ending)
        {
            var key = ending.Result.Escaped ? "escape.escaped" : ending.Result.Cause == EndCause.Caught ? "escape.caught" : "escape.crashed";
            var color = ending.Result.Escaped ? theme.Good : theme.Bad;
            renderer.FillRect(0f, 330f, 1280f, 100f, Color.Black * 0.55f);
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get(key), new Vector2(640f, 380f), color);
            return;
        }

        if (_bannerTimer > 0f && _banner is not null)
        {
            var alpha = MathF.Min(1f, _bannerTimer * 2f);
            var width = renderer.MeasureWidth(renderer.UiFont, _banner, 0.85f) + 40f;
            renderer.FillRect(640f - width / 2f, 96f, width, 40f, Color.Black * 0.55f * alpha);
            renderer.DrawTextCentered(renderer.UiFont, _banner, new Vector2(640f, 116f), _bannerColor * alpha, 0.85f);
        }
    }

    private void OnFoodEaten(FoodEaten food)
    {
        Services.Audio.Play(SoundCue.Eat, pitch: Math.Clamp((food.Eaten - food.Goal / 2f) / food.Goal, -0.4f, 0.6f));
        var at = ArenaLayout.ToScreen(food.Position);
        _effects.Burst(at, new Color(230, 200, 140), 8, 90f);
        _effects.Float(at, Text.Get("escape.plusFood"), Services.Renderer.Theme.Good);
    }

    private void OnSpecialEaten(SpecialEaten special)
    {
        Services.Audio.Play(special.Kind == SpecialKind.Bell ? SoundCue.Bell : SoundCue.Special);
        _effects.Burst(ArenaLayout.ToScreen(special.Position), new Color(255, 240, 160), 16, 150f);
        ShowBanner(Text.Get($"special.{special.Kind}.eaten"), Services.Renderer.Theme.Accent);
    }

    private void OnEnded(EscapeEnded ended)
    {
        _ending = ended;
        _endTimer = 0f;
        Services.Audio.Play(ended.Result.Escaped ? SoundCue.Escaped : SoundCue.Lost);
        var at = ArenaLayout.ToScreen(ended.Position);
        if (ended.Result.Escaped)
        {
            _effects.Burst(at, new Color(120, 255, 140), 40, 220f);
        }
        else
        {
            _effects.Shake(12f);
            _effects.Burst(at, Services.Renderer.Theme.Bad, 24, 180f);
        }
    }

    /// <summary>Drops trail particles behind the tail while the snake moves.</summary>
    private void LeaveTrail(float dt)
    {
        if (_run.Phase != EscapePhase.Running || _run.Snake.Segments.Count == 0)
        {
            return;
        }

        _trailTimer -= dt;
        if (_trailTimer > 0f)
        {
            return;
        }

        _trailTimer = TrailPuffSeconds;
        var tail = _run.Snake.Segments[^1];
        _effects.TrailPuff(ArenaLayout.ToScreen(tail), Services.PlayerLook.Trail);
    }

    /// <summary>The "they noticed you" line depends on who is chasing.</summary>
    private string ChasersWokeKey() => _run.Chasers.Count switch
    {
        0 => "escape.alone",
        1 => $"escape.woke.{_run.Chasers[0].Profile.Kind}",
        _ => "escape.woke.many",
    };

    private void ShowBanner(string text, Color color)
    {
        _banner = text;
        _bannerColor = color;
        _bannerTimer = BannerSeconds;
    }

    private void Resume()
    {
        _paused = false;
        Services.Audio.Play(SoundCue.MenuConfirm);
    }

    private void Restart() =>
        Services.Scenes.Switch(new EscapeScene(Services, _setup with { Seed = GameServices.NewSeed() }));
}
