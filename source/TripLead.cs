using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>You lead somebody and go through a door: once you're there, they're told which one, and where to. Only they are, and only if you've got the setting on.</summary>
internal sealed class TripLead(Settings config, ServerLink link, Pairs pairs, Leading leading, TripDoors doors, TripTies ties, TripAgain again, Func<bool> following) {
    /// <summary>Where you were as you stood at a door with somebody.</summary>
    private sealed record Stood(TripPlace From, Vector3 At, List<TripNear> Doors, List<(string Uid, string Ident, TripTies.Tied Tied)> With, double When);

    private const double Looks = .2, Fresh = 12, Settles = 4, Most = 35;   // (s)

    private Stood? near, going;
    private bool away;
    private double lookedAt, landedAt;

    private bool On => config.Enabled && config.SyncEnabled && config.FollowThroughDoors && !Client.IsGPosing;

    /// <summary>You're on your way, and they aren't told yet: the connection stays, and you're still where you were for it (Sync.cs).</summary>
    internal bool Going => going != null && On && Client.IsLoggedIn && clock.Elapsed.TotalSeconds - going.When < Most;

    internal void Forget() => (near, going, away) = (null, null, false);

    /// <summary>(Every frame, before the connection's looked after.)</summary>
    internal void Step() {
        if(!On || !Client.IsLoggedIn) { Forget(); return; }
        var now = clock.Elapsed.TotalSeconds;
        if(BetweenAreas) {
            if(away) return;
            away = true;
            again.Left();
            going = link.Quicker && near is { } at && now - at.When < Fresh ? at : null;   // (a server that passes no small messages on: nothing to wait for)
            near = null;
            return;
        }
        if(Objects.LocalPlayer is not { } self) return;
        if(away) (away, landedAt) = (false, now);
        if(going is { } from) {
            var here = TripDoors.Here();
            if(TripTook.Which(from.From, from.At, from.Doors, here, self.Position, doors) is { } trip) Tell(from, trip);
            // (which room it is comes a moment after you do. Anywhere else, it's none of theirs to follow: teleported, say)
            else if(now - landedAt > Settles || !(TripSheets.IsHousing(here.Zone) || here.Zone == from.From.Zone)) going = null;
        }
        if(now - lookedAt is >= 0 and < Looks) return;
        lookedAt = now;
        Look(self.Address, self.Position, now);
    }

    private void Look(nint self, Vector3 at, double now) {
        List<(string, string, TripTies.Tied)>? with = null;
        foreach(var (uid, pair) in pairs.ByCode)
            if(pair.Owner != 0 && pair.Ident.Length > 0 && ties.With(pair, self) is { } tied && (leading.ILead(pair) || following())) (with ??= new()).Add((uid, pair.Ident, tied));
        if(with == null) return;
        var found = new List<TripNear>();
        doors.Around(at, found);
        if(found.Count > 0) near = new(TripDoors.Here(), at, found, with, now);
    }

    private void Tell(Stood from, Trip trip) {
        going = null;
        foreach(var (uid, ident, tied) in from.With) {
            link.Tell(uid, TripWords.Say(trip with { Tie = tied.Tie }));
            again.Wait(uid, ident, tied, trip.To, false);
        }
        Log.Information($"[trip] through door {(int)trip.Door} to {(int)trip.To.Kind}: {from.With.Count} told");
    }
}
