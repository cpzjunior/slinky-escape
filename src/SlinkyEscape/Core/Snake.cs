using System;
using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core.Arena;

namespace SlinkyEscape.Core;

/// <summary>
/// The snake, the classic way: a head and a body made of squares of the
/// <see cref="MoveGrid"/>. Every step the head moves one square, the old head square becomes
/// the first body square and the last body square is dropped, unless the snake is growing.
/// </summary>
/// <remarks>
/// The rules only know whole squares. To look smooth, the drawing slides every square from
/// where it was to where it is (<see cref="Interpolate"/>), so the snake glides even though
/// it moves square by square.
/// </remarks>
public sealed class Snake
{
    /// <summary>Collision radius of the head against moving things (chasers, cars, pedestrians).</summary>
    public const float HeadRadius = 9f;

    /// <summary>Collision radius of a body square against moving things.</summary>
    public const float BodyRadius = 9f;

    /// <summary>The snake never gets shorter than this, however it is hurt.</summary>
    public const int MinSegments = 3;

    // Body squares, neck first. The head is not in this list.
    private readonly List<GridPos> _body = new();
    private readonly List<Vector2> _segments = new();

    // Head and body before the last step, for the sliding drawing.
    private readonly List<GridPos> _previous = new();

    /// <summary>
    /// Creates a snake curled up on one square: the body unrolls behind the head during the
    /// first steps, so it never starts inside a wall.
    /// </summary>
    /// <param name="head">Starting square.</param>
    /// <param name="direction">Starting direction.</param>
    /// <param name="segments">Number of body squares.</param>
    public Snake(GridPos head, Direction direction, int segments)
    {
        HeadCell = head;
        Direction = direction;
        SegmentCount = Math.Max(MinSegments, segments);
        for (var i = 0; i < SegmentCount; i++)
        {
            _body.Add(head);
        }

        SavePrevious();
        RebuildSegments();
    }

    /// <summary>Square of the head.</summary>
    public GridPos HeadCell { get; private set; }

    /// <summary>Direction of the last step.</summary>
    public Direction Direction { get; private set; }

    /// <summary>Center of the head square, in arena pixels.</summary>
    public Vector2 Head => MoveGrid.CenterOf(HeadCell);

    /// <summary>Unit vector of <see cref="Direction"/>.</summary>
    public Vector2 Forward => MoveGrid.VectorOf(Direction);

    /// <summary>Angle of <see cref="Direction"/> in radians (0 = right), for drawing.</summary>
    public float Heading => Geometry.AngleOf(Forward);

    /// <summary>Body squares, neck first.</summary>
    public IReadOnlyList<GridPos> BodyCells => _body;

    /// <summary>Centers of the body squares, neck first, in arena pixels.</summary>
    public IReadOnlyList<Vector2> Segments => _segments;

    /// <summary>How many body squares the snake has, or will have once it finishes growing.</summary>
    public int SegmentCount { get; private set; }

    /// <summary>True if the tail moves on the next step (it stays put while growing).</summary>
    public bool TailMovesNextStep => _body.Count >= SegmentCount;

    /// <summary>
    /// True if the square is taken by the body. With <paramref name="ignoreMovingTail"/>, the
    /// tail square counts as free when the tail will leave it on this step: classic snake
    /// lets the head follow the tail closely.
    /// </summary>
    /// <param name="square">The square.</param>
    /// <param name="ignoreMovingTail">Treat the tail as gone if it is about to move.</param>
    public bool Occupies(GridPos square, bool ignoreMovingTail)
    {
        var last = ignoreMovingTail && TailMovesNextStep ? _body.Count - 1 : _body.Count;
        for (var i = 0; i < last; i++)
        {
            if (_body[i] == square)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Moves the head one square.</summary>
    /// <param name="direction">Where to.</param>
    public void Step(Direction direction)
    {
        SavePrevious();
        Direction = direction;
        _body.Insert(0, HeadCell);
        HeadCell = HeadCell.Step(direction);
        while (_body.Count > SegmentCount)
        {
            _body.RemoveAt(_body.Count - 1);
        }

        RebuildSegments();
    }

    /// <summary>Makes the snake longer; the tail stays still for that many steps.</summary>
    /// <param name="segments">Squares to add.</param>
    public void Grow(int segments) => SegmentCount += Math.Max(0, segments);

    /// <summary>Makes the snake shorter, never below <see cref="MinSegments"/>.</summary>
    /// <param name="segments">Squares to remove.</param>
    /// <returns>How many were actually removed.</returns>
    public int Shrink(int segments)
    {
        var before = SegmentCount;
        SegmentCount = Math.Max(MinSegments, SegmentCount - Math.Max(0, segments));
        while (_body.Count > SegmentCount)
        {
            _body.RemoveAt(_body.Count - 1);
        }

        RebuildSegments();
        return before - SegmentCount;
    }

    /// <summary>Removes the tail from a body square onward (something stepped on it).</summary>
    /// <param name="segmentIndex">First square lost.</param>
    /// <returns>How many squares were lost.</returns>
    public int CutAt(int segmentIndex) => Shrink(SegmentCount - Math.Max(MinSegments, segmentIndex));

    /// <summary>Index of the first body square whose circle overlaps a circle, or -1.</summary>
    /// <param name="center">Circle center.</param>
    /// <param name="radius">Circle radius.</param>
    /// <param name="firstSegment">Squares before this index are ignored.</param>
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

    /// <summary>
    /// Positions for drawing, sliding from the previous step to the current one: the head
    /// first, then the body.
    /// </summary>
    /// <param name="progress">0 = where the squares were, 1 = where they are now.</param>
    /// <param name="into">List that receives the points (cleared first).</param>
    public void Interpolate(float progress, List<Vector2> into)
    {
        into.Clear();
        var t = Math.Clamp(progress, 0f, 1f);
        for (var i = 0; i <= _body.Count; i++)
        {
            var now = MoveGrid.CenterOf(i == 0 ? HeadCell : _body[i - 1]);

            // A square that did not exist before the step (the tail while growing) has not moved.
            var before = i < _previous.Count ? MoveGrid.CenterOf(_previous[i]) : now;
            into.Add(Vector2.Lerp(before, now, t));
        }
    }

    private void SavePrevious()
    {
        _previous.Clear();
        _previous.Add(HeadCell);
        _previous.AddRange(_body);
    }

    private void RebuildSegments()
    {
        _segments.Clear();
        foreach (var square in _body)
        {
            _segments.Add(MoveGrid.CenterOf(square));
        }
    }
}
