using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>How far whoever you carry is moved and turned off where a way of carrying has them, by their place round you and by the way: kept in your settings.</summary>
internal sealed class CarryNudges(Settings config, Action save) {
    internal const int Places = 4;   // (round you: as many as you carry at once)
    // (dev: the carried one moved off where a way of carrying has them - metres, to the carrier's left / up / forward of the
    // carrier; on this screen only, never sent, gone on a reload - for finding what each build of body needs)
    private Vector3[]? nudges;   // (X: left, Y: up, Z: forward - per way of carrying; kept in your settings, sent with what you carry)
    private Vector3[] Nudges {
        get {
            if(nudges != null) return nudges;
            nudges = new Vector3[Places * CarryData.Poses.Length];   // (by place round you, then by way of carrying)
            var kept = config.CarryNudges;
            if(kept != null)
                for(var i = 0; i < nudges.Length; i++) {
                    var from = KeptAt(i, kept.Length);
                    if(from < 0 || from * 3 + 2 >= kept.Length) continue;
                    var v = new Vector3(kept[from * 3], kept[from * 3 + 1], kept[from * 3 + 2]);
                    if(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z)) nudges[i] = Vector3.Clamp(v, new Vector3(-2f), new Vector3(2f));
                }
            return nudges;
        }
    }

    private Vector3[]? turns;   // (X: tip forward / back, Y: turn, Z: roll - degrees, per way of carrying as the nudges)
    private Vector3[] Turns {
        get {
            if(turns != null) return turns;
            turns = new Vector3[Places * CarryData.Poses.Length];
            var kept = config.CarryTurns;
            if(kept != null)
                for(var i = 0; i < turns.Length; i++) {
                    var from = KeptAt(i, kept.Length);
                    if(from < 0 || from * 3 + 2 >= kept.Length) continue;
                    var v = new Vector3(kept[from * 3], kept[from * 3 + 1], kept[from * 3 + 2]);
                    if(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z)) turns[i] = Vector3.Clamp(v, new Vector3(-180f), new Vector3(180f));
                }
            return turns;
        }
    }

    /// <summary>How far a carry slider moves a pixel: shift held, ten times that - alt, a tenth.</summary>
    internal static float DragStep(float step) => ImGui.GetIO().KeyShift ? step * 10f : ImGui.GetIO().KeyAlt ? step * 0.1f : step;

    /// <summary>A kept nudge or turn from before there were this many ways of carrying: where it was then, by place and way.</summary>
    internal static int KeptAt(int i, int keptLength) {
        var stride = keptLength / 3 / Places;   // (ways of carrying when they were kept)
        if(stride <= 0 || keptLength != stride * Places * 3) return i;
        int slot = i / CarryData.Poses.Length, kind = i % CarryData.Poses.Length;
        return kind < stride ? slot * stride + kind : -1;
    }

    internal static int At(int slot, int kind) => slot >= 0 && slot < Places && kind >= 0 && kind < CarryData.Poses.Length ? slot * CarryData.Poses.Length + kind : -1;

    internal void Keep() {
        var all = Nudges;
        var kept = new float[all.Length * 3];
        for(var i = 0; i < all.Length; i++) { kept[i * 3] = all[i].X; kept[i * 3 + 1] = all[i].Y; kept[i * 3 + 2] = all[i].Z; }
        config.CarryNudges = kept;
        var turned = Turns;
        var keptTurns = new float[turned.Length * 3];
        for(var i = 0; i < turned.Length; i++) { keptTurns[i * 3] = turned[i].X; keptTurns[i * 3 + 1] = turned[i].Y; keptTurns[i * 3 + 2] = turned[i].Z; }
        config.CarryTurns = keptTurns;
        save();
    }

    internal ref Vector3 Move(int at) => ref Nudges[at];
    internal ref Vector3 Turn(int at) => ref Turns[at];
}
