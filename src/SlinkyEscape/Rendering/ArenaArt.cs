using System;
using Microsoft.Xna.Framework;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Chasers;
using SlinkyEscape.Core.Stages;

namespace SlinkyEscape.Rendering;

/// <summary>
/// Draws a level and everything on it with primitive shapes: tiles, the exit, food, special
/// items, chasers, cars and pedestrians. The snake has its own class, <see cref="SnakeArt"/>.
/// </summary>
public static class ArenaArt
{
    /// <summary>Clothes colors of pedestrians, picked by their variant.</summary>
    private static readonly Color[] WalkerColors =
    {
        new(220, 90, 80), new(80, 140, 220), new(240, 190, 70), new(130, 190, 110),
    };

    /// <summary>Body colors of cars, picked by their variant.</summary>
    private static readonly Color[] CarColors =
    {
        new(210, 60, 60), new(60, 120, 210), new(240, 200, 60), new(230, 230, 236),
    };

    /// <summary>Draws the floor, walls, furniture and special tiles.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="run">The escape.</param>
    /// <param name="stage">Stage (for its look).</param>
    /// <param name="time">Seconds, for animations.</param>
    /// <param name="shake">Screen shake offset.</param>
    public static void DrawTiles(Renderer renderer, EscapeRun run, StageId stage, float time, Vector2 shake)
    {
        var palette = StagePalettes.Get(stage);
        var map = run.Map;
        for (var row = 0; row < StageMap.Rows; row++)
        {
            for (var column = 0; column < StageMap.Columns; column++)
            {
                var cell = new Cell(column, row);
                var bounds = ArenaLayout.CellBounds(cell);
                bounds.X += (int)shake.X;
                bounds.Y += (int)shake.Y;
                DrawTile(renderer, run, stage, palette, map.TileAt(cell), cell, bounds, time);
            }
        }

        DrawLaneMarkings(renderer, map, shake);
    }

    /// <summary>Draws the exit: closed (a door, a gate, a ladder) or open and glowing.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="run">The escape.</param>
    /// <param name="stage">Stage (for its look).</param>
    /// <param name="time">Seconds, for the glow.</param>
    /// <param name="shake">Screen shake offset.</param>
    public static void DrawExit(Renderer renderer, EscapeRun run, StageId stage, float time, Vector2 shake)
    {
        var palette = StagePalettes.Get(stage);
        foreach (var cell in run.Map.ExitCells)
        {
            var bounds = ArenaLayout.CellBounds(cell);
            bounds.X += (int)shake.X;
            bounds.Y += (int)shake.Y;
            if (!run.ExitOpen)
            {
                renderer.FillRect(bounds, palette.Exit);
                renderer.DrawRectOutline(bounds, SnakeArt.Shade(palette.Exit, 0.6f), 3);
                renderer.FillCircle(new Vector2(bounds.Center.X, bounds.Center.Y), 4f, new Color(240, 200, 80));
                continue;
            }

            var glow = 0.5f + 0.5f * MathF.Sin(time * 6f);
            renderer.FillRect(bounds, palette.Floor);
            renderer.FillRect(bounds, new Color(120, 255, 140) * (0.35f + 0.35f * glow));
        }

        if (run.ExitOpen)
        {
            // An arrow pointing out of the arena, from the exit's center.
            var center = ArenaLayout.ToScreen(run.Map.ExitCenter) + shake;
            var arena = ArenaLayout.Bounds;
            var outward = new Vector2(
                center.X < arena.Left + 60 ? -1f : center.X > arena.Right - 60 ? 1f : 0f,
                center.Y < arena.Top + 60 ? -1f : center.Y > arena.Bottom - 60 ? 1f : 0f);
            var bob = MathF.Sin(time * 5f) * 6f;
            var tip = center - outward * (50f + bob);
            var tail = tip - outward * 26f;
            var side = new Vector2(-outward.Y, outward.X);
            var green = new Color(120, 255, 140);
            renderer.DrawLine(tail, tip, 6f, green);
            renderer.DrawLine(tip, tip - outward * 12f + side * 12f, 6f, green);
            renderer.DrawLine(tip, tip - outward * 12f - side * 12f, 6f, green);
        }
    }

    /// <summary>Draws the food and the special items.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="run">The escape.</param>
    /// <param name="time">Seconds, for the bobbing.</param>
    /// <param name="shake">Screen shake offset.</param>
    public static void DrawPickups(Renderer renderer, EscapeRun run, float time, Vector2 shake)
    {
        foreach (var food in run.Foods)
        {
            var center = ArenaLayout.ToScreen(food.Position) + shake + new Vector2(0f, MathF.Sin(time * 3f + food.Position.X) * 2f);
            DrawFood(renderer, center, food.Variant, 1f);
        }

        foreach (var special in run.Specials)
        {
            var left = run.Rules.SpecialLifetimeSeconds - special.AgeSeconds;

            // Blinks during its last two seconds, as a warning that it is about to vanish.
            if (left < 2f && time * 8f % 2f < 1f)
            {
                continue;
            }

            var center = ArenaLayout.ToScreen(special.Position) + shake;
            renderer.FillCircle(center, 17f + MathF.Sin(time * 5f) * 2f, Color.White * 0.25f);
            DrawSpecial(renderer, center, special.Kind, 1f);
        }
    }

    /// <summary>Draws a food item.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Screen position.</param>
    /// <param name="variant">Which food (0 to 3).</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawFood(Renderer renderer, Vector2 center, int variant, float scale)
    {
        // A shadow and a dark outline (the same shape, a little bigger) keep every food visible
        // on every floor: a cookie on a wooden floor is brown on brown.
        const float outline = 2.5f;
        var dark = new Color(48, 28, 20);
        renderer.FillCircle(center + new Vector2(0f, 5f) * scale, 12f * scale, Color.Black * 0.25f);
        switch (variant % 4)
        {
            case 0: // A cookie with chocolate chips.
                renderer.FillCircle(center, (10f + outline) * scale, dark);
                renderer.FillCircle(center, 10f * scale, new Color(226, 174, 108));
                renderer.FillCircle(center + new Vector2(-3f, -3f) * scale, 2f * scale, new Color(80, 50, 30));
                renderer.FillCircle(center + new Vector2(4f, 1f) * scale, 2f * scale, new Color(80, 50, 30));
                renderer.FillCircle(center + new Vector2(-1f, 5f) * scale, 2f * scale, new Color(80, 50, 30));
                break;
            case 1: // A sausage.
                DrawSausage(renderer, center, scale, outline, dark);
                DrawSausage(renderer, center, scale, 0f, new Color(236, 112, 98));
                break;
            case 2: // A fried egg.
                renderer.FillCircle(center, (10f + outline) * scale, dark);
                renderer.FillCircle(center, 10f * scale, new Color(250, 250, 245));
                renderer.FillCircle(center + new Vector2(1f, -1f) * scale, 4.5f * scale, new Color(250, 190, 40));
                break;
            default: // A little fish.
                DrawFish(renderer, center, scale, outline, dark);
                DrawFish(renderer, center, scale, 0f, new Color(250, 150, 60));
                renderer.FillCircle(center + new Vector2(3f, -2f) * scale, 1.5f * scale, new Color(30, 30, 30));
                break;
        }
    }

    /// <summary>The shape of a sausage in one color, grown by some pixels to draw its outline.</summary>
    private static void DrawSausage(Renderer renderer, Vector2 center, float scale, float grow, Color color)
    {
        renderer.FillRotatedRect(center, new Vector2(16f, 9f + grow * 2f) * scale, 0.5f, color);
        renderer.FillCircle(center + new Vector2(-7f, -3.8f) * scale, (4.5f + grow) * scale, color);
        renderer.FillCircle(center + new Vector2(7f, 3.8f) * scale, (4.5f + grow) * scale, color);
    }

    /// <summary>The shape of a little fish in one color, grown by some pixels to draw its outline.</summary>
    private static void DrawFish(Renderer renderer, Vector2 center, float scale, float grow, Color color)
    {
        renderer.FillCircle(center, (7f + grow) * scale, color);
        renderer.FillRotatedRect(center + new Vector2(-9f, 0f) * scale, new Vector2(7f + grow * 2f, 7f + grow * 2f) * scale, MathF.PI / 4f, color);
    }

    /// <summary>Draws a special item.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Screen position.</param>
    /// <param name="kind">Which item.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawSpecial(Renderer renderer, Vector2 center, SpecialKind kind, float scale)
    {
        switch (kind)
        {
            case SpecialKind.Pepper:
                renderer.FillRotatedRect(center, new Vector2(18f, 9f) * scale, -0.6f, new Color(220, 40, 40));
                renderer.FillCircle(center + new Vector2(7f, -6f) * scale, 5f * scale, new Color(220, 40, 40));
                renderer.FillRotatedRect(center + new Vector2(11f, -10f) * scale, new Vector2(6f, 3f) * scale, -0.9f, new Color(60, 150, 60));
                break;
            case SpecialKind.Ice:
                renderer.FillRotatedRect(center, new Vector2(16f, 16f) * scale, 0.2f, new Color(190, 230, 250));
                renderer.FillRotatedRect(center + new Vector2(-3f, -3f) * scale, new Vector2(5f, 5f) * scale, 0.2f, Color.White);
                break;
            case SpecialKind.Shield:
                // A bubble with a shine: the snake becomes untouchable.
                renderer.FillCircle(center, 11f * scale, new Color(120, 200, 255) * 0.6f);
                renderer.DrawRing(center, 11f * scale, 2.5f * scale, new Color(170, 225, 255));
                renderer.FillCircle(center + new Vector2(-4f, -4f) * scale, 3f * scale, Color.White * 0.9f);
                break;
            default:
                renderer.FillCircle(center, 10f * scale, new Color(240, 200, 60));
                renderer.FillCircle(center + new Vector2(0f, -10f) * scale, 3f * scale, new Color(200, 160, 40));
                renderer.FillCircle(center + new Vector2(0f, 4f) * scale, 3f * scale, new Color(140, 100, 20));
                break;
        }
    }

    /// <summary>Draws the pedestrians.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="run">The escape.</param>
    /// <param name="time">Seconds, for the walking swing.</param>
    /// <param name="shake">Screen shake offset.</param>
    public static void DrawWalkers(Renderer renderer, EscapeRun run, float time, Vector2 shake)
    {
        foreach (var walker in run.Walkers)
        {
            var center = ArenaLayout.ToScreen(walker.Position) + shake;
            var facing = new Vector2(walker.Direction, 0f);
            DrawPerson(renderer, center, facing, WalkerColors[walker.Variant % WalkerColors.Length], new Color(90, 60, 40), time * 6f + center.X * 0.1f, true);

            // Shopping bag.
            renderer.FillRotatedRect(center + new Vector2(0f, 15f), new Vector2(9f, 8f), 0f, new Color(240, 230, 200));
        }
    }

    /// <summary>Draws the cars.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="run">The escape.</param>
    /// <param name="shake">Screen shake offset.</param>
    public static void DrawVehicles(Renderer renderer, EscapeRun run, Vector2 shake)
    {
        foreach (var vehicle in run.Vehicles)
        {
            var center = ArenaLayout.ToScreen(vehicle.Center) + shake;
            var body = CarColors[vehicle.Variant % CarColors.Length];
            var front = new Vector2(vehicle.Direction, 0f);
            renderer.FillRotatedRect(center + new Vector2(0f, 3f), new Vector2(Vehicle.Length, Vehicle.Width), 0f, Color.Black * 0.3f);
            renderer.FillRotatedRect(center, new Vector2(Vehicle.Length, Vehicle.Width), 0f, body);
            renderer.FillRotatedRect(center + front * 6f, new Vector2(30f, Vehicle.Width - 8f), 0f, SnakeArt.Shade(body, 0.75f));
            renderer.FillRotatedRect(center + front * 18f, new Vector2(8f, Vehicle.Width - 10f), 0f, new Color(150, 200, 230));
            renderer.FillRotatedRect(center - front * 10f, new Vector2(6f, Vehicle.Width - 10f), 0f, new Color(120, 170, 200));
            var nose = center + front * (Vehicle.Length / 2f - 3f);
            renderer.FillCircle(nose + new Vector2(0f, -9f), 3.5f, new Color(255, 240, 160));
            renderer.FillCircle(nose + new Vector2(0f, 9f), 3.5f, new Color(255, 240, 160));
        }
    }

    /// <summary>Draws the chasers.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="run">The escape.</param>
    /// <param name="time">Seconds, for animations.</param>
    /// <param name="shake">Screen shake offset.</param>
    public static void DrawChasers(Renderer renderer, EscapeRun run, float time, Vector2 shake)
    {
        foreach (var chaser in run.Chasers)
        {
            var center = ArenaLayout.ToScreen(chaser.Position) + shake;
            var facing = new Vector2(chaser.Facing.X, chaser.Facing.Y);
            var swing = chaser.IsMoving ? time * 10f : 0f;
            switch (chaser.Profile.Kind)
            {
                case ChaserKind.Dog:
                    DrawDog(renderer, center, facing, chaser.State, time);
                    break;
                case ChaserKind.Catcher:
                    DrawPerson(renderer, center, facing, new Color(240, 130, 40), new Color(60, 60, 60), swing, chaser.IsMoving);
                    var netCenter = center + facing * (chaser.Profile.Radius + chaser.Profile.Reach * 0.7f);
                    renderer.DrawLine(center + facing * 10f, netCenter, 3f, new Color(120, 90, 60));
                    renderer.DrawRing(netCenter, 10f, 2f, new Color(230, 230, 230));
                    break;
                default:
                    DrawPerson(renderer, center, facing, new Color(70, 110, 200), new Color(110, 70, 40), swing, chaser.IsMoving);
                    break;
            }

            DrawMood(renderer, center, chaser.State, time);
            if (chaser.IsFrozen)
            {
                // Inside a block of ice.
                renderer.FillRotatedRect(center, new Vector2(46f, 46f), 0f, new Color(170, 220, 255) * 0.55f);
                renderer.DrawRing(center, 26f, 2f, Color.White * 0.8f);
                renderer.FillRotatedRect(center + new Vector2(-12f, -12f), new Vector2(10f, 4f), -0.8f, Color.White * 0.8f);
            }
        }
    }

    /// <summary>A small flashlight in the hand of a chaser.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the chaser on the screen.</param>
    /// <param name="angle">Where the flashlight points, in radians.</param>
    public static void DrawFlashlight(Renderer renderer, Vector2 center, float angle)
    {
        var forward = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var hand = center + forward * 13f + new Vector2(-forward.Y, forward.X) * 9f;
        renderer.FillRotatedRect(hand, new Vector2(12f, 5f), angle, new Color(50, 50, 60));
        renderer.FillCircle(hand + forward * 7f, 4f, new Color(255, 240, 170));
    }

    /// <summary>A person seen from above: shoulders, swinging arms and a head.</summary>
    private static void DrawPerson(Renderer renderer, Vector2 center, Vector2 facing, Color shirt, Color hair, float swing, bool moving)
    {
        var angle = MathF.Atan2(facing.Y, facing.X);
        var side = new Vector2(-facing.Y, facing.X);
        renderer.FillCircle(center + new Vector2(0f, 4f), 17f, Color.Black * 0.25f);
        var arm = moving ? MathF.Sin(swing) * 6f : 0f;
        renderer.FillCircle(center + side * 14f + facing * arm, 5f, new Color(240, 200, 170));
        renderer.FillCircle(center - side * 14f - facing * arm, 5f, new Color(240, 200, 170));
        renderer.FillRotatedRect(center, new Vector2(14f, 30f), angle, shirt);
        renderer.FillCircle(center + side * 9f, 7f, shirt);
        renderer.FillCircle(center - side * 9f, 7f, shirt);
        renderer.FillCircle(center + facing * 2f, 9f, new Color(240, 200, 170));
        renderer.FillCircle(center - facing * 2f, 8f, hair);
    }

    /// <summary>A dog seen from above, with ears, a wagging tail and a tongue when resting.</summary>
    private static void DrawDog(Renderer renderer, Vector2 center, Vector2 facing, ChaserState state, float time)
    {
        var fur = new Color(170, 110, 60);
        var dark = new Color(110, 70, 40);
        var side = new Vector2(-facing.Y, facing.X);
        var wag = MathF.Sin(time * (state == ChaserState.Resting ? 4f : 18f)) * 6f;
        renderer.FillCircle(center + new Vector2(0f, 4f), 15f, Color.Black * 0.25f);
        renderer.DrawLine(center - facing * 12f, center - facing * 24f + side * wag, 4f, dark);
        renderer.FillCircle(center - facing * 6f, 11f, fur);
        renderer.FillCircle(center + facing * 4f, 11f, fur);
        renderer.FillCircle(center + facing * 14f, 8f, fur);
        renderer.FillCircle(center + facing * 12f + side * 7f, 4.5f, dark);
        renderer.FillCircle(center + facing * 12f - side * 7f, 4.5f, dark);
        renderer.FillCircle(center + facing * 21f, 3f, new Color(30, 30, 30));
        if (state == ChaserState.Resting)
        {
            renderer.FillCircle(center + facing * 23f + side * 3f, 3f, new Color(240, 100, 120));
        }
    }

    /// <summary>Small symbol over a chaser: "..." while it has not noticed, "?" while distracted, "z" while resting.</summary>
    private static void DrawMood(Renderer renderer, Vector2 center, ChaserState state, float time)
    {
        var above = center + new Vector2(0f, -30f);
        switch (state)
        {
            case ChaserState.Waiting:
                for (var i = -1; i <= 1; i++)
                {
                    renderer.FillCircle(above + new Vector2(i * 7f, 0f), 2.5f, Color.White * 0.8f);
                }

                break;
            case ChaserState.Distracted:
                renderer.DrawTextCentered(renderer.UiFont, "?", above + new Vector2(0f, MathF.Sin(time * 6f) * 3f), new Color(250, 220, 80), 0.8f);
                break;
            case ChaserState.Resting:
                renderer.DrawTextCentered(renderer.UiFont, "z", above + new Vector2(MathF.Sin(time * 2f) * 4f, 0f), Color.White * 0.8f, 0.6f);
                break;
        }
    }

    /// <summary>
    /// One tile of the terrarium, the dry glass box the snake lives in: sand, a few things to
    /// climb and hide under, a small water bowl and glass on the outer sides. The lid is slid
    /// over the left end, which leaves the rest open.
    /// </summary>
    private static void DrawTerrarium(Renderer renderer, StageMap map, Cell cell, Rectangle bounds, float time)
    {
        bool IsInside(int columns, int rows) =>
            map.TileAt(new Cell(cell.Column + columns, cell.Row + rows)) == Tile.Terrarium;

        // Position inside the box, counted from its top-left corner, so any size gets variety.
        var column = 0;
        while (IsInside(-column - 1, 0))
        {
            column++;
        }

        var row = 0;
        while (IsInside(0, -row - 1))
        {
            row++;
        }

        var center = new Vector2(bounds.Center.X, bounds.Center.Y);
        renderer.FillRect(bounds, new Color(214, 184, 130));
        renderer.FillCircle(center + new Vector2(-12f, 9f), 1.5f, new Color(176, 144, 94));
        renderer.FillCircle(center + new Vector2(9f, -13f), 1.5f, new Color(176, 144, 94));
        renderer.FillCircle(center + new Vector2(14f, 12f), 1.5f, new Color(238, 214, 168));

        switch ((column + row * 3) % 6)
        {
            case 1:
                DrawBranch(renderer, center);
                break;
            case 2:
                // The only water in the box.
                renderer.FillCircle(center, 13f, new Color(120, 104, 92));
                renderer.FillCircle(center, 10f, new Color(96, 168, 206));
                renderer.FillCircle(center + new Vector2(-3f, -3f), 2.5f, Color.White * 0.6f);
                break;
            case 4:
                renderer.FillCircle(center + new Vector2(2f, 4f), 14f, Color.Black * 0.2f);
                renderer.FillCircle(center + new Vector2(-3f, 1f), 13f, new Color(136, 130, 124));
                renderer.FillCircle(center + new Vector2(8f, 3f), 9f, new Color(120, 114, 110));
                renderer.FillCircle(center + new Vector2(-6f, -3f), 6f, new Color(164, 158, 150));
                break;
            default:
                DrawFern(renderer, center, MathF.Sin(time * 1.2f + column) * 0.05f);
                break;
        }

        if (column == 0)
        {
            DrawTerrariumLid(renderer, bounds);
        }

        DrawTerrariumGlass(renderer, bounds, !IsInside(-1, 0), !IsInside(0, -1), !IsInside(1, 0), !IsInside(0, 1));
    }

    /// <summary>A dry branch lying on the sand, with one twig.</summary>
    private static void DrawBranch(Renderer renderer, Vector2 center)
    {
        var bark = new Color(112, 76, 46);
        renderer.DrawLine(center + new Vector2(-16f, 11f), center + new Vector2(17f, -9f), 6f, bark);
        renderer.DrawLine(center + new Vector2(2f, 0f), center + new Vector2(8f, 13f), 4f, bark);
        renderer.DrawLine(center + new Vector2(-13f, 8f), center + new Vector2(14f, -9f), 2f, new Color(150, 108, 70));
    }

    /// <summary>A small plant: leaves around a center, swaying a little.</summary>
    private static void DrawFern(Renderer renderer, Vector2 center, float sway)
    {
        const int leaves = 7;
        for (var i = 0; i < leaves; i++)
        {
            var angle = i * MathF.Tau / leaves + sway;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var green = i % 2 == 0 ? new Color(74, 134, 62) : new Color(98, 160, 78);
            renderer.FillRotatedRect(center + direction * 8f, new Vector2(15f, 5f), angle, green);
        }

        renderer.FillCircle(center, 3.5f, new Color(52, 100, 46));
    }

    /// <summary>The mesh lid, pushed to one end of the box: this is how the snake got out.</summary>
    private static void DrawTerrariumLid(Renderer renderer, Rectangle bounds)
    {
        renderer.FillRect(bounds, new Color(40, 44, 48) * 0.35f);
        for (var offset = 5; offset < bounds.Width; offset += 7)
        {
            renderer.FillRect(bounds.X + offset, bounds.Y, 1f, bounds.Height, new Color(30, 34, 38) * 0.5f);
            renderer.FillRect(bounds.X, bounds.Y + offset, bounds.Width, 1f, new Color(30, 34, 38) * 0.5f);
        }

        renderer.FillRect(bounds.Right - 3f, bounds.Y, 3f, bounds.Height, new Color(60, 64, 70));
    }

    /// <summary>Glass on the sides of the tile that are the outside of the box.</summary>
    private static void DrawTerrariumGlass(Renderer renderer, Rectangle bounds, bool left, bool top, bool right, bool bottom)
    {
        const float thickness = 3f;
        var glass = new Color(206, 232, 236);
        if (left)
        {
            renderer.FillRect(bounds.X, bounds.Y, thickness, bounds.Height, glass);
        }

        if (top)
        {
            renderer.FillRect(bounds.X, bounds.Y, bounds.Width, thickness, glass);
        }

        if (right)
        {
            renderer.FillRect(bounds.Right - thickness, bounds.Y, thickness, bounds.Height, glass);
        }

        if (bottom)
        {
            renderer.FillRect(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness, glass);
        }
    }

    private static void DrawTile(Renderer renderer, EscapeRun run, StageId stage, StagePalette palette, Tile tile, Cell cell, Rectangle bounds, float time)
    {
        var checker = (cell.Column + cell.Row) % 2 == 0;
        var floor = stage switch
        {
            StageId.LivingRoom => cell.Row % 2 == 0 ? palette.Floor : palette.FloorAlt,
            StageId.Backyard => cell.Column / 2 % 2 == 0 ? palette.Floor : palette.FloorAlt,
            _ => checker ? palette.Floor : palette.FloorAlt,
        };

        switch (tile)
        {
            case Tile.Wall:
                renderer.FillRect(bounds, palette.Wall);
                renderer.FillRect(bounds.X, bounds.Y, bounds.Width, 4, palette.WallTop);
                break;
            case Tile.Furniture:
                renderer.FillRect(bounds, floor);
                DrawFurniture(renderer, stage, palette, bounds, cell);
                break;
            case Tile.Terrarium:
                DrawTerrarium(renderer, run.Map, cell, bounds, time);
                break;
            case Tile.Slippery:
                renderer.FillRect(bounds, floor);
                renderer.FillRect(bounds, palette.Slippery * 0.7f);
                renderer.DrawLine(new Vector2(bounds.X + 6, bounds.Bottom - 8), new Vector2(bounds.Right - 10, bounds.Y + 6), 3f, Color.White * 0.5f);
                break;
            case Tile.Hazard:
                renderer.FillRect(bounds, floor);
                DrawHazard(renderer, run, stage, palette, bounds, time);
                break;
            case Tile.Sprinkler:
                renderer.FillRect(bounds, floor);
                if (run.SprinklersWet)
                {
                    renderer.FillRect(bounds, palette.Water * 0.6f);
                    var ripple = (time * 1.5f + (cell.Column + cell.Row) * 0.3f) % 1f;
                    renderer.DrawRing(new Vector2(bounds.Center.X, bounds.Center.Y), 4f + ripple * 14f, 1.5f, Color.White * (0.5f * (1f - ripple)));
                }
                else
                {
                    renderer.FillCircle(new Vector2(bounds.Center.X, bounds.Center.Y), 4f, new Color(90, 90, 100));
                }

                break;
            case Tile.Road:
                renderer.FillRect(bounds, palette.Road);
                break;
            case Tile.Exit:
                break;
            default:
                renderer.FillRect(bounds, floor);
                break;
        }
    }

    private static void DrawFurniture(Renderer renderer, StageId stage, StagePalette palette, Rectangle bounds, Cell cell)
    {
        var center = new Vector2(bounds.Center.X, bounds.Center.Y);
        switch (stage)
        {
            case StageId.Backyard:
            case StageId.Street:
                // Trees and hedges: round crowns.
                renderer.FillCircle(center + new Vector2(0f, 3f), 20f, Color.Black * 0.25f);
                renderer.FillCircle(center, 20f, palette.Furniture);
                renderer.FillCircle(center + new Vector2(-5f, -5f), 9f, palette.FurnitureTop);
                break;
            case StageId.Market:
                // Stall awnings with stripes.
                renderer.FillRect(bounds, palette.FurnitureTop);
                for (var x = 0; x < bounds.Width; x += 10)
                {
                    renderer.FillRect(bounds.X + x, bounds.Y, 5, bounds.Height, palette.Furniture);
                }

                break;
            default:
                var inner = new Rectangle(bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4);
                renderer.FillRect(inner, palette.Furniture);
                renderer.FillRect(inner.X, inner.Y, inner.Width, 5, palette.FurnitureTop);
                if ((cell.Column + cell.Row) % 3 == 0)
                {
                    renderer.FillCircle(center, 5f, palette.FurnitureTop);
                }

                break;
        }
    }

    private static void DrawHazard(Renderer renderer, EscapeRun run, StageId stage, StagePalette palette, Rectangle bounds, float time)
    {
        var center = new Vector2(bounds.Center.X, bounds.Center.Y);
        var active = run.HazardsActive;

        // Shortly before switching on, a cycling hazard flickers as a warning.
        var warning = !active && run.Rules.HazardPeriodSeconds > 0f && run.HazardCycleProgress > 0.7f && time * 10f % 2f < 1f;
        switch (stage)
        {
            case StageId.Backyard:
                renderer.FillCircle(center, 18f, new Color(50, 100, 50));
                for (var i = 0; i < 5; i++)
                {
                    var angle = i * MathF.Tau / 5f;
                    renderer.FillCircle(center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 10f, 4f, palette.Hazard);
                }

                break;
            case StageId.Sewer:
                renderer.FillRect(new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width - 8, bounds.Height - 8), palette.Hazard);
                for (var x = bounds.X + 8; x < bounds.Right - 6; x += 8)
                {
                    renderer.FillRect(x, bounds.Y + 4, 2, bounds.Height - 8, new Color(90, 90, 90));
                }

                break;
            default:
                renderer.FillCircle(center, 17f, new Color(40, 40, 44));
                var ring = active ? palette.Hazard : warning ? new Color(255, 200, 80) : new Color(90, 90, 96);
                renderer.DrawRing(center, 12f, 3f, ring);
                renderer.DrawRing(center, 6f, 3f, ring);
                if (active)
                {
                    renderer.FillCircle(center, 18f, palette.Hazard * (0.2f + 0.1f * MathF.Sin(time * 12f)));
                }

                break;
        }
    }

    /// <summary>Dashed white line between lanes that drive in opposite directions.</summary>
    private static void DrawLaneMarkings(Renderer renderer, StageMap map, Vector2 shake)
    {
        var lanes = map.LaneRows;
        for (var i = 0; i + 1 < lanes.Count; i++)
        {
            if (lanes[i + 1] != lanes[i] + 1)
            {
                continue;
            }

            var y = ArenaLayout.Origin.Y + lanes[i + 1] * StageMap.CellSize + shake.Y;
            for (var x = 20f; x < StageMap.Width - 20f; x += 40f)
            {
                renderer.FillRect(x + shake.X, y - 2f, 22f, 4f, new Color(240, 230, 200));
            }
        }
    }
}
