using System;
using System.Numerics;
using Ape.Posing;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What goes on with somebody who sits or rides, from frame to frame: an emote over the way they sit, from the hips up or with all of them, their eyes on whoever they've picked.</summary>
internal sealed class SeatMotion {
    private const float Turns = 5f;                      // (a second: into an emote, out of it)
    private RaceBone[] kept = [], last = [];
    private bool knows;
    private GazeHistory gaze; private (Vector3 At, float Much) gazes; private float wide = -1; private bool watches;
    private const float Watched = .26f, Leaves = .42f;    // (radians: as near to the target as that on the whole, and they're looking at it; so far off, and not any more)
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

    /// <summary>(Once they're drawn so) their eyes there too: the game has them on where that one is for somebody who's stood, off to a side with the head turned another way.</summary>
    internal void Eyes(PropHeads heads, nint who, SitPose sit, RaceBone[] to, float w) { var (skull, still) = sit.Skull(to); heads.EyesOn(who, gazes.At, gazes.Much * w, skull, still); }
    /// <summary>Their head to that spot (their own room; null: nowhere), once all else of them is where it goes. The game turns it for somebody who stands where they stood, not for how they sit.
    /// In an emote only if the game has them look there too: their head does the emote else. posed: it's where it belongs already, nothing of the game's in it.</summary>
    internal void Look(SitPose sit, RaceBone[] to, Vector3? at, float dt, bool emote = false, bool posed = false) {
        if(emote && at is { } there) { var off = Free.Off(sit, there); wide = wide < 0 ? off : wide + (off - wide) * (1 - MathF.Exp(-dt * 4)); watches = wide < (watches ? Leaves : Watched); if(!watches) at = null; } else (wide, watches) = (-1, false);
        (at, var much) = gaze.Track(at, at == null ? 0 : 1, dt);
        gazes = at is { } eyes ? (eyes, much) : default; if(at is { } on && much > .001f) sit.Looks(to, on, much, posed);
    }
}
