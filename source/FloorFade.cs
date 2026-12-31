using System;

namespace GrabbySlappy;

/// <summary>Interpolates the visible footprint between one-second samples without changing the stored or sent size.</summary>
internal readonly record struct FloorFade(double Start, float From, float To) {
    internal const int DropMinutes = 15, RopeMinutes = 20, PoolMinutes = 30;
    internal bool Fading => From > To;
    internal bool Gone => From == 0 && To == 0 && Start < 0;
    internal float Scale(double now) => this == default ? 1 : float.Lerp(From, To, (float)Math.Clamp(now - Start, 0, 1));

    internal static double Lifetime(int nth, float? width, bool pool, int minutes) {
        // A stable offset for each landing, without consuming the simulation's random sequence.
        var fraction = unchecked((uint)nth * 2654435761u) / (double)uint.MaxValue;
        var size = width switch {
            float w when pool => 1 + Math.Clamp((w - 5) / 60, 0, .25f),
            float w => Math.Clamp(.7f + w * .15f, .7f, 1.15f),
            _ => 1f,
        };
        var nominal = width == null ? RopeMinutes : pool ? PoolMinutes : DropMinutes;
        return Math.Clamp(minutes, 1, 2 * nominal) * 60d * size * (.92 + .16 * fraction);
    }

    internal FloorFade Sample(double now, double elapsed, double life, bool rope, bool pool) {
        if(elapsed >= life) return new(-1, 0, 0);
        if(elapsed + 1 <= life / 2) return To == 1 && elapsed < 1 ? this : default;
        var t = (float)Math.Clamp((elapsed + 1) * 2 / life - 1, 0, 1);
        var loss = rope ? t * (.3f + .7f * t) : pool ? t * t * (.25f + .75f * t) : t * t;
        return new(now, Scale(now), 1 - loss);
    }
}
