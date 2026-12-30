using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever's sat on a chair, in a tub, as they're drawn: on their place on it.</summary>
internal sealed class SeatBodies(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly WholeBody wholeBody = new(parts.KissBones, parts.Standing);
    private RaceBone[] now = [], to = [];

    /// <summary>(The bone update, before the hands)</summary>
    internal void Pose() {
        var all = Games.Around.Seats.Sitting; if(all.Count == 0) return;
        foreach(var (who, s) in all) if(s.W > 0 && ObjectAlive(who) && !its.Scene.CarryMoved(who) && !FarFromCamera(who, SatWithin) && props.Find(s.Item, out var item)) s.Shown = Sits(who, s, item);
    }
    private bool Sits(nint who, Seats.Sitter s, RpItem item) {
        if(WholeBody.RestOf(who) is not { } rest || !Root(who, out var rootAt, out var rootTurn, out var rootScale)) return false;
        if(WholeBody.SitOf(who, rest) is not { Good: true } sit) return false;
        var n = rest.Rest.Length; if(now.Length < n) (now, to) = (new RaceBone[n + 32], new RaceBone[n + 32]);
        if(!wholeBody.Reads(who, rest, now)) return false;
        // the seat, as their own skeleton measures
        var p = item.P; var size = MathF.Max(rootScale.Y, .05f); var toModel = Quaternion.Inverse(rootTurn); Vector3 In(Vector3 world) => Vector3.Transform(world - rootAt, toModel) / size; Vector3 On(Vector3 spot) => p.Grip.At + Vector3.Transform(spot * p.Size, p.Grip.Turn); Vector3 Way(Vector3 way) => Vector3.Transform(Vector3.Transform(way, p.Grip.Turn), toModel);
        var faces = Vector3.Transform(Seats.FacesAt(p, s.Seat), toModel); var at = p.Rig.Sits[Math.Clamp(s.Seat, 0, p.Rig.Sits.Length - 1)]; var tub = p.Rig.Wet > 0; var spot = new Vector3(at[0], at[1], at[2]);
        // (a small one sits further forward: their back wouldn't reach)
        var small = Math.Clamp(1 - sit.Legs * size / (.90f * p.Size), 0, .6f); var ahead = tub ? new Vector3(-MathF.Cos(at[3]), -MathF.Sin(at[3]), 0) : -Vector3.UnitY; spot += ahead * small * (tub ? .24f : .46f);
        var floor = In(On(new(spot.X, spot.Y, tub ? p.Rig.Deep : 0))).Y + BodyState.Lift(who) / size;   // (high shoes: their foot is that much further up)
        SitHand? left = null, right = null;
        if(s.Laid) { if(Free(who, 0)) left = Hand(0); if(Free(who, 1)) right = Hand(1); }
        sit.Lay(now, to, In(On(spot)), MathF.Atan2(faces.X, faces.Z), floor, left, right);
        if(wholeBody.Put(who, rest, to, sit.Own, SmoothStep(s.W)) is not { } touched) return false;
        its.Crouching.NotePosed(who, touched); return true;

        SitHand? Hand(int side) {
            var way = side == 0 ? 1f : -1;
            if(!tub) { if(p.Rig.HandsOn.Length < 3) return null; var r = p.Rig.HandsOn; return new(In(On(new(way * r[0], r[1], r[2]))), Way(new(way * .06f, -1, -.05f)), Way(Vector3.UnitZ)); }
            // (along the rim to that side, if nobody sits there)
            var n = p.Rig.Sits.Length; if(Games.Around.Seats.At(s.Key, (s.Seat + (side == 0 ? n - 1 : 1)) % n) != 0 || p.Rig.Rim.Length < 3) return null; var far = p.Rig.HandsOn.Length > 0 ? p.Rig.HandsOn[0] : .98f; var a = at[3] - way * MathF.Asin(Math.Clamp(sit.Span * size / p.Size / far, .2f, .72f)); var (sin, cos) = MathF.SinCos(a);
            return new(In(On(new(far * cos, far * sin, p.Rig.Rim[2]))), Way(Vector3.Normalize(new Vector3(sin, -cos, 0) * way + new Vector3(cos, sin, 0) * .25f)), Way(Vector3.UnitZ), true);
        }
    }
    // (something taken up: the arm goes from where it is, not from hanging down first)
    private bool Free(nint who, int side) => props.Held(who, side) == null && its.Hands.RpHelped(who, side, true) == null || its.Hands.RpArmOf(who, side) is not { Weight: >= 1 };
}
