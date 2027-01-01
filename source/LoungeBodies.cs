using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever lies on a lounger or a mattress, or hangs in a ring, as they're drawn: put on it all of them, wherever it is.</summary>
internal sealed class LoungeBodies(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly WholeBody wholeBody = new(parts.KissBones, parts.Standing);
    private RaceBone[] to = [], now = [], edge = [], mid = [];
    // (somebody's own axes on a thing's: their left is its x, up is up, ahead is -y)
    private static readonly Quaternion Onto = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);

    /// <summary>(The bone update, before the hands)</summary>
    internal bool Lies(nint who, Seats.Sitter s, RpItem item) {
        if(WholeBody.RestOf(who) is not { } rest || !Root(who, out var rootAt, out var rootTurn, out var scale) || WholeBody.StanceOf(who, rest) is not { Good: true } b) return false;
        var p = item.P; var g = p.Rig.Garden!; var size = MathF.Max(scale.Y, .05f); var n = rest.Rest.Length; if(to.Length < n) (to, now, edge, mid) = (new RaceBone[n + 32], new RaceBone[n + 32], new RaceBone[n + 32], new RaceBone[n + 32]);
        // (a ring's as big as whoever's in it asks for: a small one would fall through)
        if(g.Carries == "ring" && Games.Around.Seats.At(s.Key, s.Seat) == who) p.Size += (Ringed(s.Made ??= p.Size, Math.Clamp(size * b.LegLong / .81f, .45f, 1.7f)) - p.Size) * (1 - MathF.Exp(-Math.Clamp(lastDt, 0, .1f) * 5));
        var on = s.Seat == 1 && g.On2.Length > 0 ? g.On2 : g.On; var k = p.Size / size; var life = new LieLife(Pools.Tide, (int)(who >> 4)); var way = Way(who); var asleep = PassedOut.Is(who); if(asleep) way = 0;
        float x = 0, y = 0, high;
        if(g.Recline > 0) { var at = p.Rig.Sits[0]; (x, y) = (at[0], at[1]); high = at[2] * k; WaterPoses.Lounges(b, new(high, g.Recline, 0, way, 0), life); }
        else if(on.Length < 3) return false;
        else {
            (x, y) = (on[0], on[1]); float At(int i) => on.Length > i ? on[i] : 0; high = on[2] * k;
            if(g.Carries == "ring") WaterPoses.Ring(b, 0, on[2] * k, At(3) * k, At(4) * k, At(5) * k, way, life);
            else if(g.Carries == "back") WaterPoses.Lounges(b, new(on[2] * k, At(3), 0, way, At(4) * k), life);
            else WaterPoses.Lounges(b, new(on[2] * k, 0, At(4) * k, way, 0), life);
        }
        b.To(to);
        // from there into their own room: moved as they've moved themselves, on the thing as it lies now
        var by = s.By; var turn = Quaternion.Normalize(p.Grip.Turn * Onto * Quaternion.CreateFromAxisAngle(Vector3.UnitY, by.Turn)); var from = p.Grip.At + Vector3.Transform(new Vector3(x, y, 0) * p.Size, p.Grip.Turn) + Vector3.Transform(new Vector3(by.Left, by.Up, by.Ahead), turn);
        var back = Quaternion.Inverse(rootTurn); var spin = Quaternion.Normalize(back * turn); var off = Vector3.Transform(from - rootAt, back) / size;
        void Own(RaceBone[] all) { for(var i = 0; i < n; i++) all[i] = new(off + Vector3.Transform(all[i].At, spin), Quaternion.Normalize(spin * all[i].Turn)); }
        Own(to);
        // (on their way down or up: over its edge. Straight there they'd fall over like a board, through it)
        if(s.W < 1 && wholeBody.Reads(who, rest, now)) {
            var (sat, lies) = WaterPoses.Downs(s.W); var place = LoungeSpots.Edge(p.Rig, s.Seat, Vector3.Transform(rootAt - p.Grip.At, Quaternion.Inverse(p.Grip.Turn)) / p.Size); var floor = Vector3.Transform(rootAt - from, Quaternion.Inverse(turn)).Y / size;
            WaterPoses.OnEdge(b, new Vector3((place.At.X - x) * k, high, -(place.At.Y - y) * k), place.Turned, floor); b.To(edge); Own(edge);
            BoneBlend.Between(rest.Parents, b.Own, now, edge, mid, sat); BoneBlend.Between(rest.Parents, b.Own, mid, to, edge, lies); Array.Copy(edge, to, n);
        }
        if(WholeBody.SitOf(who, rest) is { Good: true } sit) {
            // (an emote: up for it, on the thing as it floats. Lying down isn't one. Or lying, with their arms: one the game has for the hips up)
            var dt = Math.Clamp(lastDt, 0, .1f); var does = s.Stands && !asleep; var waves = !asleep && (s.Over != null || s.Run != null && !does);
            Vector3? sees = asleep || s.Looks is not { } look ? null : Vector3.Transform(look - rootAt, back) / size;
            if((does || waves || s.Moves.Waving || s.Moves.Free.Goes || sees != null || s.Moves.Glancing) && wholeBody.Reads(who, rest, now)) {
                s.Moves.Waves(sit, now, to, waves, dt);
                var aims = does ? null : s.Moves.Glances(sit, now, to, sees, dt);
                if(does || s.Moves.Free.Goes) { var on_ = off + Vector3.Transform(new Vector3(0, high, 0), spin); var ahead = Vector3.Transform(Vector3.UnitZ, spin); s.Moves.Free.Sees(sit, now, n, who, does, does, dt); s.Moves.Free.Lays(sit, rest.Parents, b.Own, to, on_, on_, MathF.Atan2(ahead.X, ahead.Z)); if(does) aims = s.Moves.Aims(sit, s.Moves.Free.Plays, to, sees); }
                Games.Around.Seats.Gaze.Aims(who, rootTurn, sees == null ? null : aims);
            }
        }
        s.Slide.Ends(); if(wholeBody.Put(who, rest, to, b.Own, 1) is not { } touched) return false;
        its.Crouching.NotePosed(who, touched); return true;
    }
    /// <summary>One that's been made bigger stays so, up to twice what whoever's in it needs.</summary>
    internal static float Ringed(float made, float fits) => made > 1.01f ? Math.Clamp(made, fits, fits * 2) : fits;
    /// <summary>Which way they've picked to lie: the same choice as for how they sit.</summary>
    private int Way(nint who) { if(SelfActor()?.Address == who) return config.RpSitPose; foreach(var pair in pairs.All) if(pair.Owner == who) return pair.Games.Around.SitPose; return 0; }
}
