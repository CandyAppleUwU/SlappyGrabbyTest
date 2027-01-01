using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>A pair's cum as they sent it, going over from where it landed here: no jump, and never both.</summary>
internal sealed class KeptSwap(KeptSwap.SpotOf spotNow, KeptSwap.BoneOf blobBone) {
    internal delegate bool SpotOf(nint actor, int vertex, int[] around, out Vector3 at, out Vector3 normal, out Quaternion rootTurn, OwnPoint? own = null);
    internal delegate void BoneOf(KeptBlob b, nint body, Vector3 skinAt, Vector3 skinNormal, Quaternion bodyTurn, out Vector3 centre, out Quaternion turn, out Vector3 stretch);

    private const double For = 0.5;   // (s)
    private const float Far = 0.2f;   // (m: further, it'd fly there)

    /// <summary>Those of theirs that are new here start from the one that landed here, which is taken out of <paramref name="stays"/>.</summary>
    /// <param name="after">What landed after that stays: it may not be in theirs.</param>
    internal static void Start(KeptGroup was, ushort race, double came, double after, List<KeptBlob> blobs, List<KeptStrand> strands, List<KeptPiece> stays) {
        var on = new HashSet<KeptPiece>(was.Blobs);
        on.UnionWith(was.Strands);
        var looks = new HashSet<string?>();
        foreach(var piece in on) looks.Add(piece.Look);
        var over = new HashSet<KeptPiece>();
        Over(blobs, was.Blobs);
        var elsewhere = Over(strands, was.Strands);
        // (a strand may settle there after this set went out: stays too, but one less for each of theirs that has none here - an older version's lie elsewhere)
        stays.RemoveAll(p => over.Contains(p) || p.SyncLocalAt <= after && (p is not KeptStrand || elsewhere-- > 0));

        // (how many have none here)
        int Over<T>(List<T> all, List<T> landed) where T : KeptPiece {
            var comes = all.FindAll(p => !on.Contains(p) && CumMatch.Of(p) != null);
            // (the colour that's here already: another look has no stand-in yet, all of it would be gone till then)
            foreach(var p in comes)
                if(!looks.Contains(p.Look)) foreach(var look in looks) if(CumMatch.Alike(look, p.Look, 1)) { p.Look = look; break; }
            var here = landed.FindAll(p => p.Race == race && p.SyncLocalAt >= 0 && CumMatch.Of(p) != null);
            var found = CumMatch.Nearest(comes.ConvertAll(static p => CumMatch.Of(p)!.Value), here.ConvertAll(p => CumMatch.Of(p, came)!.Value), CumMatch.Within);
            for(var i = 0; i < found.Length; i++) if(found[i] >= 0) { over.Add(comes[i].Before = here[found[i]]); comes[i].ShotAt = 0; }
            return Array.FindAll(found, static f => f < 0).Length;
        }
    }

    private static float Part(double since) {
        var t = (float)Math.Clamp(since / For, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <param name="there">Put on the body already.</param>
    internal void Drop(KeptBlob b, nint body, bool there, ref Vector3 centre, ref Quaternion turn, ref Vector3 stretch) {
        var now = clock.Elapsed.TotalSeconds;
        if(there && b.BeforeAt < 0) b.BeforeAt = now;
        var over = there ? Part(now - b.BeforeAt) : 0f;
        if(over >= 1f || b.Before is not KeptBlob was || Skin(body) is not { } cloud || was.Read != cloud.Read || (!there && b.Read == cloud.Read) ||
           !spotNow(body, was.Vertex, was.Around, out var at, out var normal, out var bodyTurn, was.Own)) { b.Before = null; return; }
        blobBone(was, body, at, normal, bodyTurn, out var from, out var fromTurn, out var fromStretch);
        if(!there) { (centre, turn, stretch) = (from, fromTurn, fromStretch); return; }
        // (over the skin's bend, not straight through under it)
        var far = Vector3.Distance(from, centre);
        if(far > Far) { b.Before = null; return; }
        var bends = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Transform(Vector3.UnitY, fromTurn), Vector3.Transform(Vector3.UnitY, turn)), -1, 1));
        var bend = far / 2 * MathF.Tan(bends / 4) * 4 * over * (1 - over);
        turn = Quaternion.Slerp(fromTurn, turn, over);
        centre = Vector3.Lerp(from, centre, over) + Vector3.Transform(Vector3.UnitY, turn) * bend;
        stretch = Vector3.Lerp(fromStretch, stretch, over);
    }

    /// <summary>The one that landed here, shown till theirs is put on the body.</summary>
    internal static KeptStrand? Waits(KeptStrand s, nint body) =>
        s.Before is KeptStrand was && Skin(body) is { } cloud && was.Read == cloud.Read && s.Read != cloud.Read ? was : null;

    internal void Strand(KeptStrand s, nint body, Quaternion turned, Vector3[] points) {
        if(s.Before is not KeptStrand was) return;
        var now = clock.Elapsed.TotalSeconds;
        if(s.BeforeAt < 0) {
            var on = Array.FindIndex(was.P, static p => p.State == 2);
            if(now - was.DrawnAt > 0.25 || was.Drawn.Length < was.Count || on < 0 || Skin(body) is not { } cloud || was.Read != cloud.Read ||
               !spotNow(body, was.P[on].Vertex, was.P[on].Around, out var at, out var normal, out _, was.P[on].Own)) { s.Before = null; return; }
            var along = at + normal * (StrandModelRadius * was.P[on].Width * 0.36f + 0.001f) - was.Drawn[on].From;
            s.BeforeAt = now;
            s.BeforeOff = new Vector3[s.Count];
            for(var n = 0; n < s.Count; n++) {
                var (from, off, _) = was.Drawn[Math.Min(n, was.Count - 1)];
                s.BeforeOff[n] = Vector3.Transform(from + off + along - points[n], Quaternion.Inverse(turned));
                if(s.BeforeOff[n].Length() > 2 * Far) { s.Before = null; return; }
            }
        }
        var over = Part(now - s.BeforeAt);
        if(over >= 1f) { s.Before = null; return; }
        for(var n = 0; n < s.Count; n++) points[n] += Vector3.Transform(s.BeforeOff[n], turned) * (1 - over);
    }
}
