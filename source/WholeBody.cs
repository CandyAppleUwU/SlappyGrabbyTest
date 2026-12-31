using System;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A skeleton as it's made: each bone's name, what it hangs on, where it is at rest (its model's metres).</summary>
internal sealed class RestBones {
    internal string[] Names { get; }
    internal int[] Parents { get; }
    internal RaceBone[] Rest { get; }

    internal unsafe RestBones(hkaPose* pose) {
        var bones = pose->Skeleton->Bones;
        var n = Math.Min(bones.Length, Math.Min(pose->Skeleton->ParentIndices.Length, pose->Skeleton->ReferencePose.Length));
        (Names, Parents, Rest) = (new string[n], new int[n], new RaceBone[n]);
        for(var i = 0; i < n; i++) {
            Names[i] = bones[i].Name.String ?? string.Empty;
            int up = pose->Skeleton->ParentIndices[i];
            Parents[i] = up < i ? up : -1;
            var r = pose->Skeleton->ReferencePose[i];
            var own = new RaceBone(ToVector(r.Translation), Quaternion.Normalize(new Quaternion(r.Rotation.X, r.Rotation.Y, r.Rotation.Z, r.Rotation.W)));
            Rest[i] = Parents[i] < 0 ? own : new(Rest[Parents[i]].At + Vector3.Transform(own.At, Rest[Parents[i]].Turn), Quaternion.Normalize(Rest[Parents[i]].Turn * own.Turn));
        }
    }

    /// <summary>That one's: worked out once for each skeleton there is.</summary>
    internal static unsafe RestBones Of(hkaPose* pose) { var rig = Skeletons.Of(pose); return rig.RestAt ??= new(pose); }
}

/// <summary>A whole body put as a pose has it, before the hands are seen to: what isn't a limb goes on moving as the game has it.</summary>
internal sealed class WholeBody(KissBones bones, StandingBody standing) {
    private RaceBone[] now = [], next = [];
    private readonly Dictionary<int, hkQsTransformf> before = new();
    private readonly HashSet<int> touched = new();

    /// <summary>Somebody's skeleton as it's made. Null: they aren't drawn.</summary>
    internal static unsafe RestBones? RestOf(nint who) { var pose = Skeletons.Pose(who, out _); return pose == null || pose->Skeleton == null ? null : RestBones.Of(pose); }
    /// <summary>How they sit: worked out once for each skeleton there is.</summary>
    internal static unsafe SitPose? SitOf(nint who, RestBones rest) { var pose = Skeletons.Pose(who, out _); return pose == null ? null : Skeletons.Of(pose).Sits ??= new(rest.Names, rest.Parents, rest.Rest); }
    /// <summary>What puts them any way at all: the same, once for each.</summary>
    internal static unsafe WholeStance? StanceOf(nint who, RestBones rest) { var pose = Skeletons.Pose(who, out _); if(pose == null) return null; var rig = Skeletons.Of(pose); return (WholeStance)(rig.Stands ??= new WholeStance(rest.Names, rest.Parents, rest.Rest)); }
    /// <summary>Their bones as they are now. False: they aren't all there.</summary>
    internal unsafe bool Reads(nint who, RestBones rest, RaceBone[] into) {
        var pose = Skeletons.Pose(who, out _); if(pose == null || BoneAt(pose, 0, hkaPose.PropagateOrNot.DontPropagate) == null || pose->ModelInSync == 0 || pose->ModelPose.Length < rest.Rest.Length) return false;
        Starts(who, pose, rest.Rest.Length, into);
        return true;
    }
    /// <summary>As the game has them: an animation it didn't go on with this frame has ours on the bones still, and it isn't put on top of that. (Swaying, with a few drinks: on from that)</summary>
    private unsafe void Starts(nint who, hkaPose* pose, int n, RaceBone[] into) {
        var body = HandBody(who); var sways = standing.SwayOf(who).Much > 0; var data = pose->ModelPose.Data; before.Clear();
        for(var i = 0; i < n; i++) {
            var start = StartOf(body, i, data[i]); before[i] = start; var b = sways ? data[i] : start;
            into[i] = new(ToVector(b.Translation), Quaternion.Normalize(new Quaternion(b.Rotation.X, b.Rotation.Y, b.Rotation.Z, b.Rotation.W)));
        }
    }

    /// <summary>Somebody's bones where the pose has them (own: which it says anything of), as much as w. Null: they couldn't be. Else: which were moved.</summary>
    internal unsafe HashSet<int>? Put(nint who, RestBones body, RaceBone[] to, bool[] own, float w) {
        var pose = Skeletons.Pose(who, out _); if(pose == null || pose->Skeleton == null) return null;
        const hkaPose.PropagateOrNot dont = hkaPose.PropagateOrNot.DontPropagate;
        var n = Math.Min(Math.Min(to.Length, own.Length), Math.Min(pose->ModelPose.Length, pose->Skeleton->Bones.Length));
        if(n < 1 || BoneAt(pose, 0, dont) == null || pose->ModelInSync == 0) return null;
        if(now.Length < n) (now, next) = (new RaceBone[n + 64], new RaceBone[n + 64]);
        var all = pose->ModelPose.Data;
        Starts(who, pose, n, now);
        touched.Clear();
        for(var i = 0; i < n; i++) {
            if(own[i]) next[i] = w >= .999f ? to[i] : BoneBlend.Holder(body.Parents, own, i) is >= 0 and var on ? BoneBlend.On(next[on], now[on], to[on], now[i], to[i], w) : new(Vector3.Lerp(now[i].At, to[i].At, w), RaceSeat.Mid(now[i].Turn, to[i].Turn, w));
            else if(body.Parents[i] is >= 0 and var up && touched.Contains(up)) {
                var by = Quaternion.Normalize(next[up].Turn * Quaternion.Inverse(now[up].Turn));
                next[i] = new(next[up].At + Vector3.Transform(now[i].At - now[up].At, by), Quaternion.Normalize(by * now[i].Turn));
            } else { next[i] = now[i]; continue; }
            if(!float.IsFinite(next[i].At.LengthSquared() + next[i].Turn.LengthSquared())) return null;
            touched.Add(i);
        }
        foreach(var i in touched) {
            var b = all + i;
            (b->Translation.X, b->Translation.Y, b->Translation.Z) = (next[i].At.X, next[i].At.Y, next[i].At.Z);
            (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (next[i].Turn.X, next[i].Turn.Y, next[i].Turn.Z, next[i].Turn.W);
        }
        // (told what was moved, and the face, the hair, the ears along: they hang on the head as skeletons of their own)
        if(touched.Count > 0) bones.PutWhole(who);
        if(touched.Count > 0) bones.KissDone(who, HandBody(who), pose, n, before, touched);
        return touched;
    }
}
