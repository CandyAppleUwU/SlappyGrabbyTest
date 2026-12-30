using System;

namespace GrabbySlappy;

/// <summary>What the server was last told of who and where you are, and when it's to be told again. While you go through a door with somebody to tell where to, that waits (TripLead.cs).</summary>
internal sealed class HereSaid {
    private const double Looks = 1, Again = 30, Soon = 2;   // (s: looked at so often; said again unchanged after that long; after that, with somebody who has nothing of yours)

    private string last = string.Empty;
    private DateTime lookedAt, saidAt;
    private bool soon, gone;
    private Func<bool> away = static () => false;

    internal bool Said => last.Length > 0;
    /// <summary>On your way: for the server you're still where you were, and the connection stays.</summary>
    internal bool Away => away();
    internal void Also(Func<bool> goes) => away = goes;

    /// <summary>Another connection: it's been told nothing.</summary>
    internal void Anew() => last = string.Empty;
    /// <summary>Said again as soon as may be.</summary>
    internal void Now() => lookedAt = saidAt = DateTime.MinValue;
    /// <summary>Somebody's come who has nothing of yours. (several at once: one for them all)</summary>
    internal void Someone() => soon = true;

    /// <summary>It's time to look whether there's anything to say.</summary>
    internal bool Due() {
        if((DateTime.UtcNow - lookedAt).TotalSeconds <= Looks) return false;
        lookedAt = DateTime.UtcNow;
        return true;
    }

    /// <summary>That's to be said now. moved: it's another place or character than last time.</summary>
    internal bool Says(string here, out bool moved) {
        moved = here != last;
        if(!moved && (DateTime.UtcNow - saidAt).TotalSeconds <= (soon ? Soon : Again)) return false;
        (soon, last, saidAt) = (false, here, DateTime.UtcNow);
        return true;
    }

    /// <summary>(Between two areas) true once, as you leave: whoever was around you isn't any more.</summary>
    internal bool Leaves() { var first = !gone; gone = true; return first; }
    internal void Back() => gone = false;
}
