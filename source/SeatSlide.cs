using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Somebody's way from one place on a seat to another: off gently, not at full speed from the first frame on.</summary>
internal sealed class SeatSlide {
    private const float Most = 7f, Takes = .35f;         // (a second: how fast what's left of the way goes; seconds till it's at that)
    private const float Near = .02f;                     // (seat metres: closer than this it's only their breath, whoever has them on their lap)
    private float pace = Most;
    private bool far;

    /// <summary>Where they are on it now. Null: not known yet.</summary>
    internal SeatPlace? At { get; private set; }

    /// <summary>On toward where they go, for so many seconds. The first time: there at once.</summary>
    internal SeatPlace To(in SeatPlace goes, float seconds) {
        if(At is not { } at) { (At, pace, far) = (goes, Most, false); return goes; }
        var off = MathF.Max(Vector3.Distance(at.Spot, goes.Spot), MathF.Abs(MathF.IEEERemainder(goes.Looks - at.Looks, MathF.Tau)) * .3f);
        if(off > Near && !far) pace = 0;
        far = off > Near; pace = far ? MathF.Min(Most, pace + Most / Takes * seconds) : Most;
        var now = SeatPlace.Between(at, goes, 1 - MathF.Exp(-seconds * pace)); At = now; return now;
    }
    internal void Ends() => At = null;
}
