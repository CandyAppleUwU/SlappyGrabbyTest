using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Two who were joined and went through a door one after the other: once both are there, whoever held on takes hold again.</summary>
internal sealed class TripAgain(Pairs pairs, Leading leading, TripTies ties, OnceAlong once) {
    /// <param name="Led">It's them who lead: you walk up to them.</param>
    private sealed record Waits(string Uid, string Ident, TripTies.Tied Tied, TripPlace To, bool Led, double Since);

    private const double For = 60, Between = .5;     // (s: that long it's waited for; so often it's tried)
    private const float Near = 4.5f, Sees = 45, Floors = 15;

    private readonly List<Waits> waiting = new();
    private double triedAt;

    internal void Wait(string uid, string ident, TripTies.Tied tied, in TripPlace to, bool led) {
        waiting.RemoveAll(w => w.Uid == uid);
        waiting.Add(new(uid, ident, tied, to, led, clock.Elapsed.TotalSeconds));
    }
    internal void Over(string uid) { waiting.RemoveAll(w => w.Uid == uid); once.Over(uid); }
    /// <summary>You went on somewhere else: nobody who came after you is waited for here.</summary>
    internal void Left() => waiting.RemoveAll(static w => !w.Led);
    internal void Clear() { waiting.Clear(); once.Clear(); }

    internal void Step() {
        if(waiting.Count == 0 || Objects.LocalPlayer is not { } self || !WorldSteady()) return;
        var now = clock.Elapsed.TotalSeconds;
        if(now - triedAt is >= 0 and < Between) return;
        triedAt = now;
        var here = TripDoors.Here();
        for(var i = waiting.Count - 1; i >= 0; i--) {
            var w = waiting[i];
            if(now - w.Since > For) { waiting.RemoveAt(i); once.Over(w.Uid); continue; }
            if(!TripRules.Same(here, w.To) || At(w) is not { } at || !pairs.ByCode.TryGetValue(w.Uid, out var pair) || pair.Owner == 0) continue;
            var off = FlatDistance(self.Position, at);
            if(off > Near) continue;
            if(ties.With(pair, self.Address) != null) { waiting.RemoveAt(i); once.Over(w.Uid); continue; }   // (joined, whoever it was that took hold)
            if(w.Tied.Holds && ties.Again(w.Tied, pair.Owner, w.Ident, off)) {
                waiting.RemoveAt(i);
                once.Over(w.Uid);
                Log.Information($"[trip] both there - taken hold of again");
            }
        }
    }

    /// <summary>To whoever led you, once you're where they are. Null: stay as you are. (since: a key of yours after that ends it)</summary>
    internal Vector3? Goal(System.DateTime moved) {
        foreach(var w in waiting) {
            if(!w.Led || (System.DateTime.UtcNow - moved).TotalSeconds < clock.Elapsed.TotalSeconds - w.Since - .2) continue;
            if(Objects.LocalPlayer is not { } self || !TripRules.Same(TripDoors.Here(), w.To) || At(w) is not { } at) continue;
            if(FlatDistance(self.Position, at) is var off && off > TripTies.Beside(w.Tied.Tie) && off <= Sees && System.MathF.Abs(self.Position.Y - at.Y) <= Floors) return at;
        }
        return null;
    }

    // (where the game has them - not where they're drawn, beside you)
    private Vector3? At(Waits w) => w.Ident.Length > 0 && pairs.ByIdent.TryGetValue(w.Ident, out var who) ? leading.LeaderReallyAt(who) : null;
}
