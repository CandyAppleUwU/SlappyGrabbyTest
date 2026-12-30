using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Told by where you stood and where you've come out: which door you took. No game in here (tests/Trips).</summary>
internal static class TripTook {
    /// <summary>Which of the doors around you it was, by where you've come out. Null: none of them, or it can't be told yet.</summary>
    /// <param name="was">Where you were, and <paramref name="stood"/> there.</param>
    internal static Trip? Which(in TripPlace was, Vector3 stood, List<TripNear> near, TripPlace here, Vector3 me, TripKnown asks) {
        var left = was;
        TripNear? At(TripDoor door, uint leads = 0) { foreach(var d in near) if(d.Door == door && (leads == 0 || d.Leads == leads)) return d; return null; }
        Trip? By(TripNear? door, TripEnd to, uint shard = 0) =>
            door is { } d && new Trip(d.Door, d.Id, d.At, left, here with { Kind = to }, shard, TripTie.Hand) is var trip && TripRules.Fits(trip) ? trip : null;
        var (sameZone, far) = (here.Zone == was.Zone, Vector3.Distance(me, stood));
        var wards = At(TripDoor.WardNpc) ?? At(TripDoor.WardGate);
        if(TripRules.IsWard(here.Zone) && here.Outside && here.Room == 0 && here.Ward >= 0) {
            // into a ward, over to another, or to its other half
            if((wards ?? At(TripDoor.CityShard)) is { } way && TripRules.LeadsIn(was.Zone, here.Zone)) {
                var shard = asks.WardShardAt(here.Zone, me);
                if(!sameZone || here.Ward != was.Ward || far > 40 && shard != asks.WardShardAt(was.Zone, stood)) return By(way, TripEnd.Ward, shard);
            }
            if(At(TripDoor.WardShard) is { } by && sameZone && here.Ward == was.Ward && far > 10 && asks.WardShardBy(me) is var to and not 0 && to != by.Shard) return By(by, TripEnd.WardShard, to);
        }
        if(wards != null && TripRules.LeadsOut(was.Zone, here.Zone)) return By(wards, TripEnd.WardExit);
        if(At(TripDoor.House) is { } door && (!sameZone || here.House != was.House || here.Room != was.Room)) return here.Kind != TripEnd.Unknown ? By(door, here.Kind) : null;
        if(At(TripDoor.CityShard) is { } city && (!sameZone || far > 12) && asks.CityHas(city.City, here.Zone) && asks.CityShardAt(city.City, city.Id, here.Zone, me) is var out_ and not 0) return By(city, TripEnd.CityShard, out_);
        if(sameZone) return null;
        return By(At(TripDoor.Warp, here.Zone), TripEnd.Warp) ?? (At(TripDoor.WarpNpc) is { } who && asks.Takes(who.Id, here.Zone) ? By(who, TripEnd.Warp) : null) ?? By(At(TripDoor.ZoneLine, here.Zone), TripEnd.Zone);
    }
}
