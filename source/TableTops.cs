using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>The tops of the card tables that are out, for whatever's put down or thrown: none of them is the game's own.</summary>
internal static class TableTops {
    private static (CardFrame Table, CardKind Kind, long Item)[] tops = [];

    internal static IReadOnlyList<(CardFrame Table, CardKind Kind, long Item)> All => tops;
    internal static void Are((CardFrame Table, CardKind Kind, long Item)[] now) => tops = now;

    /// <summary>...and what's round: a table in a tub, the tub's own rim. How far out it begins and ends, metres.</summary>
    internal readonly record struct Round(Vector3 At, float Least, float Most);
    private static Round[] rounds = [];
    internal static void Rounds(ReadOnlySpan<Round> now) { if(!now.SequenceEqual(rounds)) rounds = now.ToArray(); }

    /// <summary>The first of them that way. False: none, as far as that.</summary>
    internal static bool Hit(Vector3 from, Vector3 way, float far, out Vector3 at) {
        at = default; if(way.Y > -.02f) return false; var least = far;
        foreach(var (table, kind, _) in tops) { var t = (table.Top - from.Y) / way.Y; if(t <= 0 || t >= least) continue; var hit = from + way * t; var own = table.Own(hit); if(CardTable.Off(kind, new(own.X, own.Y)) > -.01f) continue; (least, at) = (t, hit); }
        foreach(var round in rounds) { var t = (round.At.Y - from.Y) / way.Y; if(t <= 0 || t >= least) continue; var hit = from + way * t; var off = new Vector2(hit.X - round.At.X, hit.Z - round.At.Z).Length(); if(off >= round.Least && off <= round.Most) (least, at) = (t, hit); }
        return least < far;
    }
}
