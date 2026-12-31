using System;

namespace GrabbySlappy;

/// <summary>Bounds a measured push-out even if its sender disconnects before letting go.</summary>
internal sealed class ReleasePlan(int count, int milliseconds) {
    internal int Count { get; } = count;
    internal int Milliseconds { get; private set; } = milliseconds;
    private double lastAt;
    internal float Step(double now) {
        var elapsed = lastAt == 0 ? 0 : Math.Max(0, now - lastAt);
        lastAt = now;
        return (float)elapsed;
    }
    internal int Elapsed(double start) => (int)(Math.Max(0, lastAt - start) * 1000);
    internal double Seconds => Milliseconds * .001;
    internal void Change(int count, int duration) {
        if(count == Count && duration is >= 0 and <= 8000) Milliseconds = duration;
    }

    internal static int Duration(float amount) => Math.Clamp((int)MathF.Round(amount * 10), 1, 8000);
}
