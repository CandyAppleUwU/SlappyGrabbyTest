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
    internal readonly record struct Round(Vector3 At, float Least, float Most, float Square = 0, Quaternion Turn = default) {
        /// <summary>How far out that is, as far as a round one goes (a square one: further to its corners).</summary>
        internal float Off(Vector3 on) {
            if(Square <= 0) return new Vector2(on.X - At.X, on.Z - At.Z).Length();
            var own = Vector3.Transform(on - At, Quaternion.Inverse(Turn)); return new Vector2(own.X, own.Y).Length() / RoundSquare.Far(MathF.Atan2(own.Y, own.X), Square);
        }
    }
    /// <summary>...and what's square: a dining table, half how long and how wide.</summary>
    internal readonly record struct Board(Vector3 At, Quaternion Turn, float Long, float Wide);
    private static Board[] boards = [];
    internal static void Boards(ReadOnlySpan<Board> now) { if(!now.SequenceEqual(boards)) boards = now.ToArray(); }
    private static Round[] rounds = [];
    internal static void Rounds(ReadOnlySpan<Round> now) { if(!now.SequenceEqual(rounds)) rounds = now.ToArray(); }

    /// <summary>The first of them that way. False: none, as far as that.</summary>
    internal static bool Hit(Vector3 from, Vector3 way, float far, out Vector3 at) {
        at = default; if(way.Y > -.02f) return false; var least = far;
        foreach(var (table, kind, _) in tops) { var t = (table.Top - from.Y) / way.Y; if(t <= 0 || t >= least) continue; var hit = from + way * t; var own = table.Own(hit); if(CardTable.Off(kind, new(own.X, own.Y)) > -.01f) continue; (least, at) = (t, hit); }
        foreach(var round in rounds) { var t = (round.At.Y - from.Y) / way.Y; if(t <= 0 || t >= least) continue; var hit = from + way * t; var off = round.Off(hit); if(off >= round.Least && off <= round.Most) (least, at) = (t, hit); }
        foreach(var board in boards) { var t = (board.At.Y - from.Y) / way.Y; if(t <= 0 || t >= least) continue; var hit = from + way * t; var own = Vector3.Transform(hit - board.At, Quaternion.Inverse(board.Turn)); if(MathF.Abs(own.X) < board.Long && MathF.Abs(own.Y) < board.Wide) (least, at) = (t, hit); }
        return least < far;
    }
}
