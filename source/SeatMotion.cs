using System;
using System.Numerics;
using Ape.Posing;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What goes on with somebody who sits or rides, from frame to frame: an emote over the way they sit, from the hips up or with all of them, their eyes on whoever they've picked.</summary>
internal sealed class SeatMotion {
    private const float Turns = 5f, Lifts = 3f;          // (a second: into an emote, out of it; lying, where an arm has further to go)
    private RaceBone[] kept = [], last = [];
    private bool knows;
    private GazeHistory gaze;
    /// <summary>Nothing of them held.</summary>
    internal SeatFree Free { get; } = new();

    /// <summary>How much of an emote there is, 0 to 1.</summary>
    internal float Emotes { get; private set; }

    /// <summary>now: as the game has them. An emote it plays stands them up for it: their legs and hips stay as they last sat, what's over them does the emote.</summary>
    /// <returns>Whether they do. (Not if they've never been seen to sit: then it isn't over anything)</returns>
    internal bool Take(SitPose sit, RaceBone[] now, int n, bool emotes, float dt) {
        if(kept.Length < n) { (kept, last, knows) = (new RaceBone[n + 16], new RaceBone[n + 16], false); }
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

    /// <summary>...for somebody lying (to): with their arms and their head, the rest of them stays down. The game lets go of an emote softly by itself, so this goes out of it just as softly.</summary>
    internal void Waves(SitPose sit, RaceBone[] now, RaceBone[] to, bool does, float dt) { waves = Math.Clamp(waves + (does ? dt : -dt) * Lifts, 0, 1); if(waves > 0) sit.OverChest(to, now, to, SmoothStep(waves)); }
    private float waves;
    internal bool Waving => waves > 0;

    /// <summary>Which way the game's to have them look (their own room), to have them look at that spot (null: nowhere): it goes by where they stand, not by how they sit. How the neck goes, how far, how fast, the eyes: all its own.</summary>
    internal Vector3? Aims(SitPose sit, RaceBone[] raw, RaceBone[] to, Vector3? at) => at is { } on ? sit.Aim(raw, to, on) : null;
    /// <summary>...for somebody lying, the game's turn of the head put on top of that.</summary>
    internal Vector3? Glances(SitPose sit, RaceBone[] raw, RaceBone[] to, Vector3? at, float dt) { (at, var much) = gaze.Track(at, at == null ? 0 : 1, dt); Glancing = at != null && much > .001f; return Glancing ? sit.Glance(raw, to, at!.Value, much) : null; }
    /// <summary>The head's still on its way back from somebody.</summary>
    internal bool Glancing { get; private set; }
}
