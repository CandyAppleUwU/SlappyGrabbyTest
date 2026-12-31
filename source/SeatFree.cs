using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Somebody sat who's asked for none of it to be held: whatever the game plays on them goes on as it is, hips, legs, arms and all, and only where they are is the seat's. (An animation that stands them up for it is the exception: that's laid over the way they sit, SitPose.Loose)</summary>
internal sealed class SeatFree {
    private const float Learns = 8, Settles = .5f;          // (seconds: where its hips are on the whole is learnt over so long, then it stays; the first of them it's still coming over from what was before)
    private const float Stood = .74f, Turns = 3.2f;         // (hips higher than that: on their feet; a second, into it and out of it)
    private RaceBone[] plays = [], mid = [], held = [];
    private Vector3 mean, pin; private float low, age; private int of = -1; private bool knows;
    /// <summary>How much of it's the animation alone, 0 to 1.</summary>
    internal float Much { get; private set; }
    /// <summary>It stands them up.</summary>
    internal bool Stands { get; private set; }

    /// <summary>(Before anything's done to them) as the game has them now. which: what it plays.</summary>
    internal void Sees(SitPose sit, RaceBone[] now, int n, int which, bool free, float dt) {
        if(plays.Length < n) (plays, mid, held, knows, Much) = (new RaceBone[n + 16], new RaceBone[n + 16], new RaceBone[n + 16], false, 0);
        if(!free && Much <= 0) { knows = false; return; }
        Array.Copy(now, plays, n); var hips = sit.Hips(now); var high = sit.High(now); Stands = high > Stood + (Stands ? -.05f : .02f);
        if(!knows || which != of) { if(!knows) pin = hips; (mean, low, age, of, knows) = (hips, hips.Y, 0, which, true); }
        // (the middle of where they go to and fro; how low they come: that's on the seat)
        age += dt; if(age < Settles) (mean, low) = (hips, hips.Y); else if(age < Learns) { mean += (hips - mean) * MathF.Min(1, dt / (age - Settles + dt)); low = MathF.Min(low, hips.Y); }
        pin += (mean with { Y = low } - pin) * (1 - MathF.Exp(-dt * 6));
        Much = Math.Clamp(Much + (free && !Stands ? dt : -dt) * Turns, 0, 1);
    }
    /// <summary>...onto the seat, over how they'd be held there.</summary>
    internal void Lays(SitPose sit, int[] parents, RaceBone[] to, Vector3 seat, float faces) {
        if(Much <= 0 || !knows) return; var w = MathF.Min(1, Much * Much * (3 - 2 * Much)); sit.Put(plays, mid, pin, seat, faces);
        if(w >= 1) { Array.Copy(mid, to, parents.Length); return; }
        Array.Copy(to, held, parents.Length); BoneBlend.Between(parents, sit.Own, held, mid, to, w);
    }
}
