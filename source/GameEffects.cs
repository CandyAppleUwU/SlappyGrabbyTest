using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>The game's own effects, at a spot in the world: the splash of somebody who jumps in, the rings round a swimmer. Made on its own frame, and let go of once they're over.</summary>
internal sealed class GameEffects(OwnObjects own) {
    private readonly record struct Wanted(string Path, Vector3 At, float Yaw, float Size, float Lasts);
    private const int Most = 24;                            // (at once: more of them, and the oldest go)
    private readonly Queue<Wanted> wanted = new();
    private readonly List<(nint It, double Till)> up = [];
    private bool failed;

    /// <summary>It can: the game's functions are where they were.</summary>
    internal bool Works => !failed && OwnObjects.MakesEffects;
    /// <summary>One of its common ones, by name. lasts: seconds till it's let go of, over by then. False: it can't.</summary>
    internal bool Show(string name, Vector3 at, float yaw = 0, float size = 1, float lasts = 3) {
        if(!Works) return false; if(wanted.Count < Most) wanted.Enqueue(new($"vfx/common/eff/{name}.avfx", at, yaw, size, lasts)); return true;
    }

    /// <summary>(The game's frame) those that are asked for made, those that are over let go of.</summary>
    internal void Step() {
        if(wanted.Count == 0 && up.Count == 0) return; var now = RpClock;
        try {
            for(var i = up.Count - 1; i >= 0; i--) if(now > up[i].Till) LetGo(i);
            while(wanted.TryDequeue(out var one)) {
                if(!Works) continue; if(up.Count >= Most) LetGo(0);
                if(own.MakeEffect(one.Path, one.At, one.Yaw, one.Size) is not 0 and var it) up.Add((it, now + one.Lasts));
            }
        } catch(Exception ex) { failed = true; wanted.Clear(); Log.Warning(ex, "[water] the game's own effects can't be used here"); }
    }
    private void LetGo(int i) { var it = up[i].It; up.RemoveAt(i); own.LetGoOfEffect(it); }
    internal void Off() { wanted.Clear(); while(up.Count > 0) LetGo(up.Count - 1); }
}
