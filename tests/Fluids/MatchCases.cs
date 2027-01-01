using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static GrabbySlappy.Tests.Program;

namespace GrabbySlappy.Tests;

/// <summary>Which of a pair's cum is which that landed here (CumMatch).</summary>
internal static class MatchCases {
    private static readonly Type match = Headless.Dll.GetType("GrabbySlappy.CumMatch", true)!, piece = match.GetNestedType("Piece", Headless.Any)!;
    private const string White = "cumshot/silver|ffffff";

    private static object? Ask(string what, params object?[] args) => match.GetMethod(what, Headless.Any)!.Invoke(null, args);
    private static object Piece(Vector3 from, Vector3 to, Vector3 faces, string? look = White, object? shot = null) => Activator.CreateInstance(piece, from, to, faces, faces, look, shot, false)!;
    private static int[] Nearest(object[] comes, object[] here) {
        Array Of(object[] all) { var list = Array.CreateInstance(piece, all.Length); all.CopyTo(list, 0); return list; }
        return (int[])Ask("Nearest", Of(comes), Of(here), .1f)!;
    }

    private static void Run() {
        var dice = new Random(3);
        var wrong = 0;
        for(var round = 0; round < 300; round++) {
            Vector3[] Some() => [.. Enumerable.Range(0, dice.Next(40)).Select(_ => new Vector3(dice.NextSingle(), dice.NextSingle(), dice.NextSingle()) * .3f)];
            var (comes, here) = (Some(), Some());
            var wanted = Enumerable.Repeat(-1, comes.Length).ToArray();
            foreach(var (c, h, far) in comes.SelectMany((a, c) => here.Select((b, h) => (c, h, Far: Vector3.Distance(a, b)))).Where(w => w.Far <= .1f).OrderBy(w => w.Far))
                if(wanted[c] < 0 && !wanted.Contains(h)) wanted[c] = h;
            if(!Nearest([.. comes.Select(p => Piece(p, p, default))], [.. here.Select(p => Piece(p, p, default))]).SequenceEqual(wanted)) wrong++;
        }
        Check("the nearest two of all first, then the next, each one once", wrong == 0, wrong);

        var (at, front) = (new Vector3(.1f, 1, .1f), Vector3.UnitZ);
        bool One(object come, object here) => Nearest([come], [here])[0] == 0;
        Check("9 cm off: the same one - 11, or one end of a strand that far: another", One(Piece(at, at, front), Piece(at + front * .09f, at, front)) && !One(Piece(at, at, front), Piece(at + front * .11f, at + front * .11f, front)) && !One(Piece(at, at, front), Piece(at, at + front * .11f, front)));
        Check("the thigh across from it: another", !One(Piece(at, at, front), Piece(at + front * .02f, at + front * .02f, -front)));
        Check("a shade off, as a colour's rounded on its way: the same - another colour or kind: another, however close",
            One(Piece(at, at, front), Piece(at, at, front, "cumshot/silver|fefffe")) && !One(Piece(at, at, front), Piece(at, at, front, "cumshot/silver|ffe0ff")) && !One(Piece(at, at, front), Piece(at, at, front, "cumblob/silver|ffffff")) && !One(Piece(at, at, front), Piece(at, at, front, null)));

        object On(Vector3 rest, Vector3? sentAs = null) => Headless.New("KeptAnchor", ("Known", true), ("Rest", rest), ("Normal", front), ("OldRest", sentAs));
        object Kept(double landed, params object[] on) => Headless.New("KeptStrand", ("SyncLocalAt", landed), ("Look", White), ("Count", on.Length + 2),
            ("P", (object[])[Headless.New("KeptPoint", ("State", 3)), .. on.Select(a => Headless.New("KeptPoint", ("State", 2), ("Anchor", a))), Headless.New("KeptPoint", ("State", 4))]));
        var strand = Kept(0, On(at), On(at * 3), On(at * 2, at * 4));
        Check("a strand goes by its first and last spot on the skin, as they're sent", Equals(Ask("Of", strand, double.MaxValue), Piece(at, at * 4, front, shot: strand)), Ask("Of", strand, double.MaxValue));
        Check("none on it: nothing to go by - nor for a drop on the floor", Ask("Of", Kept(0), double.MaxValue) == null && Ask("Of", Headless.New("KeptBlob", ("Anchor", On(at))), double.MaxValue) == null);
        bool In(object one) => !(bool)Headless.PairValue(Ask("Of", one, 50.0)!, "After")!;
        object Drop(double landed, double shot = 49) => Headless.New("KeptBlob", ("SyncLocalAt", landed), ("ShotAt", shot), ("OnSkin", true), ("Anchor", On(at)));
        Check("in what came at 50 s: a drop landed here by 51, a strand by 54.5 - and shot before it", In(Drop(51)) && !In(Drop(51.1)) && !In(Drop(50.6, 50.1)) && In(Kept(54.5, On(at))) && !In(Kept(54.6, On(at))));
    }
}
