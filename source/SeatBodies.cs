using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever's sat on a chair, in a tub, as they're drawn: on their place on it.</summary>
internal sealed class SeatBodies(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly WholeBody wholeBody = new(parts.KissBones, parts.Standing);
    private readonly LoungeBodies lounges = new(parts, games);
    private RaceBone[] now = [], to = [], bare = [];

    /// <summary>(The bone update, before the hands)</summary>
    internal void Pose() {
        var all = Games.Around.Seats.Sitting; if(all.Count == 0) return;
        // (whoever's on a lap after whoever has them there)
        foreach(var laps in (ReadOnlySpan<bool>)[false, true])
            foreach(var (who, s) in all) if(s.Way == SeatWay.Lap == laps && s.W > 0 && ObjectAlive(who) && !its.Scene.CarryMoved(who) && !FarFromCamera(who, SatWithin) && props.Find(s.Item, out var item)) s.Shown = item.P.Rig.Garden is { Lounges: true } ? lounges.Lies(who, s, item) : Sits(who, s, item);
    }

    /// <summary>Where they're on their way to on it.</summary>
    private SeatPlace Goes(Seats.Sitter s, Prop p, SitPose sit, float k) {
        var seats = Games.Around.Seats;
        if(s.Way == SeatWay.Lap && seats.At(s.Key, s.Seat) is not 0 and var host && seats.Sitting.TryGetValue(host, out var under) && under.Place is { } on && WholeBody.RestOf(host) is { } rest && WholeBody.SitOf(host, rest) is { Good: true } lap && Root(host, out _, out _, out var size)) {
            var big = MathF.Max(size.Y, .05f) / p.Size; return SeatSpots.OnLap(on, lap.Thigh * big, big, s.By, p.Size);
        }
        return SeatSpots.Of(p.Rig, Seats.Places(p), s.Seat, s.Way == SeatWay.Lap ? SeatWay.In : s.Way, sit, k, s.By, p.Size);
    }

    private bool Sits(nint who, Seats.Sitter s, RpItem item) {
        if(WholeBody.RestOf(who) is not { } rest || !Root(who, out var rootAt, out var rootTurn, out var rootScale)) return false;
        if(WholeBody.SitOf(who, rest) is not { Good: true } sit) return false;
        var n = rest.Rest.Length; if(now.Length < n) (now, to, bare) = (new RaceBone[n + 32], new RaceBone[n + 32], new RaceBone[n + 32]);
        if(!wholeBody.Reads(who, rest, now)) return false;
        var p = item.P; var size = MathF.Max(rootScale.Y, .05f); var tub = p.Rig.Wet > 0; var dt = Math.Clamp(lastDt, 0, .1f);
        // (asleep in it: nothing's done, nobody's looked at)
        var asleep = PassedOut.Is(who); var loose = s.Loose && !asleep; s.Moves.Free.Sees(sit, now, n, who, loose, s.Stands, dt); var emotes = s.Moves.Take(sit, now, n, s.Emotes && !asleep, dt);

        // the seat, as their own skeleton measures
        var toModel = Quaternion.Inverse(rootTurn);
        Vector3 In(Vector3 world) => Vector3.Transform(world - rootAt, toModel) / size;
        Vector3 On(Vector3 spot) => p.Grip.At + Vector3.Transform(spot * p.Size, p.Grip.Turn);
        Vector3 Way(Vector3 way) => Vector3.Transform(Vector3.Transform(way, p.Grip.Turn), toModel);
        Vector3 Seat(Vector3 own) => Vector3.Transform(rootAt + Vector3.Transform(own * size, rootTurn) - p.Grip.At, Quaternion.Inverse(p.Grip.Turn)) / p.Size;
        var goes = Goes(s, p, sit, size / p.Size); var had = s.Place; var at = s.Slide.To(goes, dt);
        if(had is { } from && s.W >= 1) its.Along.Goes(who, On(from.Spot), On(at.Spot), Round(from, at));
        var faces = Way(at.Ahead); var floor = In(On(new(at.Spot.X, at.Spot.Y, at.Floor))).Y;
        if(!tub) floor += BodyState.Lift(who) / size;   // (high shoes: their foot is that much further up. In the water nobody's asked for theirs)
        s.Grounds = Math.Clamp(s.Grounds + (s.Ground ? 1 : -1) * dt / .35f, 0, 1); var yaw = MathF.Atan2(faces.X, faces.Z);
        if(s.Grounds < 1) sit.Lay(now, to, In(On(at.Spot)), yaw, floor, null, null);
        if(s.Grounds >= 1) sit.Grounds(now, to, In(On(at.Spot)), yaw);
        else if(s.Grounds > 0) { sit.Grounds(now, bare, In(On(at.Spot)), yaw); var w = SmoothStep(s.Grounds); for(var i = 0; i < n; i++) to[i] = new(Vector3.Lerp(to[i].At, bare[i].At, w), RaceSeat.Mid(to[i].Turn, bare[i].Turn, w)); }
        if(tub && s.Way == SeatWay.In) { var mid = (Seat(sit.Shoulder(to, 0)) + Seat(sit.Shoulder(to, 1))) / 2; sit.LeansBack(to, MathF.Atan2(faces.X, faces.Z), SeatSpots.Leans(new Vector2(mid.X, mid.Y).Length(), size / p.Size, sit.Torso * size / p.Size, TubShape.Of(p.Rig) is var tubs ? tubs.Edge * tubs.Far(MathF.Atan2(mid.Y, mid.X)) : 0) * (1 - s.Moves.Emotes)); }
        if(!tub && Games.Around.Saunas.Stoops(who) is > 0 and var stoop) sit.LeansBack(to, MathF.Atan2(faces.X, faces.Z), -stoop);

        // their arms on it, unless they've something else to do
        s.ArmsOn = Math.Clamp(s.ArmsOn + (s.Laid && s.Way != SeatWay.Lap && !emotes && !loose && s.Slumped <= 0 ? 1 : -1) * dt / .4f, 0, 1);
        if(s.ArmsOn > 0) {
            for(var side = 0; side < 2; side++) {
                // (out of its reach, sunk down into the water: off it from where it was, not all at once - and back on it)
                ref var arm = ref s.Rests[side]; var hand = Free(who, side) ? Hand(side) : null; if(hand is { } there) arm.Last = there; else if(!Free(who, side)) arm.On = 0;
                arm.On = Math.Clamp(arm.On + (hand != null ? 1 : -1) * dt / .4f, 0, 1); if(arm.On <= 0) continue;
                var w = SmoothStep(s.ArmsOn) * SmoothStep(arm.On); if(w < 1) Array.Copy(to, bare, n); sit.Arm(to, side, arm.Last);
                if(w < 1) for(var i = 0; i < n; i++) to[i] = new(Vector3.Lerp(bare[i].At, to[i].At, w), RaceSeat.Mid(bare[i].Turn, to[i].Turn, w));
            }
        }
        // out cold: over their knees, slowly at first, the arms hanging
        s.Slumped = Math.Clamp(s.Slumped + (asleep && Games.Around.Seats.Asleep(who) == OutSeat.Slumps ? 1 / 1.5f : -1 / .9f) * dt, 0, 1);
        if(s.Slumped > 0) {
            var w = SmoothStep(s.Slumped); sit.Slumps(to, yaw, .95f * w, ((who >> 4 & 1) == 0 ? .22f : -.22f) * w);
            for(var side = 0; side < 2; side++) if(Free(who, side)) { Array.Copy(to, bare, n); sit.Arm(to, side, sit.Hangs(to, side, yaw, floor)); for(var i = 0; i < n; i++) to[i] = new(Vector3.Lerp(bare[i].At, to[i].At, w), RaceSeat.Mid(bare[i].Turn, to[i].Turn, w)); }
        }
        s.Moves.Free.Lays(sit, rest.Parents, sit.Own, to, In(On(at.Spot)), In(On(Stands(p, at, s, size / p.Size))), MathF.Atan2(faces.X, faces.Z));
        Games.Around.Seats.Gaze.Aims(who, rootTurn, s.Moves.Aims(sit, loose ? s.Moves.Free.Plays : now, to, asleep || s.Looks is not { } look ? null : In(look)));
        if(wholeBody.Put(who, rest, to, sit.Own, SmoothStep(s.W)) is not { } touched) return false;
        its.Crouching.NotePosed(who, touched); return true;

        SitHand? Hand(int side) {
            var way = side == 0 ? 1f : -1; var k = size / p.Size; var left = new Vector3(-at.Ahead.Y, at.Ahead.X, 0) * way;
            if(!tub) { if(p.Rig.HandsOn.Length < 3) return null; var r = p.Rig.HandsOn; return new(In(On(new(way * r[0], r[1], r[2]))), Way(new(way * .06f, -1, -.05f)), Way(Vector3.UnitZ)); }
            if(p.Rig.Rim.Length < 3 || p.Rig.HandsOn.Length < 1) return null;
            // (sat on it: a hand beside them, over its edge)
            if(s.Way == SeatWay.Rim) return new(In(On(at.Spot + left * (.25f * k) + at.Ahead * (.02f * k))), Way(Vector3.Normalize(at.Ahead + left * .35f - Vector3.UnitZ * .25f)), Way(Vector3.UnitZ));
            // (along the rim to that side: as far as it's theirs, if somebody sits there.)
            var round = MathF.Atan2(at.Spot.Y, at.Spot.X);
            if(SeatSpots.AlongRim(p.Rig, round, way, Seat(sit.Shoulder(to, side)), sit.UpperArm * k, sit.LowerArm * k, sit.Palm * k, k, Next(round, way) / 2, ref s.Rests[side].Rim, dt) is not { } laid) return null;
            return new(In(On(laid.Palm)), Way(laid.Fingers), Way(Vector3.UnitZ), true, In(On(laid.Elbow)));
        }
        // (how far round it is to whoever's next on that side, from where they sit by now. On the same place as they are: that one's beside them, not next)
        float Next(float round, float way) {
            var near = MathF.Tau; foreach(var (_, other) in Games.Around.Seats.Sitting) if(other != s && other.Key == s.Key && other.Seat != s.Seat && other.Way != SeatWay.Lap && (other.Wants || other.W > .3f) && other.Place is { } there && MathF.IEEERemainder((round - MathF.Atan2(there.Spot.Y, there.Spot.X)) * way, MathF.Tau) is > .1f and var by && by < near) near = by;
            return near;
        }
    }
    /// <summary>How far they've turned, the seat's up being the world's.</summary>
    private static Quaternion Round(in SeatPlace from, in SeatPlace to) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.IEEERemainder(to.Looks - from.Looks, MathF.Tau));
    /// <summary>Where they dance: on top of it; in a tub or under a roof before their place, on its floor.</summary>
    private static Vector3 Stands(Prop p, in SeatPlace at, Seats.Sitter s, float k) => !SeatLaps.On(p) ? at.Spot : (at.Spot + at.Ahead * ((s.Way == SeatWay.Rim ? .80f : .45f) * k)) with { Z = p.Rig.Deep + s.By.Up / p.Size };
    // (something taken up: the arm goes from where it is, not from hanging down first)
    private bool Free(nint who, int side) => Free(props, its.Hands, who, side);
    internal static bool Free(Props props, PropHands hands, nint who, int side) => props.Held(who, side) == null && hands.RpHelped(who, side, true) == null || hands.RpArmOf(who, side) is not { Weight: >= 1 };
}
