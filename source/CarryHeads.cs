using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever's carried looks at whom they've picked: the game's own turning of neck, head and eyes, aimed from where they hang and not from where they stand.</summary>
internal sealed class CarryHeads(Scene scene, KissBones bones, StandingBody standing, SeatGaze gaze, Func<nint, Vector3?> picked, Func<nint, bool> taken) {
    private sealed class One { internal Vector3? On; internal readonly SeatMotion Moves = new(); internal bool[] Own = []; internal RestBones? For; }
    private readonly WholeBody wholeBody = new(bones, standing);
    private readonly Dictionary<nint, One> heads = ByAddress.Map<One>();
    private RaceBone[] raw = [], to = [];
    private bool any;

    /// <summary>(The UI, every frame) whom each of them has picked.</summary>
    internal void Step() {
        foreach(var one in heads.Values) one.On = null;
        foreach(var c in scene.Carries) {
            if(!heads.TryGetValue(c.Carried, out var one)) { ByAddress.MakeRoom(heads, 32, c.Carried); heads[c.Carried] = one = new(); }
            one.On = c.Weight > .5f && !taken(c.Carried) ? picked(c.Carried) : null;
        }
        if(scene.Carries.Count > 0 || any) gaze.Step();   // (once more after the last one's down: nothing's looked for then)
        any = scene.Carries.Count > 0;
    }

    /// <summary>(The bone update, after the carry)</summary>
    internal void Apply() {
        foreach(var c in scene.Carries) if(scene.CarryMoved(c.Carried) && heads.TryGetValue(c.Carried, out var one) && (one.On != null || one.Moves.Glancing)) Turn(c, one);
    }

    private void Turn(in CarryPair c, One one) {
        var who = c.Carried;
        if(WholeBody.RestOf(who) is not { } rest || WholeBody.SitOf(who, rest) is not { Good: true } sit || !Root(who, out var at, out var turn, out var scale)) return;
        var n = rest.Rest.Length;
        if(raw.Length < n) (raw, to) = (new RaceBone[n + 32], new RaceBone[n + 32]);
        // (raw: as the game has them, to: as they hang)
        if(!wholeBody.Reads(who, rest, raw) || !Now(who, n)) return;
        Vector3? on = one.On is { } spot ? Vector3.Transform(spot - at, Quaternion.Inverse(turn)) / MathF.Max(scale.Y, .05f) : null;
        // (a way of carrying that leaves the head to the game: only aimed. One that poses it: the game's turn on top of how it hangs)
        if(CarryPoser.HeadFree(c.Kind)) { gaze.Aims(who, turn, on == null ? null : one.Moves.Aims(sit, raw, to, on)); return; }
        gaze.Aims(who, turn, on == null ? null : one.Moves.Glances(sit, raw, to, on, lastDt) is { } way ? way : null);
        if(on == null) one.Moves.Glances(sit, raw, to, null, lastDt);
        if(!one.Moves.Glancing) return;
        if(one.For != rest) (one.For, one.Own) = (rest, HeadOf(rest));
        wholeBody.Put(who, rest, to, one.Own, 1);
    }

    private unsafe bool Now(nint who, int n) {
        var pose = Skeletons.Pose(who, out _);
        if(pose == null || pose->ModelPose.Length < n) return false;
        for(var i = 0; i < n; i++) {
            var b = pose->ModelPose.Data[i];
            to[i] = new(ToVector(b.Translation), Quaternion.Normalize(new Quaternion(b.Rotation.X, b.Rotation.Y, b.Rotation.Z, b.Rotation.W)));
        }
        return true;
    }

    /// <summary>The neck and what hangs on it.</summary>
    private static bool[] HeadOf(RestBones rest) {
        var own = new bool[rest.Names.Length];
        for(var i = 0; i < own.Length; i++) own[i] = rest.Names[i] == "j_kubi" || rest.Parents[i] >= 0 && own[rest.Parents[i]];
        return own;
    }
}
