using Microsoft.Xna.Framework;
using SlinkyEscape.Core.Stages;

namespace SlinkyEscape.Rendering;

/// <summary>Colors of one level. Each stage keeps its own look whatever the menu theme.</summary>
/// <param name="Floor">Main floor color.</param>
/// <param name="FloorAlt">Second floor color (planks, tiles, mowing stripes).</param>
/// <param name="Wall">Walls.</param>
/// <param name="WallTop">Light edge drawn on top of walls.</param>
/// <param name="Furniture">Furniture, stalls, bushes.</param>
/// <param name="FurnitureTop">Highlight of furniture.</param>
/// <param name="Slippery">Greasy or wet floor.</param>
/// <param name="Hazard">Active hazards.</param>
/// <param name="Water">Sprinklers and water channels.</param>
/// <param name="Road">Asphalt.</param>
/// <param name="Exit">The closed exit (door, gate, ladder).</param>
public sealed record StagePalette(
    Color Floor,
    Color FloorAlt,
    Color Wall,
    Color WallTop,
    Color Furniture,
    Color FurnitureTop,
    Color Slippery,
    Color Hazard,
    Color Water,
    Color Road,
    Color Exit);

/// <summary>The palette of every stage.</summary>
public static class StagePalettes
{
    /// <summary>Palette of a stage.</summary>
    /// <param name="stage">Which stage.</param>
    public static StagePalette Get(StageId stage) => stage switch
    {
        StageId.Kitchen => new StagePalette(
            new Color(226, 220, 204), new Color(205, 198, 180), new Color(120, 92, 70), new Color(160, 128, 100),
            new Color(170, 150, 128), new Color(200, 182, 160), new Color(180, 215, 230), new Color(240, 80, 40),
            new Color(110, 170, 220), new Color(60, 60, 66), new Color(140, 90, 50)),
        StageId.Backyard => new StagePalette(
            new Color(96, 162, 72), new Color(86, 150, 64), new Color(150, 110, 80), new Color(190, 150, 110),
            new Color(52, 110, 50), new Color(80, 140, 70), new Color(150, 200, 120), new Color(200, 40, 70),
            new Color(90, 160, 220), new Color(60, 60, 66), new Color(130, 90, 50)),
        StageId.Street => new StagePalette(
            new Color(170, 170, 176), new Color(156, 156, 162), new Color(90, 84, 96), new Color(120, 114, 126),
            new Color(60, 120, 60), new Color(90, 150, 80), new Color(150, 190, 210), new Color(230, 140, 40),
            new Color(90, 150, 210), new Color(52, 54, 60), new Color(70, 140, 70)),
        StageId.Market => new StagePalette(
            new Color(196, 170, 140), new Color(182, 156, 126), new Color(120, 80, 60), new Color(160, 110, 80),
            new Color(200, 70, 60), new Color(245, 235, 220), new Color(160, 200, 220), new Color(230, 140, 40),
            new Color(90, 150, 210), new Color(60, 60, 66), new Color(110, 70, 40)),
        StageId.Sewer => new StagePalette(
            new Color(70, 76, 74), new Color(62, 68, 66), new Color(40, 44, 46), new Color(70, 76, 78),
            new Color(90, 96, 100), new Color(120, 126, 130), new Color(90, 110, 100), new Color(30, 30, 30),
            new Color(60, 110, 90), new Color(50, 52, 56), new Color(150, 150, 160)),
        _ => new StagePalette(
            new Color(176, 128, 86), new Color(164, 118, 78), new Color(232, 220, 196), new Color(250, 244, 230),
            new Color(110, 80, 120), new Color(140, 108, 150), new Color(190, 220, 235), new Color(240, 80, 40),
            new Color(110, 170, 220), new Color(60, 60, 66), new Color(130, 80, 40)),
    };
}
