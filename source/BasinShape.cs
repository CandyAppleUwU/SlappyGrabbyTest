using System;
using System.Numerics;

namespace SlappyProps;

/// <summary>A pool's outline from above, in its own metres: a rectangle with round corners, all the way to a circle.</summary>
public readonly record struct BasinShape(float Long, float Wide, float Corner, float Thick, float Water, float Floor, float Rim) {
    public static BasinShape Of(PropRig rig) => rig.Garden is { Basin.Length: 4 } g ? new(g.Basin[0], g.Basin[1], g.Basin[2], g.Basin[3], rig.Wet, rig.Deep, rig.Rim.Length > 2 ? rig.Rim[2] : rig.Wet + .15f) : default;
    public bool Is => Long > 0;

    /// <summary>How far outside the water's edge that is. Under 0: in the water.</summary>
    /// <param name="in_">Counted from so far in from it.</param>
    public float Off(Vector2 at, float in_ = 0) {
        var by = Thick + in_; var round = MathF.Max(Corner - by, 0); var q = new Vector2(MathF.Abs(at.X) - (Long - by - round), MathF.Abs(at.Y) - (Wide - by - round));
        return new Vector2(MathF.Max(q.X, 0), MathF.Max(q.Y, 0)).Length() + MathF.Min(MathF.Max(q.X, q.Y), 0) - round;
    }
    /// <summary>Which way is out of it from there: straight to its nearest side.</summary>
    public Vector2 Out(Vector2 at) {
        const float d = .01f; var way = new Vector2(Off(at + new Vector2(d, 0)) - Off(at - new Vector2(d, 0)), Off(at + new Vector2(0, d)) - Off(at - new Vector2(0, d)));
        return way.LengthSquared() > 1e-10f ? Vector2.Normalize(way) : Vector2.UnitY;
    }
    /// <summary>The nearest place to that which is so far in from the water's edge (under 0: outside it).</summary>
    public Vector2 Within(Vector2 at, float in_) {
        // (a few steps: round a corner one isn't enough)
        for(var i = 0; i < 4; i++) { var off = Off(at) + in_; if(in_ >= 0 && off <= 0) return at; if(MathF.Abs(off) < .004f) return at; at -= Out(at) * off; }
        return at;
    }
    /// <summary>The nearest place on its rim, the middle of it, and which way in from there.</summary>
    public (Vector2 At, Vector2 In) Side(Vector2 at) { for(var i = 0; i < 4; i++) at -= Out(at) * (Off(at) - Thick * .5f); return (at, -Out(at)); }

    /// <summary>How high its water stands at a place at a time (seconds, the same everywhere) over where it is when it's still. stirred: 0 calm, 1 as somebody jumps in.</summary>
    public static float Swell(Vector2 at, float time, float stirred) =>
        (.0050f + .022f * stirred) * (MathF.Sin(at.X * 1.9f + time * 1.31f) + .7f * MathF.Sin(at.Y * 2.3f - time * 1.07f + 1) + .5f * MathF.Sin((at.X + at.Y) * 3.1f + time * 1.9f + 2));
}

/// <summary>A tub seen from above: round, or more or less a square with round corners. Its hot tub's numbers, if it has none of its own.</summary>
public readonly record struct TubShape(float Wall, float Edge, float Bench, float Square, float Outside) {
    private static readonly TubShape Usual = new(.86f, .90f, .47f, 0, 1.06f);
    public static TubShape Of(PropRig rig) => rig.Garden is { Tub.Length: 5 } g ? new(g.Tub[0], g.Tub[1], g.Tub[2], g.Tub[3], g.Tub[4]) : Usual;
    /// <summary>How much further out it goes that way than straight ahead.</summary>
    public float Far(float way) => RoundSquare.Far(way, Square);
    public Vector2 On(float way, float far) { var (sin, cos) = MathF.SinCos(way); return new Vector2(cos, sin) * (far * Far(way)); }
}
