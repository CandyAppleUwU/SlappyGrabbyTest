using System;
using System.Numerics;
using Ape.Posing;
using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Container.Array;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;

namespace GrabbySlappy;

// In the game the lids go with the eyes. Each face has a driver of its own (the .kdb beside its skeleton) that takes the eyes and the blink off the pose
// and turns the lids to them, right after the animation - before anything of ours. So eyes that we turned down had the lids of eyes looking
// straight ahead, and stared. The same driver is asked again here, on a copy of the pose: all it goes by is the pose it's handed, and nothing of the
// game's is written. What it makes of the eyes' way goes onto the lids as they are, so whatever else is on them stays.
/// <summary>The lids brought after eyes that were turned, by the game's own driver for that face.</summary>
internal sealed unsafe class GameLids {
    private const string Signature = "40 55 53 57 41 56 48 8D 6C 24 ?? 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 45 ?? 4C 8B F1 48 89 55 ?? 48 8B CA";
    private const int Most = 256;                       // (a face's bones: some ninety)
    // (where things are in the game's: a part's driver in the character's, its one graph in that. As the game goes through them itself)
    private const int Parts = 5, FirstPart = 0x20, PartSize = 0x18, PartDriver = 8, PartOnAll = 0x10;
    private const int DriverOn = 4, DriverGraphs = 8, DriverGraph = 0x10, DriverRuns = 0x40;
    private const int GraphBones = 0x40, GraphOn = 0x50;
    private delegate* unmanaged<byte*, hkaPose*, void> work;   // (a graph worked out on a pose: into its bones' own space)
    private volatile bool looked;

    /// <summary>The whole game gone through: as we load, beside the frames (Warm.cs).</summary>
    internal void Find() {
        if(looked) return;
        try { work = (delegate* unmanaged<byte*, hkaPose*, void>)Scanner.ScanText(Signature); }
        catch(Exception ex) { Log.Warning($"[face] the game's own lids weren't found - they stay as they are when the eyes are turned ({ex})"); }
        looked = true;
    }

    /// <summary>(Right after they were turned) a face's lids after its eyes, on the pose itself.</summary>
    /// <param name="eyes">Which bones they are.</param>
    /// <param name="were">...and as they were.</param>
    internal void Bring(Skeleton* skeleton, hkaPose* face, ReadOnlySpan<int> eyes, ReadOnlySpan<MotionTransform> were) {
        var parents = face->Skeleton->ParentIndices;
        var count = parents.Length;
        if(count > Most || face->ModelPose.Length < count || GraphOf(skeleton, face, count) == null) return;
        using var lentBones = Spare.Array(count, out (Vector3 At, Quaternion Turn, Vector3 Size)[] bones);
        for(var i = 0; i < count; i++) {
            int on = parents[i];
            var its = face->ModelPose[i];
            bones[i] = on >= 0 && on < i ? Relative(face->ModelPose[on], its) : (ToVector(its.Translation), TurnOf(its), ToVector(its.Scale));
        }
        var (_, left, right) = EyeBonesIn(face->Skeleton);
        (Quaternion Left, Quaternion Right) before = (left < 0 ? Quaternion.Identity : bones[left].Turn, right < 0 ? Quaternion.Identity : bones[right].Turn), now = before;
        for(var eye = 0; eye < eyes.Length; eye++) {
            int on = parents[eyes[eye]];
            var was = on < 0 ? were[eye].Rotation : Quaternion.Normalize(Quaternion.Conjugate(TurnOf(face->ModelPose[on])) * were[eye].Rotation);
            if(eyes[eye] == left) before.Left = was; else before.Right = was;
        }
        using var lentMoved = Spare.Array(count, out bool[] moved);
        if(!Follow(skeleton, face, bones, before, now, 1, moved)) return;
        for(var i = 0; i < count; i++) {
            int on = parents[i];
            if(on < 0 || on >= i || !(moved[i] |= moved[on])) continue;
            var bone = BoneAt(face, i, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) continue;
            *bone = Compose(face->ModelPose[on], bones[i]);
            leashFaceWritten.TryGetValue(face, i, out var was);
            leashFaceWritten[face, i] = was.Again(*bone);   // (so a frozen face isn't turned again on top next frame)
        }
    }

    /// <summary>What the driver makes of the eyes gone from one way to another, put onto the bones it turns. It goes by the blink as it is now: over shut
    /// eyes it does next to nothing. False: nothing's changed - or this face has no driver.</summary>
    /// <param name="bones">The face, each bone against the one it hangs on.</param>
    /// <param name="share">How much of it.</param>
    /// <param name="moved">Which ones it changed.</param>
    internal bool Follow(Skeleton* skeleton, hkaPose* face, (Vector3 At, Quaternion Turn, Vector3 Size)[] bones, (Quaternion Left, Quaternion Right) before,
        (Quaternion Left, Quaternion Right) now, float share, bool[]? moved = null) {
        Find();
        var count = bones.Length;
        if(work == null || share <= .001f || count > Most || face->LocalPose.Length < count || !Apart(before.Left, now.Left) && !Apart(before.Right, now.Right)) return false;
        var (_, left, right) = EyeBonesIn(face->Skeleton);
        if(left < 0 && right < 0 || GraphOf(skeleton, face, count) is var graph && graph == null) return false;
        var parents = face->Skeleton->ParentIndices;
        var then = stackalloc hkQsTransformf[count * 3];
        if(((nint)then & 15) != 0) return false;   // (the game's sums want them on sixteens. The stack always has been: never handed over if it isn't)
        hkQsTransformf* after = then + count, model = after + count;
        var flags = stackalloc uint[count];
        for(var i = 0; i < count; i++) {
            then[i] = Laid(face->LocalPose[i], bones[i], i == left ? before.Left : i == right ? before.Right : bones[i].Turn);
            Stand(then, i);
        }
        Buffer.MemoryCopy(then, after, count * sizeof(hkQsTransformf), count * sizeof(hkQsTransformf));
        Work(graph, face->Skeleton, then, model, flags, count);
        // (the same again with the eyes the other way: only they and what's on them stand elsewhere)
        for(var i = 0; i < count; i++) {
            int on = parents[i];
            var eye = i == left || i == right;
            flags[i] = eye || on >= 0 && on < i && flags[on] != 0 ? 1u : 0;
            if(eye) after[i] = Laid(after[i], bones[i], i == left ? now.Left : now.Right);
            if(flags[i] != 0) Stand(after, i);
        }
        Work(graph, face->Skeleton, after, model, flags, count);

        var any = false;
        for(var i = 0; i < count; i++) {
            if(i == left || i == right) continue;
            Quaternion from = TurnOf(then[i]), to = TurnOf(after[i]);
            var off = ToVector(after[i].Translation) - ToVector(then[i].Translation);
            var turned = Apart(from, to);
            if(!turned && off.LengthSquared() < 1e-12f || !float.IsFinite(to.LengthSquared() + off.LengthSquared())) continue;
            var by = turned ? Quaternion.Normalize(to * Quaternion.Conjugate(from)) : Quaternion.Identity;
            if(share < 1) by = Quaternion.Slerp(Quaternion.Identity, by, share);
            bones[i] = (bones[i].At + off * MathF.Min(share, 1), Quaternion.Normalize(by * bones[i].Turn), bones[i].Size);
            if(moved != null) moved[i] = true;
            any = true;
        }
        return any;

        void Stand(hkQsTransformf* of, int i) {
            int on = parents[i];
            model[i] = on >= 0 && on < i ? Compose(model[on], (ToVector(of[i].Translation), TurnOf(of[i]), ToVector(of[i].Scale))) : of[i];
        }
    }

    private static bool Apart(Quaternion a, Quaternion b) {
        var by = b * Quaternion.Conjugate(a);
        return by.X * by.X + by.Y * by.Y + by.Z * by.Z > 1e-9f;   // (some hundredths of a degree)
    }

    /// <summary>A bone as the game keeps it - begun from its own: there are numbers in it beside ours.</summary>
    private static hkQsTransformf Laid(hkQsTransformf its, in (Vector3 At, Quaternion Turn, Vector3 Size) bone, Quaternion turn) {
        (its.Translation.X, its.Translation.Y, its.Translation.Z) = (bone.At.X, bone.At.Y, bone.At.Z);
        (its.Rotation.X, its.Rotation.Y, its.Rotation.Z, its.Rotation.W) = (turn.X, turn.Y, turn.Z, turn.W);
        (its.Scale.X, its.Scale.Y, its.Scale.Z) = (bone.Size.X, bone.Size.Y, bone.Size.Z);
        return its;
    }

    /// <summary>The graph run on a pose of ours: what comes of it is in <paramref name="local"/>, <paramref name="model"/> is only looked at.</summary>
    private void Work(byte* graph, hkaSkeleton* skeleton, hkQsTransformf* local, hkQsTransformf* model, uint* flags, int count) {
        for(var i = 0; i < count; i++) flags[i] = 0;
        hkaPose copy = new() {
            Skeleton = skeleton, LocalPose = Lent(local, count), ModelPose = Lent(model, count), BoneFlags = Lent(flags, count), FloatSlotValues = Lent<float>(null, 0),
            ModelInSync = 1, LocalInSync = 1,
        };
        work(graph, &copy);
    }

    /// <summary>Room of ours as the game keeps its lists: not its to free.</summary>
    private static hkArray<T> Lent<T>(T* at, int count) where T : unmanaged => new() { Data = at, Length = count, CapacityAndFlags = count | unchecked((int)0x80000000) };

    /// <summary>What drives this face. Null: nothing does - or it isn't as it should be, and it's let alone.</summary>
    private static byte* GraphOf(Skeleton* skeleton, hkaPose* face, int bones) {
        if(skeleton == null || skeleton->Owner == null || skeleton->PartialSkeletons == null) return null;
        var all = skeleton->Owner->BoneKineDriverModule;
        if(all == null || all->Skeleton != skeleton) return null;
        for(var p = 1; p < Math.Min((int)skeleton->PartialSkeletonCount, Parts); p++) {
            if(skeleton->PartialSkeletons[p].GetHavokPose(0) != face) continue;
            var part = (byte*)all + FirstPart + p * PartSize;
            var driver = *(byte**)(part + PartDriver);
            // (one that goes by bones of the body too is worked out on a skeleton made of both: no face's does, and this isn't that)
            if(driver == null || part[PartOnAll] != 0 || driver[DriverOn] == 0 || driver[DriverRuns] == 0 || *(int*)(driver + DriverGraphs) != 1) return null;
            var graph = *(byte**)(driver + DriverGraph);
            return graph != null && *(nint*)graph != 0 && graph[GraphOn] != 0 && *(int*)(graph + GraphBones) == bones ? graph : null;
        }
        return null;
    }
}
