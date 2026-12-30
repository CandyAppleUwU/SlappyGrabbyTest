using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>What a pair rides, sits on, has on a tray, turns on a grill, types at, has on.</summary>
internal sealed record AroundSaid((string Key, int Jumps)? Ride = null, (string Key, int Seat, bool Arms)? Seat = null, int SitPose = 0, List<(int Number, string Tray, int Seat, float Turned)>? OnTrays = null,
    (string Key, int Count, AroundSaid.Turning Act, int Spot)? Grill = null, string? Laptop = null, AroundSaid.Worn? Cuffs = null) {
    /// <summary>At a grill. (Sent as a number: only new ones at the end)</summary>
    internal enum Turning { Flip, Put, Take }
    /// <summary>Handcuffs: which, behind the back, how high, how far out, how far apart.</summary>
    internal readonly record struct Worn(string Key, bool Back, float Up, float Out, float Apart);
}
