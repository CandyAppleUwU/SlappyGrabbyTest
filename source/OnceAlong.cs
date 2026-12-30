using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>A yes for this once goes along through a door: which one, with whom, to where, and till when. Only what the two of you were at as they went ahead.</summary>
internal sealed class OnceAlong {
    private const double Loading = 20;   // (s: they've gone ahead and nothing's been heard yet - as long as a yes outlasts a lost connection)
    private const double Under = 75;     // (s: on your way after them, till you hold on again)

    private readonly Dictionary<string, (TripTie Tie, uint Zone, double Until)> goes = new();

    /// <summary>They lead you now: gone all at once, that yes waits a moment to hear where to.</summary>
    internal void Led(string uid, TripTie tie) {
        if(goes.Count > 32) goes.Clear();
        goes[uid] = (tie, 0, clock.Elapsed.TotalSeconds + Loading);
    }

    /// <summary>You're going after them, to there.</summary>
    internal void After(string uid, TripTie tie, uint zone) => goes[uid] = (tie, zone, clock.Elapsed.TotalSeconds + Under);
    /// <summary>You aren't, or you're there and hold on again.</summary>
    internal void Over(string uid) => goes.Remove(uid);
    internal void Clear() => goes.Clear();

    /// <summary>It isn't used up by the two of you being apart just now. here: they're still around - let go of there, it's over as ever.</summary>
    internal bool Keeps(string uid, TripTie tie, bool here) => goes.TryGetValue(uid, out var one) && one.Tie == tie && (one.Zone != 0 || !here) && clock.Elapsed.TotalSeconds < one.Until;
    /// <summary>The one that counts again there. None: nothing goes along to there.</summary>
    internal TripTie Into(string uid, uint zone) => goes.TryGetValue(uid, out var one) && one.Zone == zone && zone != 0 && clock.Elapsed.TotalSeconds < one.Until ? one.Tie : TripTie.None;
}
