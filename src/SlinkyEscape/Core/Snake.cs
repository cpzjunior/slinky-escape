using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlinkyEscape.Core;

/// <summary>
/// The snake: a head that always moves forward and a body that follows the exact path the
/// head took. The body is stored as that path (the "trail"), and the segments are points
/// placed along it at a fixed spacing.
/// </summary>
/// <remarks>
/// Why a trail instead of moving each segment? If every segment chased the one in front, the
/// body would cut corners and slowly straighten out. Replaying the head's path keeps the body
/// exactly where the head has been, which is what players expect from a snake.
/// </remarks>
public sealed class Snake
{
    /// <summary>Distance between two body segments, along the trail.</summary>
    public const float SegmentSpacing = 14f;

    /// <summary>Collision radius of the head.</summary>
    public const float HeadRadius = 11f;

    /// <summary>Collision radius of a body segment.</summary>
    public const float BodyRadius = 10f;

    /// <summary>The snake never gets shorter than this, however it is hurt or shrunk.</summary>
    public const int MinSegments = 3;

    /// <summary>
    /// Body segments right behind the head that cannot touch it. With the tightest turn the
    /// head can make, these are always farther than the two radii (see the movement chapter).
    /// </summary>
    public const int NeckSegments = 2;

    /// <summary>The head only records a new trail point after moving this far (keeps the trail short).</summary>
    private const float TrailResolution = 2f;

    // Newest point first. The head position is not stored here; the trail starts behind it.
    private readonly List<Vector2> _trail = new();
    private readonly List<Vector2> _segments = new();

    /// <summary>Creates a straight snake.</summary>
    /// <param name="head">Head position.</param>
    /// <param name="heading">Direction the head faces, in radians.</param>
    /// <param name="segments">Number of body segments.</param>
    public Snake(Vector2 head, float heading, int segments)
    {
        Head = head;
        Heading = heading;
        SegmentCount = Math.Max(MinSegments, segments);

        // A straight trail behind the head, so the body exists from the first frame.
        var back = -Geometry.Direction(heading);
        var length = (SegmentCount + 1) * SegmentSpacing;
        for (var distance = TrailResolution; distance <= length; distance += TrailResolution)
        {
            _trail.Add(head + back * distance);
        }

        RebuildSegments();
    }

    /// <summary>Head position.</summary>
    public Vector2 Head { get; private set; }

    /// <summary>Direction the head faces, in radians (0 = right).</summary>
    public float Heading { get; private set; }

    /// <summary>Unit vector of <see cref="Heading"/>.</summary>
    public Vector2 Forward => Geometry.Direction(Heading);

    /// <summary>How many body segments the snake should have (it grows into this as it moves).</summary>
    public int SegmentCount { get; private set; }

    /// <summary>
    /// Body segments, from the neck to the tip of the tail. Right after eating there may be
    /// fewer than <see cref="SegmentCount"/>: the tail stays still until the trail is long enough.
    /// </summary>
    public IReadOnlyList<Vector2> Segments => _segments;

    /// <summary>Total distance the head has traveled (used to animate the body wave).</summary>
    public float DistanceTraveled { get; private set; }

    /// <summary>Turns the head toward a wanted angle and moves it forward.</summary>
    /// <param name="targetHeading">Wanted heading, or null to keep going straight.</param>
    /// <param name="speed">Pixels per second.</param>
    /// <param name="turnRate">Fastest turn, in radians per second.</param>
    /// <param name="deltaSeconds">Step length.</param>
    public void Advance(float? targetHeading, float speed, float turnRate, float deltaSeconds)
    {
        if (targetHeading is { } target)
        {
            Heading = Geometry.TurnToward(Heading, target, turnRate * deltaSeconds);
        }

        MoveHead(Head + Forward * speed * deltaSeconds);
    }

    /// <summary>
    /// Puts the head back to where it was and points it in a new direction, after bumping into
    /// something in a forgiving stage. The body is not touched.
    /// </summary>
    /// <param name="position">Where the head goes.</param>
    /// <param name="heading">New heading, in radians.</param>
    public void Bounce(Vector2 position, float heading)
    {
        Head = position;
        Heading = Geometry.WrapAngle(heading);
        RebuildSegments();
    }

    /// <summary>Makes the snake longer; the new segments appear at the tail as the head moves on.</summary>
    /// <param name="segments">Segments to add.</param>
    public void Grow(int segments) => SegmentCount += Math.Max(0, segments);

    /// <summary>Makes the snake shorter, never below <see cref="MinSegments"/>.</summary>
    /// <param name="segments">Segments to remove.</param>
    /// <returns>How many were actually removed.</returns>
    public int Shrink(int segments)
    {
        var before = SegmentCount;
        SegmentCount = Math.Max(MinSegments, SegmentCount - Math.Max(0, segments));
        TrimTrail();
        RebuildSegments();
        return before - SegmentCount;
    }

    /// <summary>Removes the tail from a segment onward (something stepped on it).</summary>
    /// <param name="segmentIndex">First segment lost.</param>
    /// <returns>How many segments were lost.</returns>
    public int CutAt(int segmentIndex) => Shrink(SegmentCount - Math.Max(MinSegments, segmentIndex));

    /// <summary>Index of the first body segment (past the neck) that overlaps a circle, or -1.</summary>
    /// <param name="center">Circle center.</param>
    /// <param name="radius">Circle radius.</param>
    /// <param name="firstSegment">Segments before this index are ignored.</param>
    public int FindSegmentTouching(Vector2 center, float radius, int firstSegment = 0)
    {
        for (var i = Math.Max(0, firstSegment); i < _segments.Count; i++)
        {
            if (Geometry.CirclesOverlap(center, radius, _segments[i], BodyRadius))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>True if the head touches the body (the neck excluded).</summary>
    public bool HeadTouchesBody() => FindSegmentTouching(Head, HeadRadius, NeckSegments) >= 0;

    /// <summary>Records the new head position in the trail and rebuilds the segments.</summary>
    private void MoveHead(Vector2 newHead)
    {
        DistanceTraveled += Vector2.Distance(Head, newHead);
        var last = _trail.Count > 0 ? _trail[0] : Head;
        if (Vector2.Distance(last, Head) >= TrailResolution)
        {
            _trail.Insert(0, Head);
        }

        Head = newHead;
        TrimTrail();
        RebuildSegments();
    }

    /// <summary>Drops trail points beyond what the current length needs.</summary>
    private void TrimTrail()
    {
        var needed = (SegmentCount + 1) * SegmentSpacing;
        var walked = 0f;
        var previous = Head;
        for (var i = 0; i < _trail.Count; i++)
        {
            walked += Vector2.Distance(previous, _trail[i]);
            previous = _trail[i];
            if (walked > needed)
            {
                _trail.RemoveRange(i + 1, _trail.Count - i - 1);
                return;
            }
        }
    }

    /// <summary>Places the segments along the trail, one every <see cref="SegmentSpacing"/> pixels.</summary>
    private void RebuildSegments()
    {
        _segments.Clear();
        var previous = Head;
        var walked = 0f;
        var nextMark = SegmentSpacing;

        foreach (var point in _trail)
        {
            var step = Vector2.Distance(previous, point);
            while (step > 0f && walked + step >= nextMark && _segments.Count < SegmentCount)
            {
                // Interpolate inside this piece of the trail to land exactly on the mark.
                var t = (nextMark - walked) / step;
                _segments.Add(Vector2.Lerp(previous, point, t));
                nextMark += SegmentSpacing;
            }

            walked += step;
            previous = point;
            if (_segments.Count >= SegmentCount)
            {
                return;
            }
        }
    }
}
