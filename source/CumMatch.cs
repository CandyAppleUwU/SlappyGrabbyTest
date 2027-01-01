using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Which of the cum on someone here is which of it on another screen: the nearest to each other on the body at rest, each one once.</summary>
internal static class CumMatch {
    /// <summary>The same shot lands that near on both screens (m on the body at rest).</summary>
    internal const float Within = 0.1f;
    /// <summary>A strand may settle that much later on one screen than on the other (s - Shots.StepStrands).</summary>
    internal const double StrandLater = 3.5;
    private const double Later = 1;   // (s: landed here this much after theirs came, it can't be in it)

    /// <summary>One piece, from where to where it lies.</summary>
    /// <param name="After">Too late here for theirs to have it: in it only if it's the same shot.</param>
    internal readonly record struct Piece(Vector3 From, Vector3 To, Vector3 FromFaces, Vector3 ToFaces, string? Look, KeptPiece? Shot = null, bool After = false);

    /// <summary>Null: nothing of it is on their skin.</summary>
    internal static Piece? Of(KeptPiece piece, double came = double.MaxValue) {
        KeptAnchor from = default, to = default;
        if(piece is KeptBlob b) from = to = b.OnSkin ? b.Anchor : default;
        else foreach(var p in ((KeptStrand)piece).P) if(p.State == 2 && p.Anchor.Known) (from, to) = (from.Known ? from : p.Anchor, p.Anchor);
        return from.Known ? new(from.WireRest, to.WireRest, from.Normal, to.Normal, piece.Look, piece, piece.ShotAt > came || piece.SyncLocalAt > came + Later + (piece is KeptStrand ? StrandLater : 0)) : null;
    }

    /// <summary>The same shot on both screens, rolled with the same dice. A strand's width goes against its first: the shooter's looks come rounded.</summary>
    internal static bool SameShot(KeptPiece? a, KeptPiece? b) {
        if(a is KeptBlob x && b is KeptBlob y) return (Half)x.Streak == (Half)y.Streak && As(x.Size, y.Size, 0.03f);
        if(a is not KeptStrand s || b is not KeptStrand t || s.Count != t.Count || !As(s.P[0].Width, t.P[0].Width, 0.03f)) return false;
        for(var i = 1; i < s.Count; i++) if(!As(s.P[i].Width * t.P[0].Width, t.P[i].Width * s.P[0].Width, 0.001f)) return false;
        return true;
        static bool As(float a, float b, float off) => MathF.Abs(a - b) <= off * MathF.Max(a, b);
    }

    /// <summary>The one they sent that's the same shot as what landed here, if it's to be seen.</summary>
    internal static KeptPiece? There(KeptPiece landed, IEnumerable<KeptPiece> on, Func<KeptPiece, bool> shown) {
        if(Of(landed) is not { } one) return null;
        foreach(var p in on)
            if(p != landed && p.SyncLocalAt < 0 && landed.ShotAt < p.ShotAt + ClimaxLength + 1 && p.Race == landed.Race &&
               SameShot(p, landed) && Of(p) is { } sent && Near(sent, one, Within, out _) && shown(p)) return p;
        return null;
    }

    private static bool Near(in Piece a, in Piece b, float within, out float far) =>
        (far = float.Max(Vector3.Distance(a.From, b.From), Vector3.Distance(a.To, b.To))) <= within && Alike(a.Look, b.Look) && SameSide(a.FromFaces, b.FromFaces) && SameSide(a.ToFaces, b.ToFaces);

    /// <summary>For each that comes, the one here it takes the place of: the same shot, else the nearest left. -1: none.</summary>
    internal static int[] Nearest(IReadOnlyList<Piece> comes, IReadOnlyList<Piece> here, float within) {
        var found = new int[comes.Count];
        Array.Fill(found, -1);
        var taken = new ulong[here.Count];
        Array.Fill(taken, ulong.MaxValue);
        // (each takes its nearest, and goes on to its next if a nearer one wants that. How far and which is one number: a distance's bits sort as it does,
        // the top one is set for all but the same shot)
        var ways = ArrayPool<ulong>.Shared.Rent(comes.Count * here.Count);
        var (at, end) = (new int[comes.Count], new int[comes.Count]);
        for(var next = 0; next < comes.Count; next++) {
            var one = comes[next];
            var first = at[next] = end[next] = next * here.Count;
            for(var h = 0; h < here.Count; h++) {
                var other = here[h];
                if(!Near(one, other, within, out var far)) continue;
                var same = SameShot(one.Shot, other.Shot);
                if(other.After && !same) continue;
                var last = end[next]++;
                ways[last] = (ulong)(BitConverter.SingleToUInt32Bits(far) | (same ? 0 : 1u << 31)) << 32 | (uint)h;
                if(ways[last] < ways[first]) (ways[first], ways[last]) = (ways[last], ways[first]);
            }
            for(var c = next; at[c] < end[c];) {
                if(at[c] == c * here.Count + 1) Array.Sort(ways, at[c], end[c] - at[c]);
                var way = ways[at[c]++];
                var (h, mine) = ((int)(uint)way, way >> 32 << 32 | (uint)c);
                if(mine >= taken[h]) continue;
                var was = taken[h];
                (found[c], taken[h]) = (h, mine);
                if(was == ulong.MaxValue) break;
                c = (int)(uint)was;
                found[c] = -1;
            }
        }
        ArrayPool<ulong>.Shared.Return(ways);
        return found;
    }

    // (not the thigh across from it)
    private static bool SameSide(Vector3 a, Vector3 b) => a == Vector3.Zero || b == Vector3.Zero || Vector3.Dot(a, b) > 0.3f;

    /// <summary>The same look. A colour goes out rounded, so it can be a shade off.</summary>
    internal static bool Alike(string? a, string? b, int off = 2) {
        if(a == b) return true;
        if(a == null || b == null || a.Length != b.Length || a.LastIndexOf('|') is var bar && (bar < 0 || a.Length - bar != 7 || string.CompareOrdinal(a, 0, b, 0, bar + 1) != 0)) return false;
        for(var i = bar + 1; i < a.Length; i += 2)
            if(!byte.TryParse(a.AsSpan(i, 2), NumberStyles.HexNumber, null, out var x) || !byte.TryParse(b.AsSpan(i, 2), NumberStyles.HexNumber, null, out var y) || Math.Abs(x - y) > off) return false;
        return true;
    }
}
