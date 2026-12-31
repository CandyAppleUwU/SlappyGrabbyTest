using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>A hand as its shapes are told: along the fingers, out of the palm, to the thumb's side, a palm's length each. In the arm's own room.</summary>
internal readonly record struct HandAxes(Vector3 Wrist, Vector3 Fingers, Vector3 Out, Vector3 Thumb, float Long) {
    internal Vector3 Way(Vector3 way) => new(Vector3.Dot(way, Fingers), Vector3.Dot(way, Out), Vector3.Dot(way, Thumb));
    internal Vector3 In(Vector3 at) => Way(at - Wrist) / MathF.Max(Long, .01f);
}
