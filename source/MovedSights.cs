using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Whoever's drawn somewhere else than they stand - on a seat, a float, a lap, a ride, in somebody's arms - is in the picture whenever that place is. The game looks for them where they stand, and left them out as soon as the camera looked
/// away from there: whoever sat, and whoever they were looking at.</summary>
internal sealed class MovedSights(KissBones bones, Scene scene) {
    private const float Around = .45f, Yours = .6f, Furthest = 12;   // (metres: hair, ears, what's in the hands; past the camera; as far as your own goes at most)
    private readonly HashSet<nint> moved = ByAddress.Set(); private readonly List<(nint Who, nint Model, Vector4 Put, Vector4 Was)> put = new(); private readonly List<nint> hung = new();

    /// <summary>(The bone update, last of all) looked for where they are.</summary>
    internal void Round(PropFloors floors) {
        put.Clear(); moved.Clear(); bones.PosedTo(moved); scene.AddCarriedTo(moved); floors.RaisedTo(moved); if(moved.Count == 0) return; var you = SelfActor()?.Address ?? 0;
        foreach(var who in moved) {
            if(!ObjectAlive(who) || DrawOf(who) == 0) continue; var (at, reach) = Reach(who); if(reach <= 0) continue;
            // (your own past the camera: never out of the picture, never taken for hidden behind something)
            if(who == you && CameraPosition(out var eye)) reach = Math.Clamp(Vector3.Distance(eye, at) + Yours, reach, Furthest);
            WeaponFollow.WeaponsOf(who, hung); hung.Add(DrawOf(who)); foreach(var model in hung) if(Sights.SightRound(model, at, reach, out var was)) put.Add((who, model, new(at, reach), was));
        }
    }
    /// <summary>(Before anything looks at them again) as the game had it.</summary>
    internal void Back() {
        if(put.Count == 0) return; nint had = 0; var there = false;
        for(var i = put.Count - 1; i >= 0; i--) {
            var (who, model, round, was) = put[i]; if(who != had) { (had, there) = (who, ObjectAlive(who)); if(there) { WeaponFollow.WeaponsOf(who, hung); hung.Add(DrawOf(who)); } }
            if(there && model != 0 && hung.Contains(model)) Sights.SightBack(model, round, was);
        }
        put.Clear();
    }

    /// <summary>Where all of somebody's bones are, and how far they reach from there (the world's).</summary>
    internal static unsafe (Vector3 At, float Reach) Reach(nint who) {
        var pose = Pose(who, out _); if(pose == null || !Root(who, out var root, out var turn, out var scale)) return default;
        Vector3 low = new(float.MaxValue), high = new(float.MinValue);
        for(var i = 0; i < pose->ModelPose.Length; i++) { var t = pose->ModelPose.Data[i].Translation; var at = new Vector3(t.X, t.Y, t.Z); if(!float.IsFinite(at.LengthSquared()) || at.LengthSquared() > 400) continue; (low, high) = (Vector3.Min(low, at), Vector3.Max(high, at)); }
        return low.X > high.X ? default : (root + Vector3.Transform((low + high) / 2 * scale, turn), ((high - low) * scale).Length() / 2 + Around);
    }
}
