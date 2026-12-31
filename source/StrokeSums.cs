using System;

namespace GrabbySlappy;

/// <summary>Where a stroking hand is on a shaft: one, two on the same one, and two timed together.</summary>
internal static class StrokeSums {
    /// <summary>The right hand's place in its stroke, eased to the left one's (not jumped).</summary>
    internal static double Follow(double phase, double lead, bool against, float dt) {
        var off = lead + (against ? Math.PI : 0) - phase;
        off -= Math.Round(off / (Math.PI * 2)) * Math.PI * 2;
        return phase + off * Math.Min(1.0, dt * 6);
    }

    internal static bool Linked(int timing, HandHold? left, HandHold? right) =>
        timing is 1 or 2 && left is { Finger: false, Pat: false, Releasing: false } && right is { Finger: false, Pat: false, Releasing: false };

    private const float Top = 1.08f; // past the last joint, over the tip
    private const float Full = .98f; // the full-length unit used by pairs

    private static float Range(float length, bool two, out float gap) {
        // Clearance limits how far a hand can go, without shortening smaller strokes.
        length = MathF.Max(length, .05f);
        var lowest = Math.Clamp(.065f / length, HandPoser.GripMin + .03f, .6f);
        gap = two ? Math.Clamp(.09f / length, .12f, .45f) : 0f;
        return Math.Clamp(Top - lowest - gap, 0f, Full);
    }

    /// <summary>Where along the shaft a stroking hand is, that far into its stroke.</summary>
    internal static float GripAt(HandHold hold, double phase, float amount, bool two, int side) {
        var range = Range(hold.Grip.ShaftLength, two, out var gap);
        var travel = MathF.Min(range, Math.Clamp(amount, .1f, 1f) * Full);
        // Against each other, split the available travel. The right phase is already half a cycle off.
        var against = two && hold.Grip.StrokeAgainst;
        if(against) travel *= .5f;
        var top = side == 0 ? Top : Top - gap - (against ? travel : 0f);
        return top - travel * (.5f + .5f * MathF.Cos((float)phase));
    }
}
