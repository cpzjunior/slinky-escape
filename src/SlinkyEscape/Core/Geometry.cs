using System;
using System.Numerics;

namespace SlinkyEscape.Core;

/// <summary>
/// Small math helpers shared by the rules. Everything is in arena pixels, with (0,0) at the
/// top-left corner of the playing field and Y growing downward, like the screen.
/// </summary>
public static class Geometry
{
    /// <summary>Unit vector pointing at an angle (0 = right, π/2 = down).</summary>
    /// <param name="angle">Angle in radians.</param>
    public static Vector2 Direction(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    /// <summary>Angle of a vector, in radians.</summary>
    /// <param name="vector">Any non-zero vector.</param>
    public static float AngleOf(Vector2 vector) => MathF.Atan2(vector.Y, vector.X);

    /// <summary>
    /// Brings an angle into the range -π..π, so "how far to turn" is always the short way
    /// round: turning from 350° to 10° is +20°, not -340°.
    /// </summary>
    /// <param name="angle">Angle in radians.</param>
    public static float WrapAngle(float angle)
    {
        angle %= MathF.Tau;
        if (angle > MathF.PI)
        {
            angle -= MathF.Tau;
        }
        else if (angle < -MathF.PI)
        {
            angle += MathF.Tau;
        }

        return angle;
    }

    /// <summary>Turns <paramref name="current"/> toward <paramref name="target"/> by at most <paramref name="maxStep"/>.</summary>
    /// <param name="current">Current angle.</param>
    /// <param name="target">Wanted angle.</param>
    /// <param name="maxStep">Largest turn allowed this step (radians, positive).</param>
    public static float TurnToward(float current, float target, float maxStep)
    {
        var delta = WrapAngle(target - current);
        return WrapAngle(current + Math.Clamp(delta, -maxStep, maxStep));
    }

    /// <summary>Point of a rectangle closest to a point (the point itself if it is inside).</summary>
    /// <param name="point">The point.</param>
    /// <param name="left">Left edge.</param>
    /// <param name="top">Top edge.</param>
    /// <param name="right">Right edge.</param>
    /// <param name="bottom">Bottom edge.</param>
    public static Vector2 ClosestPointOnRect(Vector2 point, float left, float top, float right, float bottom) =>
        new(Math.Clamp(point.X, left, right), Math.Clamp(point.Y, top, bottom));

    /// <summary>True if a circle overlaps an axis-aligned rectangle.</summary>
    /// <param name="center">Circle center.</param>
    /// <param name="radius">Circle radius.</param>
    /// <param name="left">Left edge.</param>
    /// <param name="top">Top edge.</param>
    /// <param name="right">Right edge.</param>
    /// <param name="bottom">Bottom edge.</param>
    public static bool CircleOverlapsRect(Vector2 center, float radius, float left, float top, float right, float bottom) =>
        Vector2.DistanceSquared(center, ClosestPointOnRect(center, left, top, right, bottom)) < radius * radius;

    /// <summary>True if two circles overlap.</summary>
    /// <param name="a">First center.</param>
    /// <param name="radiusA">First radius.</param>
    /// <param name="b">Second center.</param>
    /// <param name="radiusB">Second radius.</param>
    public static bool CirclesOverlap(Vector2 a, float radiusA, Vector2 b, float radiusB)
    {
        var reach = radiusA + radiusB;
        return Vector2.DistanceSquared(a, b) < reach * reach;
    }

    /// <summary>
    /// Mirrors a direction off a surface, like a ball off a wall: the part of the direction
    /// that goes into the surface is flipped, the part along it is kept.
    /// </summary>
    /// <param name="direction">Incoming direction.</param>
    /// <param name="normal">Unit vector pointing out of the surface.</param>
    public static Vector2 Reflect(Vector2 direction, Vector2 normal) =>
        direction - 2f * Vector2.Dot(direction, normal) * normal;

    /// <summary>
    /// Step-independent exponential approach: the fraction of the way to cover this step so
    /// that the result does not depend on the frame rate (see the movement chapter).
    /// </summary>
    /// <param name="rate">How fast to approach, per second.</param>
    /// <param name="deltaSeconds">Step length.</param>
    public static float Approach(float rate, float deltaSeconds) => 1f - MathF.Exp(-rate * deltaSeconds);
}
