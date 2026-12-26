using System;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Controllers;
using SlinkyEscape.Rendering;
using SlinkyEscape.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using NVector2 = System.Numerics.Vector2;

namespace SlinkyEscape.Input;

/// <summary>Creates the controller that matches the player's chosen <see cref="ControlScheme"/>.</summary>
public static class SnakeControllerFactory
{
    /// <summary>Returns a controller for a scheme.</summary>
    /// <param name="scheme">Chosen device.</param>
    /// <param name="input">Shared input snapshot.</param>
    public static ISnakeController Create(ControlScheme scheme, InputState input) => scheme switch
    {
        ControlScheme.Mouse => new MouseSnakeController(input),
        ControlScheme.Gamepad => new GamePadSnakeController(input),
        ControlScheme.Touch => new TouchSnakeController(input),
        _ => new KeyboardSnakeController(input),
    };
}

/// <summary>
/// Arrow keys or WASD point the snake. With two keys held, the escape takes the one that
/// turns the snake (see <c>MoveGrid.Quantize</c>). Nothing pressed: it keeps going straight.
/// </summary>
public sealed class KeyboardSnakeController : ISnakeController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public KeyboardSnakeController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public SnakeCommand GetCommand(IEscapeView escape, float deltaSeconds)
    {
        var direction = NVector2.Zero;
        if (_input.IsDown(Keys.W) || _input.IsDown(Keys.Up))
        {
            direction.Y -= 1f;
        }

        if (_input.IsDown(Keys.S) || _input.IsDown(Keys.Down))
        {
            direction.Y += 1f;
        }

        if (_input.IsDown(Keys.A) || _input.IsDown(Keys.Left))
        {
            direction.X -= 1f;
        }

        if (_input.IsDown(Keys.D) || _input.IsDown(Keys.Right))
        {
            direction.X += 1f;
        }

        return new SnakeCommand(direction);
    }
}

/// <summary>The snake heads toward the mouse cursor, turning at right angles; with the cursor on the head it goes straight.</summary>
public sealed class MouseSnakeController : ISnakeController
{
    /// <summary>A cursor closer than this to the head is ignored (it would make the snake spin).</summary>
    private const float DeadZone = 18f;

    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public MouseSnakeController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public SnakeCommand GetCommand(IEscapeView escape, float deltaSeconds)
    {
        var toCursor = ArenaLayout.ToArena(_input.MousePosition) - escape.Snake.Head;
        return toCursor.Length() < DeadZone ? SnakeCommand.Straight : new SnakeCommand(toCursor);
    }
}

/// <summary>The left stick or the D-pad points the snake.</summary>
public sealed class GamePadSnakeController : ISnakeController
{
    private const float DeadZone = 0.3f;
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public GamePadSnakeController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public SnakeCommand GetCommand(IEscapeView escape, float deltaSeconds)
    {
        var dpad = NVector2.Zero;
        if (_input.IsDown(Buttons.DPadUp))
        {
            dpad.Y -= 1f;
        }

        if (_input.IsDown(Buttons.DPadDown))
        {
            dpad.Y += 1f;
        }

        if (_input.IsDown(Buttons.DPadLeft))
        {
            dpad.X -= 1f;
        }

        if (_input.IsDown(Buttons.DPadRight))
        {
            dpad.X += 1f;
        }

        if (dpad != NVector2.Zero)
        {
            return new SnakeCommand(dpad);
        }

        // Stick Y is positive when pushed up; screen Y grows downward.
        var thumb = _input.Pad.ThumbSticks.Left;
        var stick = new NVector2(thumb.X, -thumb.Y);
        return stick.Length() < DeadZone ? SnakeCommand.Straight : new SnakeCommand(stick);
    }
}

/// <summary>
/// A swipe anywhere turns the snake, which keeps going that way after the finger leaves, as with a key.
/// A finger that never leaves works as a stick: whoever prefers it does not need another option.
/// </summary>
public sealed class TouchSnakeController : ISnakeController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public TouchSnakeController(InputState input)
    {
        _input = input;
    }

    /// <summary>The stick, which is also drawn.</summary>
    public TouchStick Stick { get; } = new(TouchLayout.IsOnStick);

    /// <inheritdoc />
    public SnakeCommand GetCommand(IEscapeView escape, float deltaSeconds)
    {
        var push = Stick.Read(_input.Touches);
        return push == Vector2.Zero ? SnakeCommand.Straight : new SnakeCommand(new NVector2(push.X, push.Y));
    }
}

/// <summary>Helpers to describe a control scheme on screen.</summary>
public static class ControlSchemes
{
    /// <summary>Translation key of the scheme's name.</summary>
    /// <param name="scheme">The scheme.</param>
    public static string NameKey(ControlScheme scheme) => scheme switch
    {
        ControlScheme.Mouse => "control.mouse",
        ControlScheme.Gamepad => "control.gamepad",
        ControlScheme.Keyboard => "control.keyboard",
        ControlScheme.Touch => "control.touch",
        _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown control scheme."),
    };

    /// <summary>Translation key of the scheme's help line.</summary>
    /// <param name="scheme">The scheme.</param>
    public static string HelpKey(ControlScheme scheme) => NameKey(scheme) + ".help";
}
