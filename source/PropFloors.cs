using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

// A prop's floor is only drawn: the game has whoever walks into it stood on the ground under that, up to the shins in its boards. So they're drawn that much higher, all of them with what they wear and hold:
// taken up before anything of ours looks at them, and put back where the game has them before that goes on. Everybody works it out by where they stand, with nothing said about it, as in a pool.
/// <summary>Whoever's in a sauna or a tub stands on its floor, up on its bench or its rim; whoever walks over a sun lounger, on that.</summary>
internal sealed class PropFloors(GameParts parts, GameHub games) : Game(parts, games) {
    private sealed class Stood {
        internal Vector3 Up; internal Vector3 Speed;    // (metres, as far as they've got)
        internal Vector3 Was; internal bool Bench; internal bool Seen;
    }
    private const float Firm = 15, Ahead = .10f, Least = .002f;    // (how quick they're up, a big step slower; seconds looked ahead, so a foot isn't in the boards first; metres)
    private readonly Dictionary<nint, Stood> all = ByAddress.Map<Stood>(); private readonly List<(nint Who, nint Model, PoolHide.PoolLow Up)> put = new(); private readonly List<nint> hung = new();
    internal bool Any => all.Count > 0;

    /// <summary>How high what somebody stands on is there, in the prop's own metres. 0: they aren't in it. bench: may they be up on that; was: they are.</summary>
    internal static float High(PropRig rig, int pose, Vector2 at, bool bench, bool was) {
        if(rig.Kind == "sauna") {
            if(rig.Garden is not { Room.Length: 4 } g || MathF.Abs(at.Y) > g.Room[1] + .06f || MathF.Abs(at.X) > g.Room[0] - .12f) return 0;
            return bench && MathF.Abs(at.X) > (was ? .42f : .52f) && MathF.Abs(at.Y) < g.Room[1] ? BenchOf(rig) : g.Room[3] + .018f;
        }
        if(Lounger(rig)) {
            // (flat as far as where its back comes up, then up that)
            var more = was ? .05f : 0; if(!bench || MathF.Abs(at.X) > .34f + more || at.Y < -.98f - more || at.Y > .74f + more) return 0;
            return BenchOf(rig) + MathF.Min(MathF.Max(at.Y - .13f, 0) * MathF.Tan(rig.Garden!.Recline), .48f);
        }
        if(rig.Wet <= 0) return 0;
        var tub = TubShape.Of(rig); var far = at.Length() / tub.Far(MathF.Atan2(at.Y, at.X));
        // (the table in its middle, if that's out)
        if(bench && rig.Rim.Length > 2 && at.Length() < (was ? .33f : .27f) && TubLook.Of(pose).Table) return rig.Rim[2] - .004f;
        // (its floor and its bench as far as its side, then up on its rim)
        if(far > tub.Edge - .02f) return bench && rig.Rim.Length > 2 && far < tub.Outside + (was ? .08f : .03f) ? rig.Rim[2] + .005f : 0;
        return bench && far > tub.Bench + (was ? -.03f : .07f) ? BenchOf(rig) : .105f;
    }
    private static bool Lounger(PropRig rig) => rig is { Kind: "seat", Garden.Recline: > 0 };
    private static float BenchOf(PropRig rig) => rig.Sits.Length > 0 ? rig.Sits[0][2] : 0;

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        foreach(var s in all.Values) s.Seen = false;
        if(config.Enabled && SelfActor() is { } me) { One(me.Address, dt); foreach(var pair in pairs.All) if(pair.Owner is not 0 and var owner) One(owner, dt); }
        if(all.Count > 0) its.Camera.On();
        List<nint>? gone = null; foreach(var (who, s) in all) if(!s.Seen) (gone ??= []).Add(who); if(gone != null) foreach(var who in gone) all.Remove(who);
        // (whoever looks at them looks up there)
        foreach(var who in all.Keys) Games.Around.Seats.Gaze.Up(who, LiftOf(who)); if(gone != null) foreach(var who in gone) Games.Around.Seats.Gaze.Up(who, 0); if(all.Count > 0 || gone != null) Games.Around.Seats.Gaze.Step();
    }

    private void One(nint who, float dt) {
        if(!ObjectAlive(who)) return; var at = ActorAt(who); all.TryGetValue(who, out var s); var goes = s != null && dt > 1e-4f ? (at - s.Was) with { Y = 0 } / dt : Vector3.Zero; if(!(goes.Length() < 12)) goes = Vector3.Zero;
        var bench = false; var high = Mounted(who) || SeatedByGame(who) && !GroundSat(who) || Games.Around.Rests(who) ? 0 : Under(who, at + goes * Ahead, s is { Bench: true }, out bench);
        if(s == null) { if(high <= 0) return; all[who] = s = new(); }
        (s.Was, s.Seen, s.Bench) = (at, true, bench); Ape.Posing.MotionMath.Spring(ref s.Up, ref s.Speed, new(0, high, 0), Firm * MathF.Min(1, MathF.Sqrt(.7f / MathF.Max(MathF.Abs(high - s.Up.Y), .7f))), Math.Clamp(dt, 0, .1f));
        if(high <= 0 && MathF.Abs(s.Up.Y) < Least) s.Seen = false;
    }

    private float Under(nint who, Vector3 at, bool was, out bool up) {
        up = false; var most = 0f;
        foreach(var item in props.All) {
            var p = item.P; if(item.Going || item.Hidden || !p.Placed || !item.Shown || p.Rig.Kind != "sauna" && p.Rig.Wet <= 0 && !Lounger(p.Rig) || p.Rig.Kind == "swim") continue;
            var own = Vector3.Transform(at - p.Grip.At, Quaternion.Inverse(p.Grip.Turn)) / p.Size; if(own.Z * p.Size is < -.6f or > 2 || MathF.Abs(own.X) > 2 || MathF.Abs(own.Y) > 2) continue;
            // (two who do something with each other stay on one floor, whichever side of its bench each of them is on)
            var free = !its.Scene.InCarryPose(who) && !Together(who); var high = High(p.Rig, p.Pose, new(own.X, own.Y), free, was); if(high * p.Size > most) (most, up) = (high * p.Size, free && high >= BenchOf(p.Rig));
        }
        return most;
    }
    private bool Together(nint who) { foreach(var (from, on, _, _) in its.Scene.Dps) if(from == who || on == who) return true; foreach(var k in its.Scene.Kisses) if(k.Kisser == who || k.Target == who) return true; return false; }

    /// <summary>(First of all in the bone update, and in the UI) up there with them, and what hangs on them.</summary>
    internal void Raise() {
        Back(); if(all.Count == 0) return;
        foreach(var (who, s) in all) {
            if(!(s.Up.Y > Least) || !ObjectAlive(who) || WholeBody.RestOf(who) == null) continue;
            WeaponFollow.WeaponsOf(who, hung); hung.Add(DrawOf(who));
            foreach(var model in hung) if(PoolHide.PoolLowered(model, -s.Up.Y) is { } up) put.Add((who, model, up));
            BodyState.Raised[who] = s.Up.Y;
        }
    }
    /// <summary>(Before the game goes on with them) where it has them. One that's been put somewhere since: left alone.</summary>
    internal void Back() {
        if(put.Count == 0) return; nint had = 0; var there = false;
        foreach(var one in put) {
            if(one.Who != had) { (had, there) = (one.Who, ObjectAlive(one.Who)); if(there) { WeaponFollow.WeaponsOf(one.Who, hung); hung.Add(DrawOf(one.Who)); } }
            if(there && one.Model != 0 && hung.Contains(one.Model)) PoolHide.PoolRaised(one.Model, one.Up);
        }
        put.Clear(); BodyState.Raised.Clear();
    }
    /// <summary>How far up somebody is, for the camera that's on them: it goes up and down as they do.</summary>
    internal float LiftOf(nint who) => all.TryGetValue(who, out var s) && s.Up.Y > Least ? s.Up.Y : 0;
    /// <summary>Who's up there now.</summary>
    internal void RaisedTo(HashSet<nint> into) { foreach(var one in put) into.Add(one.Who); }
    internal void Off() { Back(); all.Clear(); }
}
