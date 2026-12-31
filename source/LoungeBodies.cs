using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever lies on a lounger or a mattress, or hangs in a ring, as they're drawn: put on it all of them, wherever it is.</summary>
internal sealed class LoungeBodies(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly WholeBody wholeBody = new(parts.KissBones, parts.Standing);
    private RaceBone[] to = [];
    // (somebody's own axes on a thing's: their left is its x, up is up, ahead is -y)
    private static readonly Quaternion Onto = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);

    /// <summary>(The bone update, before the hands)</summary>
    internal bool Lies(nint who, Seats.Sitter s, RpItem item) {
        if(WholeBody.RestOf(who) is not { } rest || !Root(who, out var rootAt, out var rootTurn, out var scale) || WholeBody.StanceOf(who, rest) is not { Good: true } b) return false;
        var p = item.P; var g = p.Rig.Garden!; var size = MathF.Max(scale.Y, .05f); var n = rest.Rest.Length; if(to.Length < n) to = new RaceBone[n + 32];
        // (a ring's as big as whoever's in it asks for: a small one would fall through)
        if(g.Carries == "ring") p.Size += (Math.Clamp(size * b.LegLong / .81f, .45f, 1.7f) - p.Size) * (1 - MathF.Exp(-Math.Clamp(lastDt, 0, .1f) * 5));
        var on = s.Seat == 1 && g.On2.Length > 0 ? g.On2 : g.On; var k = p.Size / size; var time = Pools.Tide + (who.GetHashCode() & 31) * .7f; var way = Way(who); var asleep = PassedOut.Is(who); if(asleep) way = 0;
        float x = 0, y = 0;
        if(g.Recline > 0) { var at = p.Rig.Sits[0]; (x, y) = (at[0], at[1]); WaterPoses.Lounges(b, new(at[2] * k, g.Recline, 0, way, 0), time); }
        else if(on.Length < 3) return false;
        else {
            (x, y) = (on[0], on[1]); float At(int i) => on.Length > i ? on[i] : 0;
            if(g.Carries == "ring") WaterPoses.Ring(b, 0, on[2] * k, At(3) * k, At(4) * k, At(5) * k, way, time);
            else if(g.Carries == "back") WaterPoses.Lounges(b, new(on[2] * k, At(3), 0, way, At(4) * k), time);
            else WaterPoses.Lounges(b, new(on[2] * k, 0, At(4) * k, way, 0), time);
        }
        b.To(to);
        // from there into their own room: moved as they've moved themselves, on the thing as it lies now
        var by = s.By; var turn = Quaternion.Normalize(p.Grip.Turn * Onto * Quaternion.CreateFromAxisAngle(Vector3.UnitY, by.Turn)); var from = p.Grip.At + Vector3.Transform(new Vector3(x, y, 0) * p.Size, p.Grip.Turn) + Vector3.Transform(new Vector3(by.Left, by.Up, by.Ahead), turn);
        var back = Quaternion.Inverse(rootTurn); var spin = Quaternion.Normalize(back * turn); var off = Vector3.Transform(from - rootAt, back) / size;
        for(var i = 0; i < n; i++) to[i] = new(off + Vector3.Transform(to[i].At, spin), Quaternion.Normalize(spin * to[i].Turn));
        if(WholeBody.SitOf(who, rest) is { Good: true } sit) s.Moves.Look(sit, to, asleep || s.Looks is not { } look ? null : Vector3.Transform(look - rootAt, back) / size, Math.Clamp(lastDt, 0, .1f));
        s.Place = null; if(wholeBody.Put(who, rest, to, b.Own, SmoothStep(s.W)) is not { } touched) return false;
        its.Crouching.NotePosed(who, touched); return true;
    }
    /// <summary>Which way they've picked to lie: the same choice as for how they sit.</summary>
    private int Way(nint who) { if(SelfActor()?.Address == who) return config.RpSitPose; foreach(var pair in pairs.All) if(pair.Owner == who) return pair.Games.Around.SitPose; return 0; }
}
