using System;

namespace GrabbySlappy;

/// <summary>How much breath is left in you while your throat's squeezed, and what that does to your screen.</summary>
internal sealed class Breath {
    internal const float Takes = 25;      // (seconds from all of it to none, squeezed as hard as it goes)
    private const float Back = 7;         // (...and from none to all of it again, let go of)
    private const float OutAt = 20;       // (seconds you're out for, once there's none)

    /// <summary>1: all of it. 0: none.</summary>
    internal float Left { get; private set; } = 1;
    /// <summary>None left: you go down, for so many seconds. Null: there's still some.</summary>
    internal float? OutFor => Left <= 0 ? OutAt : null;

    /// <param name="squeeze">0 to 1, the hardest hand on your throat.</param>
    internal void Step(float dt, float squeeze) {
        if(!float.IsFinite(dt + squeeze)) return;
        squeeze = Math.Clamp(squeeze, 0, 1);
        // (a light hand takes far longer than half as hard would: it's to be played with, not only waited for)
        Left = Math.Clamp(Left + dt * (squeeze > 0 ? -squeeze * squeeze / Takes : 1 / Back), 0, 1);
    }

    internal void Clear() => Left = 1;

    /// <summary>Your own screen: darker and blurred from the edges of it on, the lids last. Nothing of it flashes.</summary>
    internal RpSleepy.View Screen {
        get {
            var gone = 1 - Left;
            return gone < .02f ? default : new(.75f * gone * gone, .70f * gone * gone, .45f * gone * gone * gone);
        }
    }

    /// <summary>How far the lids are down with so much breath left, 0 to 1.</summary>
    internal static float Lids(float left) => .65f * (1 - left) * (1 - left);
}
