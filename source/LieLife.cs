using System;

namespace SlappyProps;

/// <summary>What there always is in somebody who lies about: they breathe, look round, shift a leg, wag a foot. By the time and who it is: the same on every screen, never the same twice.</summary>
public readonly struct LieLife(float time, int seed) {
    private const float Breathes = 4.3f, In = .42f;         // (seconds a breath; how much of that goes in)
    public float Time => time + (seed & 31) * .7f;
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>How full their lungs are, 0 to 1: in quicker than out, a moment's rest after.</summary>
    public float Breath { get { var t = Time / Breathes; t -= MathF.Floor(t); return t < In ? Ease(t / In) : 1 - Ease((t - In) / (.92f - In)); } }
    /// <summary>Something that's one way for a while and then goes over to another, -1 to 1.</summary>
    /// <param name="which">Each of these goes its own way.</param>
    /// <param name="every">Seconds from one to the next.</param>
    /// <param name="takes">...and how long that move takes.</param>
    public float Shifts(int which, float every, float takes) {
        var t = Time / every + Of(which, -7) * .5f + .5f; var n = (int)MathF.Floor(t); return To(which, n - 1) + (To(which, n) - To(which, n - 1)) * Ease((t - n) * every / takes);
    }
    /// <summary>A foot that wags for some seconds now and then, -1 to 1.</summary>
    public float Wags(int which) => MathF.Max(0, Shifts(which, 6.5f, 1.4f)) * MathF.Sin(Time * 5.2f + which);
    // (one way, then the other: two alike after one another and they lay there like a board)
    private float To(int which, int n) => ((n & 1) == 0 ? 1 : -1) * (.2f + .8f * MathF.Abs(Of(which, n)));
    private float Of(int which, int n) { var h = unchecked((uint)(n * 73856093) ^ (uint)(which * 19349663) ^ (uint)((seed & 0xffff) * 83492791)); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffff) / 32767.5f - 1; }
}
