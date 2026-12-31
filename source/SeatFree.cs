using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Somebody sat who's asked for none of it to be held: whatever the game plays on them goes on just as it is, hips, legs, feet, arms and all, and only where they are is the seat's: the lowest their hips come in it is on that.</summary>
internal sealed class SeatFree {
    private const float Learns = 8, Settles = .5f;          // (seconds: where its hips are on the whole is learnt over so long, then it stays; the first of them it's still coming over from what was before)
    private const float Turns = 3.2f;                       // (a second, into it and out of it)
    private RaceBone[] plays = [], mid = [], held = [];
    private Vector3 mean, pin, least, most; private float low, age, much; private int of = -1, other = -1; private float since; private bool knows, said;

    /// <summary>(Before anything's done to them) as the game has them now.</summary>
    internal void Sees(SitPose sit, RaceBone[] now, int n, nint who, bool free, float dt) {
        if(plays.Length < n) (plays, mid, held, knows, much) = (new RaceBone[n + 16], new RaceBone[n + 16], new RaceBone[n + 16], false, 0);
        if(!free && much <= 0) { knows = false; return; }
        Array.Copy(now, plays, n); var hips = sit.Hips(now); int which = HeldLoop.Plays(who).All;
        // (another one: only once it's stayed that for a moment. One that flickers to and fro had the hips learnt anew each time, and pulled to the seat)
        if(which != other) (other, since) = (which, 0); else since += dt;
        if(!knows || which != of && since > .2f) { if(!knows) pin = hips; (mean, low, age, of, knows, said) = (hips, hips.Y, 0, which, true, false); (least, most) = (hips, hips); }
        // (the middle of where they go to and fro; how low they come: that's on the seat)
        age += dt; if(age < Settles) { (mean, low) = (hips, hips.Y); (least, most) = (hips, hips); } else {
            if(age < Learns) { mean += (hips - mean) * MathF.Min(1, dt / (age - Settles + dt)); low = MathF.Min(low, hips.Y); }
            (least, most) = (Vector3.Min(least, hips), Vector3.Max(most, hips)); if(!said && age > 4) { said = true; Tells(sit, who, now); }
        }
        pin += (mean with { Y = low } - pin) * (1 - MathF.Exp(-dt * 6)); much = Math.Clamp(much + (free ? dt : -dt) * Turns, 0, 1);
    }
    // (once for each that's played: what a report of "it's stuck" needs)
    private void Tells(SitPose sit, nint who, RaceBone[] now) {
        if(!LoggingOn) return; var (all, upper) = HeldLoop.Plays(who); var go = (most - least) * 100;
        Log.Warning($"[seats] nothing held: plays {all}, from the hips up {upper}, kept in {HeldLoop.KeptIn(who)}; the hips {sit.High(now) * 100:0} % up, go {go.X:0} cm across, {go.Y:0} up, {go.Z:0} ahead");
    }
    /// <summary>...onto the seat, over how they'd be held there.</summary>
    internal void Lays(SitPose sit, int[] parents, RaceBone[] to, Vector3 seat, float faces) {
        if(much <= 0 || !knows) return; var w = MathF.Min(1, much * much * (3 - 2 * much)); sit.Put(plays, mid, pin, seat, faces);
        if(w >= 1) { Array.Copy(mid, to, parents.Length); return; }
        Array.Copy(to, held, parents.Length); BoneBlend.Between(parents, sit.Own, held, mid, to, w);
    }
}
