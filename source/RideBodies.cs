using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever's riding, as they're drawn: all of them on their ride, the ride under them.</summary>
internal sealed class RideBodies(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly WholeBody wholeBody = new(parts.KissBones, parts.Standing);
    private RaceBone[] to = [], now = [];

    /// <summary>(The bone update, before the hands) everyone on one.</summary>
    internal void Pose() {
        var riders = Games.Around.Rides.Riders; if(riders.Count == 0) return;
        foreach(var (who, r) in riders) if(r.W > 0 && ObjectAlive(who) && !its.Scene.CarryMoved(who)) Rides(who, r, FarFromCamera(who, SatWithin));
    }

    private void Rides(nint who, Rides.Rider r, bool unseen) {
        if(WholeBody.RestOf(who) is not { } rest || !Root(who, out var at, out var turn, out var scale)) return;
        if(r.Pose == null || r.PosedFor != rest) (r.Pose, r.PosedFor) = (new RidePose(rest.Names, rest.Parents, rest.Rest, r.Shape.Kind), rest);
        if(!r.Pose.Good) return; if(AsDrawn(who, r.Pose) is { } drawn) r.Pose.Seen(drawn, lastDt);
        var size = MathF.Max(scale.Y, .05f); r.Pose.Wears(BodyState.Lift(who) / size); var made = r.Pose.Fits * size; r.Motion ??= new(r.Shape.Kind, r.Shape.Wheel * made, r.Seed);
        var ahead = Vector3.Transform(Vector3.UnitZ, turn); var yaw = MathF.Atan2(ahead.X, ahead.Z); var m = r.Motion; var dt = lastDt; var lift = BodyState.Lift(who); var ground = at - Vector3.UnitY * lift;
        // (in the air: the game knows of you; of others too, mostly. Else: nothing under their feet)
        var floor = Floor(r, ground, m.Heading, made); var jumps = BodyState.Jumps(who) || ground.Y - floor.Under > .30f * size && ground.Y - floor.Under < 6;
        m.Step(at, yaw, jumps, (floor.Front, floor.Back, (r.Shape.Front - r.Shape.Back) * made), dt, BodyState.Sprints(who));
        if(r.Said > 0 && r.Said != m.Jumps % 1000 && !jumps) m.Jumps = r.Said;   // (the same tricks here as there)
        var left = Free(who, 0); var right = Free(who, 1); var facing = MathF.IEEERemainder(m.Heading - yaw, MathF.Tau); if(to.Length < rest.Rest.Length) to = new RaceBone[rest.Rest.Length + 32];
        r.Pose.Pose(m, r.Shape, facing, left, right, dt, to); var w = SmoothStep(r.W);
        // where it is: under them; till they're on it, on its way there from where it stood
        var under = new SlappyProps.Pose(at + Vector3.Transform(r.Pose.RideAt * size, turn), Quaternion.Normalize(turn * r.Pose.RideTurn * RidePose.Stood));
        r.At = r.Wants && w < 1 ? new(Vector3.Lerp(r.From.At, under.At, w), RaceSeat.Mid(r.From.Turn, under.Turn, w)) : !r.Wants ? new(r.At.At, Quaternion.Slerp(r.At.Turn, Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitY, m.Heading) * RidePose.Stood), 1 - MathF.Exp(-dt * 7))) : under;
        if(props.Find(r.Item, out var item)) { item.P.Grip = r.At; item.P.Size = made; }
        if(unseen) return;
        // (whoever they've picked: their head goes there, not where they ride)
        if((r.Looks != null || r.Head.Glancing) && WholeBody.SitOf(who, rest) is { Good: true } them) {
            if(now.Length < rest.Rest.Length) now = new RaceBone[rest.Rest.Length + 32];
            var aims = wholeBody.Reads(who, rest, now) ? r.Head.Glances(them, now, to, r.Looks is { } on ? Vector3.Transform(on - at, Quaternion.Inverse(turn)) / size : null, dt) : null; Games.Around.Seats.Gaze.Aims(who, turn, r.Looks == null ? null : aims);
        }
        if(wholeBody.Put(who, rest, to, r.Pose.Own, w) is { } touched) its.Crouching.NotePosed(who, touched);
    }
    /// <summary>What Customize+ made of their legs, by how they were posed a frame ago and how that was drawn. Null: not known.</summary>
    private static RidePose.Drawn? AsDrawn(nint who, RidePose pose) {
        var legs = BodyFor(who).Legs; if(!legs.Known(renderFrame - 1)) return null;
        var (upper, lower, hips, shoulders) = (0f, 0f, Vector3.Zero, Vector3.Zero);
        for(var side = 0; side < 2; side++) {
            var j = pose.Joints(side); if(!legs.Has(j.Hip) || !legs.Has(j.Knee) || !legs.Has(j.Ankle) || !legs.Has(j.Shoulder)) return null;
            upper += Vector3.Distance(legs.DrawnAt(j.Hip), legs.DrawnAt(j.Knee)) / MathF.Max(Vector3.Distance(legs.LeftAt(j.Hip), legs.LeftAt(j.Knee)), .01f) / 2;
            lower += Vector3.Distance(legs.DrawnAt(j.Knee), legs.DrawnAt(j.Ankle)) / MathF.Max(Vector3.Distance(legs.LeftAt(j.Knee), legs.LeftAt(j.Ankle)), .01f) / 2;
            hips += (legs.DrawnAt(j.Hip) - legs.LeftAt(j.Hip)) / 2; shoulders += (legs.DrawnAt(j.Shoulder) - legs.LeftAt(j.Shoulder)) / 2;
        }
        return new(upper, lower, hips, shoulders);
    }
    /// <summary>Whose legs are to be measured as they're drawn.</summary>
    internal bool Measures(nint who) => Games.Around.Rides.Riders.TryGetValue(who, out var r) && r.W > 0;
    internal void Measured(List<nint> all) { foreach(var who in Games.Around.Rides.Riders.Keys) if(Measures(who) && !all.Contains(who) && Presence.Has(who)) all.Add(who); }

    /// <summary>Nothing in that hand, and nothing of ours has it.</summary>
    // (something taken up: the arm goes from where it is, not from hanging down first)
    private bool Free(nint who, int side) => props.Held(who, side) == null && its.Hands.RpHelped(who, side, true) == null || its.Hands.RpArmOf(who, side) is not { Weight: >= 1 };

    // ---- the ground under its wheels: not looked for every frame, it doesn't change that fast
    private (float Front, float Back, float Under) Floor(Rides.Rider r, Vector3 at, float heading, float size) {
        var way = new Vector3(MathF.Sin(heading), 0, MathF.Cos(heading)); var f = floors.TryGetValue(r, out var had) ? had : new Ground();
        if(++f.Turn >= 3) f.Turn = 0;
        // (a third of it each frame)
        ref var one = ref f.Under; var spot = at; if(f.Turn == 1) { one = ref f.Front; spot += way * r.Shape.Front * size; } else if(f.Turn == 2) { one = ref f.Back; spot += way * r.Shape.Back * size; }
        var found = Walker.GroundAt(spot, at.Y); one = found is { } y && (f.Turn == 0 || MathF.Abs(y - at.Y) < .8f) ? y : f.Turn == 0 ? at.Y - 9 : f.Under;
        if(!f.Known) (f.Under, f.Front, f.Back, f.Known) = (at.Y, at.Y, at.Y, true);
        floors[r] = f; return (f.Front - f.Under, f.Back - f.Under, f.Under);
    }
    private struct Ground { public float Under, Front, Back; public int Turn; public bool Known; }
    private readonly Dictionary<Rides.Rider, Ground> floors = new();
    /// <summary>Nobody's any more: forgotten.</summary>
    internal void Forget() { if(floors.Count > 0 && Games.Around.Rides.Riders.Count == 0) floors.Clear(); }

    /// <summary>Its moving parts: as its rider has it, or stood there on its own.</summary>
    internal Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16];
        foreach(var r in Games.Around.Rides.Riders.Values) if(r.Item == item.P.Id && r.Motion is { } m && r.Pose is { } p) {
            var w = SmoothStep(r.W); RideParts.Set(parts, item.P.Rig, m.Wheels, m.Cranks * w, m.Steer * w, p.Post * w, p.BarsUp * w, m.Flip, 1 - w); return parts;
        }
        RideParts.Set(parts, item.P.Rig, 0, .15f, item.P.Rig.Crank.Length > 0 ? .22f : 0, 0, 0, 0, 1); return parts;
    }
}
