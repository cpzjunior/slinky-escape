using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Chasers;
using SlinkyEscape.Core.Stages;
using Xunit;

namespace SlinkyEscape.Tests;

public class LightConeTests
{
    private const float Range = 280f;

    private static List<LightRay> Trace(StageMap map, Vector2 origin, float angle)
    {
        var rays = new List<LightRay>();
        LightCone.Trace(map, origin, angle, Range, rays);
        return rays;
    }

    [Fact]
    public void In_the_open_the_beam_reaches_its_range_and_fades_out()
    {
        var origin = TestMaps.At(10, 7);

        var rays = Trace(TestMaps.Room(), origin, 0f);

        Assert.Equal(LightCone.RayCount, rays.Count);
        Assert.All(rays, ray => Assert.Equal(Range, Vector2.Distance(origin, ray.End), 0.1f));
        Assert.All(rays, ray => Assert.Equal(0f, ray.Strength, 0.001f));
    }

    [Fact]
    public void A_wall_stops_the_beam()
    {
        // A wall across the whole room at column 14: nothing behind it may be lit.
        var wall = Enumerable.Range(1, StageMap.Rows - 2).Select(row => (14, row, '#')).ToArray();
        var origin = TestMaps.At(10, 7);

        var rays = Trace(TestMaps.Room(wall), origin, 0f);

        var wallLeft = 14 * StageMap.CellSize;
        Assert.All(rays, ray => Assert.InRange(ray.End.X, origin.X, wallLeft + LightCone.WallDepth + 2f));
        Assert.True(rays[LightCone.RayCount / 2].Strength > 0.3f, "The wall must be lit.");
    }

    [Fact]
    public void The_beam_points_where_the_chaser_looks()
    {
        var origin = TestMaps.At(16, 7);

        var middle = Trace(TestMaps.Room(), origin, MathF.PI)[LightCone.RayCount / 2];

        Assert.True(middle.End.X < origin.X - 100f);
        Assert.Equal(origin.Y, middle.End.Y, 0.1f);
    }

    [Fact]
    public void Only_dark_stages_use_flashlights()
    {
        foreach (var stage in StageCatalog.All)
        {
            Assert.Equal(stage.Rules.VisionRadius > 0f, stage.Rules.FlashlightRange > 0f);
        }

        Assert.True(ChaserCatalog.Get(ChaserKind.Catcher).CarriesFlashlight);
        Assert.False(ChaserCatalog.Get(ChaserKind.Dog).CarriesFlashlight);
    }
}
