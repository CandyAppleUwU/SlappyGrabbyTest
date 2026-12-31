using System;
using System.Numerics;
using Ape.Posing;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What goes on with somebody who sits or rides, from frame to frame: an emote over the way they sit, from the hips up or with all of them, their eyes on whoever they've picked.</summary>
internal sealed class SeatMotion {
    private const float Turns = 5f;                      // (a second: into an emote, out of it)
    private const float Rises = 2.2f;                    // (a second: up on their feet for one, down again)
    private RaceBone[] kept = [], last = [], whole = [];
    private bool knows;
    private GazeHistory gaze;

    /// <summary>How much of an emote there is, 0 to 1.</summary>
    internal float Emotes { get; private set; }
    /// <summary>How far they're up on their feet for it, 0 to 1.</summary>
    internal float Stands { get; private set; }

    /// <summary>now: as the game has them. An emote it plays stands them up for it: their legs and hips stay as they last sat, what's over them does the emote.</summary>
    /// <param name="free">Their legs do it too.</param>
    /// <returns>Whether they do. (Not if they've never been seen to sit: then it isn't over anything)</returns>
    internal bool Take(SitPose sit, RaceBone[] now, int n, bool emotes, bool free, float dt) {
        if(kept.Length < n) { (kept, last, whole) = (new RaceBone[n + 16], new RaceBone[n + 16], new RaceBone[n + 16]); (knows, Stands) = (false, 0); }
        var up = emotes && free && knows; if(up) Array.Copy(now, whole, n); Stands = Math.Clamp(Stands + (up ? dt : -dt) * Rises, 0, 1);
        if(emotes && knows) {
            Emotes = MathF.Min(1, Emotes + dt * Turns);
            sit.Over(kept, now, last, SmoothStep(Emotes)); Array.Copy(last, now, n); return true;
        }
        if(!emotes) { Array.Copy(now, kept, n); knows = true; }
        if(Emotes <= 0) return false;
        Emotes = MathF.Max(0, Emotes - dt * Turns); var w = SmoothStep(Emotes);
        for(var i = 0; i < n; i++) now[i] = new(Vector3.Lerp(now[i].At, last[i].At, w), Quaternion.Slerp(now[i].Turn, last[i].Turn, w));
        return false;
    }

    /// <summary>...with all of them, as far as they're up for it: stood there, looking that way (their own room).</summary>
    internal void Rise(RaceBone[] to, int n, Vector3 there, float faces) {
        if(Stands <= 0) return; var by = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces); var w = SmoothStep(Stands);
        for(var i = 0; i < n; i++) to[i] = new(Vector3.Lerp(to[i].At, there + Vector3.Transform(whole[i].At, by), w), Quaternion.Slerp(to[i].Turn, Quaternion.Normalize(by * whole[i].Turn), w));
    }

    /// <summary>Their head to that spot (their own room; null: nowhere). The game turns it for somebody who stands where they stood, not for how they sit.</summary>
    internal void Look(SitPose sit, RaceBone[] to, Vector3? at, float dt) {
        (at, var much) = gaze.Track(at, at == null ? 0 : 1, dt);
        if(at is { } on && much > .001f) sit.Looks(to, on, much);
    }
}
