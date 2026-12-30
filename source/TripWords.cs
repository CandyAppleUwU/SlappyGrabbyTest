using System;
using System.Globalization;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>A trip as it's told to the one who's led, and to nobody else: one of the server's small messages (letters, numbers, no quotes).</summary>
internal static class TripWords {
    private const string Word = "tr1|";   // (a race's has its table's name there, a cue's "pa": never that)
    private const int Parts = 17;

    internal static bool Is(string text) => text.StartsWith(Word, StringComparison.Ordinal);

    internal static string Say(Trip t) => Word + string.Join('|', (int)t.Door, t.DoorId, N(t.At.X), N(t.At.Y), N(t.At.Z), Say(t.From), Say(t.To), t.Shard, (int)t.Tie);
    private static string Say(in TripPlace p) => string.Join('|', p.Zone, p.House, p.Ward, p.Room, (int)p.Kind);
    private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Null: it isn't one, or none there can be.</summary>
    internal static Trip? Hear(string text) {
        if(!Is(text)) return null;
        var all = text[Word.Length..].Split('|');
        if(all.Length < Parts) return null;   // (longer: a newer version says more)
        var ok = true;
        ulong Whole(int i) { ok &= ulong.TryParse(all[i], NumberStyles.None, CultureInfo.InvariantCulture, out var v); return v; }
        uint Id(int i) { var v = Whole(i); ok &= v <= uint.MaxValue; return (uint)v; }
        int Small(int i) { ok &= int.TryParse(all[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v); return v; }
        float Real(int i) { ok &= float.TryParse(all[i], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) && float.IsFinite(v); return v; }
        TripPlace Place(int i) => new(Id(i), Whole(i + 1), Small(i + 2), Small(i + 3), false, (TripEnd)Small(i + 4));
        var trip = new Trip((TripDoor)Small(0), Id(1), new Vector3(Real(2), Real(3), Real(4)), Place(5), Place(10), Id(15), (TripTie)Small(16));
        return ok && TripRules.Fits(trip) ? trip : null;
    }
}
