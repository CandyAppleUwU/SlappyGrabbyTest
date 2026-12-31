using SlappyProps;

namespace GrabbySlappy;

/// <summary>More than one on the same place: whoever comes after sits or lies beside who's there, and moves over from that as they like.</summary>
internal static class SeatShare {
    internal const int Most = 4;                            // (on one place)
    private const float Apart = .30f;                       // (metres)

    /// <summary>How many there are on it but for that one, nobody who's on a lap.</summary>
    internal static int On(Seats seats, string key, int seat, nint but) { var n = 0; foreach(var (who, s) in seats.Sitting) if(who != but && s.Key == key && s.Seat == seat && s.Way != SeatWay.Lap && (s.Wants || s.W > .3f)) n++; return n; }
    /// <summary>Nobody else gets on.</summary>
    internal static bool Full(Seats seats, RpItem item) { var key = Game.PoolKey(item); for(var i = 0; i < Seats.Places(item.P).Length; i++) if(On(seats, key, i, 0) < Most) return false; return true; }
    /// <summary>How far over to begin with: to one side of whoever's there, then to the other.</summary>
    internal static SeatNudge Beside(Seats seats, string key, int seat, nint you) { var n = On(seats, key, seat, you); return n == 0 ? default : new SeatNudge((n % 2 == 1 ? 1 : -1) * ((n + 1) / 2) * Apart, 0, 0, 0).Fair(); }
}
