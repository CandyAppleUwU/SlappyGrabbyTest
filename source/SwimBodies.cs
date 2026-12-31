using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever's in a pool, as they're drawn: swimming, treading water, on their back, sat on its side, on their way over it.</summary>
internal sealed class SwimBodies(GameParts parts, GameHub games, Pools pools, Swimmers swimmers) : Game(parts, games) {
    private readonly WholeBody wholeBody = new(parts.KissBones, parts.Standing);
    private readonly Dictionary<nint, Bones> had = ByAddress.Map<Bones>();
    private sealed class Bones {
        internal RaceBone[] To { get; set; } = []; internal RaceBone[] From { get; set; } = []; internal RaceBone[] Mid { get; set; } = []; internal Vector3 At { get; set; } internal object? For { get; set; }
        internal bool Theirs { get; set; }                  // (as the game swims, not as we have it)
        internal int[]? Joints { get; set; } internal float Level { get; set; } internal bool Levelled { get; set; }
    }
    private const float Turns = .32f;                       // (seconds from one way of being in there to another)
    private readonly SwimLoops loops = swimmers.Loops;

    /// <summary>(The bone update, before the hands)</summary>
    internal void Pose() {
        if(!swimmers.Any) { if(had.Count > 0) Off(); return; }
        foreach(var (who, s) in swimmers.All) if(ObjectAlive(who)) swimmers.Wades(who, s);
        foreach(var (who, s) in swimmers.All) if(s.W > 0 && ObjectAlive(who) && !its.Scene.CarryMoved(who) && !Games.Around.Seats.Sitting.ContainsKey(who) && pools.Of(s.Pool) is { } pool && !FarFromCamera(who, SatWithin)) Swims(who, s, pool);
        loops.Rest();
    }

    private void Swims(nint who, Swimmers.Swimmer s, Pools.Pool pool) {
        if(WholeBody.RestOf(who) is not { } rest || !Root(who, out var rootAt, out var rootTurn, out var scale) || WholeBody.StanceOf(who, rest) is not { Good: true } b) return;
        if(!had.TryGetValue(who, out var kept) || kept.For != rest) had[who] = kept = new() { To = new RaceBone[rest.Rest.Length], From = new RaceBone[rest.Rest.Length], Mid = new RaceBone[rest.Rest.Length], For = rest };
        var size = MathF.Max(scale.Y, .05f); var now = RpClock; var hop = s.Hops(now); var t = Pools.Tide + (who.GetHashCode() & 31) * .7f; var n = rest.Rest.Length; var own = b.Own; var asleep = PassedOut.Is(who);
        float Own(float world) => (world - rootAt.Y) / size;
        var in_ = pool.In(rootAt); var spot = new Vector2(in_.X, in_.Y); var water = Own(pool.Water + BasinShape.Swell(spot, Pools.Tide, pools.Stirred(s.Pool)) * pool.Size); var floor = Own(pool.Out(new(0, 0, pool.Shape.Floor)).Y);
        var does = hop < 1 ? Swimmers.SwimPose.Hop : !s.In ? Swimmers.SwimPose.None : s.Way == SwimWay.Edge ? Swimmers.SwimPose.Edge : s.Way == SwimWay.Float || asleep ? Swimmers.SwimPose.Float : s.Speed > .45f * size && !(s.Way == SwimWay.Stand && s.Tall) ? Swimmers.SwimPose.Swim : s.Tall ? Swimmers.SwimPose.None : Swimmers.SwimPose.Tread;
        // (stood in it, one foot after the other, is the game's own; a moment's stop between two strokes isn't)
        if(does == Swimmers.SwimPose.None && s.Shown == Swimmers.SwimPose.Swim && s.Speed > .20f * size) does = Swimmers.SwimPose.Swim;
        // (on their way in: asked for already, it may have to be loaded)
        var next = does != Swimmers.SwimPose.Hop ? does : s.In && hop > .4f ? s.Tall ? Swimmers.SwimPose.Swim : Swimmers.SwimPose.Tread : Swimmers.SwimPose.None;
        var sat = does == Swimmers.SwimPose.Edge && swimmers.Side.Sits(who); var theirs_ = loops.Holds(who, asleep ? (ushort)0 : loops.For(next, Vector3.Transform(s.Going, Quaternion.Inverse(rootTurn)), size)) && does == next || sat;
        if(does != s.Shown || theirs_ != kept.Theirs) { (kept.To, kept.From) = (kept.From, kept.To); (s.Shown, s.Since, kept.Theirs) = (does, 0, theirs_); }
        if(!theirs_) kept.Levelled = false;
        var to = kept.To; var off = Vector3.Zero; var turn = Quaternion.Identity;
        switch(does) {
            case Swimmers.SwimPose.Swim or Swimmers.SwimPose.Tread or Swimmers.SwimPose.Float when theirs_ && Lent(who, does, rest, kept, water, b) is { } theirs: own = theirs; break;
            case Swimmers.SwimPose.Swim: WaterPoses.Swims(b, water, s.Phase); break;
            case Swimmers.SwimPose.Tread: WaterPoses.Treads(b, water, t); break;
            case Swimmers.SwimPose.Float: WaterPoses.Floats(b, water, t); break;
            case Swimmers.SwimPose.Edge: {
                var side = pool.Shape.Side(spot); var at = pool.Out(new(side.At, pool.Shape.Rim + .004f)); var way = pool.Way(side.In); var back = Quaternion.Inverse(rootTurn);
                if(sat && swimmers.Side.Lays(who, wholeBody, rest, to, Vector3.Transform(at - rootAt, back) / size, Vector3.Transform(way, back), floor) is { } seated) { own = seated; break; }
                WaterPoses.Edge(b, 0, Own(pool.Out(new(0, 0, pool.Shape.Floor)).Y) - Own(at.Y), t);
                turn = Quaternion.Normalize(Quaternion.Inverse(rootTurn) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z))); off = Vector3.Transform(at - rootAt, Quaternion.Inverse(rootTurn)) / size; break;
            }
            case Swimmers.SwimPose.Hop: {
                // over its side: from where they left the ground to where the game has them by now, high enough to clear it
                var k = Math.Clamp(hop, 0, 1); var rim = Own(pool.Out(new(0, 0, pool.Shape.Rim)).Y); var off_ = Vector3.Transform(s.From - rootAt, Quaternion.Inverse(rootTurn)) / size; var into = s.In; var last = into ? MathF.Max(water - b.Shoulders - b.HipsHigh, floor) : 0; var first = into ? off_.Y : MathF.Max(water - b.Shoulders - b.HipsHigh, floor);
                if(s.Hop is SwimDoes.Climb or SwimDoes.Splash) {
                    // (a hand either side on top of it, legs tucked and through between them)
                    var ground = pool.In(s.From); var side = pool.Shape.Side(new(ground.X, ground.Y)); var under = Quaternion.Inverse(rootTurn); var top = Vector3.Transform(pool.Out(new(side.At, pool.Shape.Rim + .01f)) - rootAt, under) / size; var way = Vector3.Transform(pool.Way(side.In), under); if(!into) way = -way;
                    off = (off_ with { Y = 0 }) * (1 - SmoothStep(k)); WaterPoses.Vaults(b, first, last, top - off, new(way.X, 0, way.Z), k); break;
                }
                var high = (rim + (s.Hop == SwimDoes.Bomb ? .06f : -.16f) - first * .6f - last * .4f) / .93f; var up = first + (last - first) * k + 4 * high * k * (1 - k);
                if(s.Hop == SwimDoes.Dive) { up = MathF.Max(up, water - b.HipsHigh - .10f) - .05f * k; WaterPoses.Dives(b, up, k); } else WaterPoses.Bombs(b, up, k);
                // (up first, then over)
                off = (off_ with { Y = 0 }) * (1 - SmoothStep(Math.Clamp((k - .14f) / .78f, 0, 1))); break;
            }
        }
        // (nobody's head or hands go through its side: however near it the game has them, all of them's in it)
        if(does == Swimmers.SwimPose.Swim) off = Clear(1.02f * b.ArmLong / .46f, .92f * b.LegLong / .812f, .34f); else if(does == Swimmers.SwimPose.Float) off = Clear(1.0f * b.LegLong / .812f, .80f * b.Shoulders / .399f, .72f * b.ArmLong / .46f); else if(does == Swimmers.SwimPose.Tread) off = Clear(.45f, .20f, .55f * b.ArmLong / .46f);
        if(does == Swimmers.SwimPose.None) { if(s.Since >= Turns || kept.From.Length == 0) return; own = b.Own; }
        else { if(own == b.Own) b.To(to); if(turn != Quaternion.Identity || off != Vector3.Zero) for(var i = 0; i < n; i++) to[i] = new(off + Vector3.Transform(to[i].At, turn), Quaternion.Normalize(turn * to[i].Turn)); }
        // from what they did before into what they do now
        var over = SmoothStep(Math.Clamp(s.Since / Turns, 0, 1)); var w = SmoothStep(s.W);
        if(does == Swimmers.SwimPose.None) { to = kept.From; w *= 1 - over; }
        else if(over < 1 && s.Since < Turns && kept.From[0].Turn != default) { BoneBlend.Between(rest.Parents, own, kept.From, to, kept.Mid, over); to = kept.Mid; }
        if(w > .002f && wholeBody.Put(who, rest, to, own, w) is { } touched) { its.Crouching.NotePosed(who, touched); if(does == Swimmers.SwimPose.Edge && sat) swimmers.Side.Eyes(who, rest, to, w * over); }

        Vector3 Clear(float ahead, float behind, float beside) {
            var by = Vector3.Zero; var back = Quaternion.Inverse(rootTurn); ReadOnlySpan<Vector2> ends = [new(0, ahead), new(0, -behind), new(beside, 0), new(-beside, 0)];
            for(var i = 0; i < 3; i++) foreach(var end in ends) {
                var at = pool.In(rootAt + Vector3.Transform(new Vector3(end.X, 0, end.Y) + by, rootTurn) * size); var spot_ = new Vector2(at.X, at.Y); var over_ = pool.Shape.Off(spot_) * pool.Size + .05f; if(over_ > 0) by -= Vector3.Transform(pool.Way(pool.Shape.Out(spot_)), back) with { Y = 0 } * (over_ / size);
            }
            return by;
        }
    }

    // ---- the game's own swimming, on their bones as it has them: only put where the water is
    /// <summary>Null: it doesn't play that on them yet, or they're stood up as ever.</summary>
    private bool[]? Lent(nint who, Swimmers.SwimPose does, RestBones rest, Bones kept, float water, WholeStance b) {
        var to = kept.To; if(WholeBody.SitOf(who, rest) is not { Good: true } sit || !wholeBody.Reads(who, rest, to)) return null;
        var joints = kept.Joints ??= [Array.IndexOf(rest.Names, "j_kosi"), Array.IndexOf(rest.Names, "j_sebo_c"), Array.IndexOf(rest.Names, "j_kao"), Array.IndexOf(rest.Names, "j_ude_a_l"), Array.IndexOf(rest.Names, "j_ude_a_r")]; foreach(var joint in joints) if(joint < 0) return null;
        var (hips, chest, head) = (to[joints[0]].At, to[joints[1]].At, to[joints[2]].At); var along = chest - hips; if(along.LengthSquared() < 1e-4f || does == Swimmers.SwimPose.Float && Vector3.Normalize(along).Y > .55f) return null;   // (upright: that's no floating)
        // where the water is on them: at their shoulders, as the game has it for who's in its own; under their chin while they swim; on their back half of them's under it
        var at = does switch { Swimmers.SwimPose.Float => (chest.Y + hips.Y) / 2 + .045f * b.HipsHigh, Swimmers.SwimPose.Tread => (to[joints[3]].At.Y + to[joints[4]].At.Y) / 2 + .02f * b.HipsHigh, _ => head.Y - .045f * b.HipsHigh };
        // (evened out over a stroke: what goes up and down with that is theirs)
        kept.Level = kept.Levelled ? kept.Level + (at - kept.Level) * (1 - MathF.Exp(-Math.Clamp(lastDt, 0, .1f) * 1.4f)) : at; kept.Levelled = true;
        var by = new Vector3(0, water - kept.Level, 0); for(var i = 0; i < rest.Rest.Length; i++) to[i] = new(to[i].At + by, to[i].Turn);
        return sit.Own;
    }
    internal void Off() { loops.Off(); had.Clear(); }
}
