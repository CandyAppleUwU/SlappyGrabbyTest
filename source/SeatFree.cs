using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Somebody sat who's asked for none of it to be held: whatever the game plays on them goes on just as it is, hips, legs, feet, arms and all, and only where they are is the seat's: the lowest their hips come in it is on that. So does a real emote, asked for or not; one they stand up for (a dance) has their feet on it.</summary>
internal sealed class SeatFree {
    private const float Learns = 8, Settles = .5f;          // (seconds: where its hips are on the whole is learnt over so long, then it stays; the first of them it's still coming over from what was before)
    private const float Turns = 3.2f;                       // (a second, into it and out of it)
    private RaceBone[] plays = [], mid = [], held = [];
    private Vector3 mean, pin, least, most; private float low, age, much, high, up; private int of = -1, other = -1; private float since; private bool knows, said;

    private const float Stood = .88f, Down = .81f, Rises = 2.6f;   // (how high the hips are, of how high when they stand - sat on a chair the game has them at .67 to .78, dancing at .97 -: over that they're up on their feet, under that not any more; a second, up and down)
    private bool stands;

    /// <summary>It goes on, or is on its way out.</summary>
    internal bool Goes => much > 0;
    /// <summary>(Before anything's done to them) as the game has them now. emote: a real one, they may stand up for it.</summary>
    internal void Sees(SitPose sit, RaceBone[] now, int n, nint who, bool free, bool emote, float dt) {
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
        var tall = sit.High(now); high = age <= dt * 1.5f && much <= 0 ? tall : high + (tall - high) * (1 - MathF.Exp(-dt * 4)); stands = emote && high > (stands ? Down : Stood); up = Math.Clamp(up + (stands ? dt : -dt) * Rises, 0, 1);
        pin += (mean with { Y = low } - pin) * (1 - MathF.Exp(-dt * 6)); much = Math.Clamp(much + (free ? dt : -dt) * Turns, 0, 1);
    }
    /// <summary>How far the face is off that spot, as the game has them: radians.</summary>
    internal float Off(SitPose sit, Vector3 at) => plays.Length == 0 ? MathF.PI : sit.Off(plays, at);
    // (once for each that's played: what a report of "it's stuck" needs)
    private void Tells(SitPose sit, nint who, RaceBone[] now) {
        if(!LoggingOn) return; var (all, upper) = HeldLoop.Plays(who); var go = (most - least) * 100;
        Log.Warning($"[seats] nothing held: plays {all}, from the hips up {upper}, kept in {HeldLoop.KeptIn(who)}; the hips {sit.High(now) * 100:0} % up, go {go.X:0} cm across, {go.Y:0} up, {go.Z:0} ahead");
    }
    /// <summary>...onto the seat, over how they'd be held there. own: the bones that go along; feet: where they'd stand.</summary>
    internal void Lays(SitPose sit, int[] parents, bool[] own, RaceBone[] to, Vector3 seat, Vector3 feet, float faces) {
        if(much <= 0 || !knows) return; var w = MathF.Min(1, much * much * (3 - 2 * much)); var tall = up * up * (3 - 2 * up);
        // (up on their feet: the ground they've in it goes where they stand)
        sit.Put(plays, mid, own, pin with { Y = pin.Y + (sit.Flesh - pin.Y) * tall }, Vector3.Lerp(seat, feet, tall), faces);
        if(w >= 1) { Array.Copy(mid, to, parents.Length); return; }
        Array.Copy(to, held, parents.Length); BoneBlend.Between(parents, own, held, mid, to, w);
    }
}
