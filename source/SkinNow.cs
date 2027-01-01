using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;

namespace GrabbySlappy;

/// <summary>Where the skin and loose parts sit on a body that moves after the hands.</summary>
internal sealed class SkinMoves {
    /// <summary>What takes a bone of another of their skeletons (the hair's, the face's, a tail's) to where the body as drawn has the one it hangs on.</summary>
    internal unsafe delegate Matrix4x4 HungShift(nint actor, hkaPose* hung);
    /// <summary>A crouch has moved them just now, and what it did to that bone of another of their skeletons.</summary>
    internal required Func<nint, bool> Crouched { get; init; }
    internal required Func<nint, string, Matrix4x4> CrouchedHung { get; init; }
    /// <summary>A phone has turned them, and how they're drawn is measured.</summary>
    internal required Func<nint, bool> PhoneDrawn { get; init; }
    internal required HungShift PhoneHung { get; init; }

    /// <summary>The preview runs before a mouth lowers the body. Follow the same head or hips as the skin,
    /// even for a lock on the main skeleton. Once the mouth has finished, the live bones are already there.</summary>
    internal unsafe Matrix4x4 Shown(nint actor, hkaPose* part, string bone) {
        if(bodies.TryGetValue(actor, out var body) && !body.AsPosed && body.KissPosedFrame >= renderFrame - 2 && body.Drawn is { } drawn) {
            var pose = Pose(actor, out _);
            if(pose != null && drawn.Length == pose->ModelPose.Length && (body.PreRig == null || body.PreRig == Skeletons.Of(pose)) &&
                DrawnShift(pose, part, drawn, bone) is { } shift) return shift;
        }
        if(OnBoneThread) return Matrix4x4.Identity;
        return Crouched(actor) ? CrouchedHung(actor, bone) : PhoneHung(actor, part);
    }

    /// <summary>Measure from the attachment's own copy of the joint so an already lowered head stays put.</summary>
    internal static unsafe Matrix4x4? DrawnShift(PoseView pose, hkaPose* part, hkQsTransformf[] drawn, string bone) {
        var joint = bone.Contains("sippo", StringComparison.Ordinal) ? "j_kosi" : "j_kao";
        if(!Skeletons.Of(pose).Names.TryGetValue(joint, out var on) || (uint)on >= drawn.Length) return null;
        hkQsTransformf from;
        if(part->Skeleton != null && Skeletons.Of(part).Names.TryGetValue(joint, out var shared)) {
            if(!PeekModel(part, shared, out from)) return null;
        } else if(!PeekModel(pose, on, out from)) return null;
        return Between(from, drawn[on]);
    }

    internal static Matrix4x4 Between(in hkQsTransformf from, in hkQsTransformf to) {
        var turn = Quaternion.Normalize(TurnOf(to) * Quaternion.Conjugate(TurnOf(from)));
        var shift = Matrix4x4.CreateTranslation(-ToVector(from.Translation)) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(ToVector(to.Translation));
        return float.IsFinite(shift.M11 + shift.M41 + shift.M42 + shift.M43) ? shift : Matrix4x4.Identity;
    }
}

/// <summary>Where a skin is right now. Each bone is read once in the bone update and once in the UI per frame: whoever poses a
/// body after that says so (Forget), or what's asked next is still where it was. A point goes with its bones as posed this frame (springs, the hand's
/// bend...), times what Customize+ &amp; co did to each of them after us (measured last frame: the bone as we left it against as it's drawn). That's on
/// the body's own record (Body), there once whoever asks: the static half of this.</summary>
internal sealed unsafe class SkinNow(SkinMoves moves) {
    private const int SkinsKept = 4;   // (somebody's at once: the one they have, and those a hold is still on since they changed)

    private sealed class Kept(List<string> bones) {
        public readonly List<string> Bones = bones;   // (the skin's own list: that's how it's known. Not the skin itself, that would keep it)
        public readonly int[] Frame = Forgotten(bones.Count);
        public readonly Matrix4x4[] Now = new Matrix4x4[bones.Count];   // (each bone's rest-to-now transform)
        public readonly bool[] Found = new bool[bones.Count];
        private static int[] Forgotten(int count) { var all = new int[count]; Array.Fill(all, -1); return all; }
    }

    private readonly Dictionary<nint, List<Kept>> kept = ByAddress.Map<List<Kept>>();
    private (nint Actor, Kept Of)? last;   // (asked for thousands of points in a row)

    internal void Prepare(nint actor, SkinCloud cloud) => Array.Fill(Of(actor, cloud).Frame, -1);

    /// <summary>What's known of that skin on them.</summary>
    private Kept Of(nint actor, SkinCloud cloud) {
        if(last is { } had && had.Actor == actor && had.Of.Bones == cloud.BoneNames) return had.Of;
        if(!kept.TryGetValue(actor, out var theirs)) kept[actor] = theirs = new();
        Kept? its = null;
        foreach(var one in theirs) if(one.Bones == cloud.BoneNames) its = one;   // (no Find: what it's told would be made anew for every point asked for)
        if(its == null) {
            if(theirs.Count == SkinsKept) theirs.RemoveAt(0);
            theirs.Add(its = new(cloud.BoneNames));
        }
        last = (actor, its);
        return its;
    }

    /// <summary>They've been posed since: read again when next asked for.</summary>
    internal void Forget(nint actor) {
        last = null;
        if(kept.TryGetValue(actor, out var theirs)) foreach(var one in theirs) Array.Fill(one.Frame, -1);
    }

    /// <summary>...only that arm of theirs, its hand with it.</summary>
    internal void Forget(nint actor, int side) {
        last = null;
        if(!kept.TryGetValue(actor, out var theirs)) return;
        foreach(var one in theirs)
            for(var slot = 0; slot < one.Bones.Count; slot++) if(ArmOrHandSide(one.Bones[slot]) == side) one.Frame[slot] = -1;
    }

    /// <summary>Their skin's been let go of: nothing's kept of it.</summary>
    internal void Drop(nint actor) {
        last = null;
        kept.Remove(actor);
    }

    // ---------------------------------------------------------------- skin points right now (bone update)

    // The UI can see the game's standing pose again after the bone update posed the hands.
    private static int ReadFrame => OnBoneThread ? renderFrame : renderFrame ^ int.MinValue;

    /// <summary>A skin bone's rest-to-drawn-now transform (cached per frame).</summary>
    internal bool SkinBoneNow(Body body, PoseView pose, SkinCloud cloud, int slot, out Matrix4x4 m) {
        m = Matrix4x4.Identity;
        var kept = Of(body.Actor, cloud);
        var frame = ReadFrame;
        if(kept.Frame[slot] == frame) { m = kept.Now[slot]; return kept.Found[slot]; }
        kept.Frame[slot] = frame;
        kept.Found[slot] = false;
        var index = BoneIndex(body, pose, cloud.BoneNames[slot]);
        var inBody = index >= 0;
        // (not in the body's skeleton: the ears' / tail's, in the others)
        hkaPose* hung = null;
        if(!inBody && (!CachedAnyBone(body.Actor, cloud.BoneNames[slot], out hung, out index) || hung == null)) return false;
        PoseView bonePose = inBody ? pose : hung;
        // (only read when in sync - this is asked from the UI too, see Read)
        hkQsTransformf boneNow;
        // (posed by a kiss - crouched to reach, or a stance held after it: that's done after the hands in the frame, so
        // the bones now are still without it - a grab on them went where they'd be standing. Taken as drawn last frame)
        var drawn = body.Drawn;
        if(inBody && !body.AsPosed && (body.KissPosedFrame >= renderFrame - 2 || !OnBoneThread && moves.PhoneDrawn(body.Actor)) && drawn != null && index < drawn.Length) {
            boneNow = drawn[index];
            var was = ToMatrix(ToVector(boneNow.Translation), new Quaternion(boneNow.Rotation.X, boneNow.Rotation.Y, boneNow.Rotation.Z, boneNow.Rotation.W), ToVector(boneNow.Scale));
            m = cloud.RestUndo[slot] * was;
            kept.Now[slot] = m;
            kept.Found[slot] = true;
            return true;
        }
        if(bonePose.ModelInSync == 0 || !PeekModel(bonePose, index, out boneNow)) {
            var bone = BoneAt(bonePose, index, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) return false;
            boneNow = *bone;
        }
        boneNow = PovUnhidden(bonePose, index, boneNow);
        var now = ToMatrix(ToVector(boneNow.Translation), new Quaternion(boneNow.Rotation.X, boneNow.Rotation.Y, boneNow.Rotation.Z, boneNow.Rotation.W), ToVector(boneNow.Scale));
        // (your head hidden in first person: as posed - what's measured of it as drawn is down in the neck)
        m = cloud.RestUndo[slot] * DrawnBone.Now(now, PovHidden(bonePose, index), null, inBody ? DeltaOf(body, index) : null);
        if(!inBody) m *= moves.Shown(body.Actor, hung, cloud.BoneNames[slot]);
        kept.Now[slot] = m;
        kept.Found[slot] = true;
        return true;
    }

    /// <summary>Where a skin point is drawn right now, and its facing (its character's model space).</summary>
    internal bool SkinPointNow(Body body, PoseView pose, SkinCloud cloud, SkinVertex v, out Vector3 at, out Vector3 normal) {
        at = default; normal = default;
        var sum = Vector3.Zero;
        var facing = Vector3.Zero;
        var total = 0f;
        var kept = Of(body.Actor, cloud);
        var frame = ReadFrame;
        for(var k = 0; k < v.Bones.Length; k++) {
            var slot = v.Bones[k];
            Matrix4x4 m;
            if(kept.Frame[slot] == frame) {
                if(!kept.Found[slot]) continue;
                m = kept.Now[slot];
            } else if(!SkinBoneNow(body, pose, cloud, slot, out m)) continue;
            sum += Vector3.Transform(v.Rest, m) * v.Weights[k];
            facing += Vector3.TransformNormal(v.RestNormal, m) * v.Weights[k];
            total += v.Weights[k];
        }
        // (no number: some hair mods have such points. Nearest to anything, as no comparison holds for them - and the arm went with it)
        if(!(total >= 0.01f) || !float.IsFinite(sum.LengthSquared() + facing.LengthSquared())) return false;
        at = sum / total;
        normal = facing.LengthSquared() > 1e-10f ? Vector3.Normalize(facing) : Vector3.Zero;
        return true;
    }

    /// <summary>The skin point nearest another (at rest) that can be read right now and a hand can rest on - within 15 cm.</summary>
    internal bool NearestReadable(Body body, hkaPose* pose, SkinCloud cloud, SkinVertex of, out Vector3 at, out float restOff) {
        at = default;
        restOff = 0.15f * 0.15f;
        var found = false;
        foreach(var v in cloud.Vertices) {
            if(v == of || !ZoneDef.Touchable(v.Kind)) continue;
            var d = Vector3.DistanceSquared(v.Rest, of.Rest);
            if(d >= restOff || !SkinPointNow(body, pose, cloud, v, out var there, out var facing) || facing == Vector3.Zero) continue;
            restOff = d;
            at = there;
            found = true;
        }
        restOff = MathF.Sqrt(restOff);
        return found;
    }

    // ---------------------------------------------------------------- what Customize+ & co do after us

    /// <summary>Bone update (end): the bones as we leave them, to compare with how they're drawn. Only copied: several of ours pose the same body
    /// in a frame, each says so, and the last one counts.</summary>
    internal static void RecordPre(nint actor) {
        var pose = Pose(actor, out _);
        if(pose == null) return;
        var model = pose->GetSyncedPoseModelSpace();
        if(model == null) return;
        var body = BodyFor(actor);
        var pre = body.Pre?.Length == model->Length ? body.Pre : new hkQsTransformf[model->Length];
        new ReadOnlySpan<hkQsTransformf>(model->Data, pre.Length).CopyTo(pre);
        if(HiddenHead.Any) for(var i = 0; i < pre.Length; i++) if(PovHidden(pose, i)) body.Hidden(i, pre.Length, renderFrame);
        body.PreRig = Skeletons.Of(pose);
        body.Pre = pre;
        body.PreFrame = renderFrame;
        MeasuredRecorded(actor);
    }

    /// <summary>Bones as they were recorded, each as a matrix.</summary>
    internal static void AsMatrices(ReadOnlySpan<hkQsTransformf> bones, Span<Matrix4x4> to) {
        for(var i = 0; i < bones.Length; i++) {
            ref readonly var t = ref bones[i];
            to[i] = ToMatrix(ToVector(t.Translation), new Quaternion(t.Rotation.X, t.Rotation.Y, t.Rotation.Z, t.Rotation.W), ToVector(t.Scale));
        }
    }

    private const float LocalDeltaEase = 0.25f;   // (each frame's measure of Customize+'s turns: this much of the new one)

    private static Quaternion[] turnsLeft = [], turnsDrawn = [];   // (UpdateDelta's own: each bone's turn as we left it and as drawn)
    private static bool[] untouched = [];                          // (...and whether nobody's touched it in between)

    /// <summary>UI thread: each bone's change from how we left it to how it's drawn (Customize+ scaling and the like).</summary>
    internal static void UpdateDelta(nint actor) {
        var body = BodyFor(actor);
        var left = body.Pre;
        var pose = Pose(actor, out _);
        if(left == null || pose == null || body.PreRig != Skeletons.Of(pose)) { body.Delta = null; return; }
        // (only read, never synced from here: asking the game to sync the bones from the UI put them back as just
        // animated - everything posed on them (a crouch held after a kiss, say) gone for what reads them after: a click
        // on them grabbed where they'd be without it. Not in sync now: last time's measure stands)
        if(pose->ModelInSync == 0) return;
        var model = &pose->ModelPose;
        if(model == null || model->Length != left.Length) { body.Delta = null; return; }
        // (the bones exactly as drawn: next frame, a bone still just so wasn't posed again by the game)
        var drawnRaw = body.DrawnTurns.Next(model->Length);
        new ReadOnlySpan<hkQsTransformf>(model->Data, drawnRaw.Length).CopyTo(drawnRaw);
        body.Drawn = drawnRaw;
        if(handBodies.TryGetValue(actor, out var handBody)) handBody.Drawn = drawnRaw;
        // (left so some frames ago - the hands off them since: against how they stand now, that'd be their own moving about taken for Customize+'s. What
        // was measured last stays: with every hand off, the preview went further off the body the more its pose changed, till the next slap)
        if(renderFrame - body.PreFrame > 1) return;
        var delta = body.DeltaTurns.Next(left.Length);
        var posts = body.PostTurns.Next(left.Length);
        var local = body.LocalTurns.Next(left.Length);
        if(untouched.Length < left.Length) (turnsLeft, turnsDrawn, untouched) = (new Quaternion[left.Length], new Quaternion[left.Length], new bool[left.Length]);
        // per bone, against its parent: what Customize+ does to the bone itself (a rotation on the upper arm, say) -
        // the same whatever the pose, unlike the change in model space (which carries everything above it)
        var parents = pose->Skeleton->ParentIndices;
        var (was, wasLocal) = (body.Delta, body.LocalDelta);
        if(was?.Length != left.Length) was = null;
        if(wasLocal?.Length != left.Length) wasLocal = null;
        for(var i = 0; i < left.Length; i++) {
            ref readonly var before = ref left[i];
            ref readonly var after = ref drawnRaw[i];
            posts[i] = ToMatrix(ToVector(after.Translation), TurnOf(after), ToVector(after.Scale));
            // (nobody's touched it since: most bones of most people. Nothing to work out, only what was there before to ease off)
            var same = untouched[i] = SameBits(before, after);
            Matrix4x4 change, own;
            int parent = i < parents.Length ? parents[i] : -1;
            if(same) change = Matrix4x4.Identity;
            else {
                change = Undone(before, out var undo) ? undo * posts[i] : Matrix4x4.Identity;
                if(!float.IsFinite(change.M11) || !float.IsFinite(change.M41)) change = Matrix4x4.Identity;
            }
            // (a bone comes after the one it hangs on: that one's turns are there)
            (turnsLeft[i], turnsDrawn[i]) = same && (parent < 0 || parent >= i || untouched[parent]) ? (default, default) : (RigidTurn(before), RigidTurn(after));
            if(parent < 0 || parent >= left.Length || same && untouched[parent] && parent < i) own = Matrix4x4.Identity;
            else {
                if(parent > i || turnsLeft[parent] == default) (turnsLeft[parent], turnsDrawn[parent]) = (RigidTurn(left[parent]), RigidTurn(drawnRaw[parent]));
                own = OwnChange(before, after, left[parent], drawnRaw[parent], turnsLeft[i], turnsDrawn[i], turnsLeft[parent], turnsDrawn[parent]);
            }
            // (eased too: undoing Customize+ by what was measured, and measuring what that gives, went back and forth every
            // frame - each frame's undo set the next frame's measure off the other way. Every posed finger shook a little)
            var hidden = (was != null || wasLocal != null) && body.WasHidden(i);
            local[i] = wasLocal == null || hidden ? own : Eased(wasLocal[i], own, LocalDeltaEase);
            // eased a little (it's measured on last frame's pose: no jitter from frame to frame)
            delta[i] = was == null || hidden ? change : Eased(was[i], change, 0.5f);
        }
        body.LocalDelta = local;
        body.Post = posts;
        body.Legs.Drawn(posts);
        body.Delta = delta;
        body.DeltaFrame = renderFrame;
    }

    /// <summary>A bone just as it was left, to the bit.</summary>
    private static bool SameBits(in hkQsTransformf a, in hkQsTransformf b) =>
        MemoryMarshal.AsBytes(new ReadOnlySpan<hkQsTransformf>(in a)).SequenceEqual(MemoryMarshal.AsBytes(new ReadOnlySpan<hkQsTransformf>(in b)));

    /// <summary>What takes a bone back to nothing: its place off, its turn, its size. False: it has no size to undo.</summary>
    private static bool Undone(in hkQsTransformf bone, out Matrix4x4 undo) {
        var size = ToVector(bone.Scale);
        if(MathF.Min(MathF.Abs(size.X), MathF.Min(MathF.Abs(size.Y), MathF.Abs(size.Z))) < 1e-4f || MathF.Abs(TurnOf(bone).LengthSquared() - 1) > 1e-3f)
            return Matrix4x4.Invert(ToMatrix(ToVector(bone.Translation), TurnOf(bone), size), out undo);
        var back = Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(TurnOf(bone)));
        var (x, y, z) = (1 / size.X, 1 / size.Y, 1 / size.Z);
        var at = ToVector(bone.Translation);
        undo = new(back.M11 * x, back.M12 * y, back.M13 * z, 0, back.M21 * x, back.M22 * y, back.M23 * z, 0, back.M31 * x, back.M32 * y, back.M33 * z, 0,
            -(at.X * back.M11 + at.Y * back.M21 + at.Z * back.M31) * x, -(at.X * back.M12 + at.Y * back.M22 + at.Z * back.M32) * y, -(at.X * back.M13 + at.Y * back.M23 + at.Z * back.M33) * z, 1);
        return true;
    }

    /// <summary>A bone's turn alone. (As it's kept - by its matrix only where its size is none, or the wrong way round)</summary>
    private static Quaternion RigidTurn(in hkQsTransformf bone) {
        var size = ToVector(bone.Scale);
        return size.X > 1e-4f && size.Y > 1e-4f && size.Z > 1e-4f && MathF.Abs(TurnOf(bone).LengthSquared() - 1) < 1e-3f ? Quaternion.Normalize(TurnOf(bone))
            : RigidTurn(ToMatrix(ToVector(bone.Translation), TurnOf(bone), size));
    }

    // (turns and shifts only: Customize+'s sizes don't carry to a bone's children - unless propagated, and then
    // they show up as moved children - so with sizes left in, a child against a stretched parent comes out skewed)
    // (with turns, not matrices turned round: this goes over every bone of everyone with a hand on someone, each frame)
    private static Matrix4x4 OwnChange(in hkQsTransformf left, in hkQsTransformf drawn, in hkQsTransformf onLeft, in hkQsTransformf onDrawn, Quaternion turnLeft, Quaternion turnDrawn, Quaternion onTurnLeft, Quaternion onTurnDrawn) {
        var leftBack = Quaternion.Conjugate(onTurnLeft);
        var drawnBack = Quaternion.Conjugate(onTurnDrawn);
        var undo = Quaternion.Conjugate(leftBack * turnLeft);
        var d = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(undo * (drawnBack * turnDrawn)));
        d.Translation = Vector3.Transform(Vector3.Transform(ToVector(drawn.Translation) - ToVector(onDrawn.Translation), drawnBack) - Vector3.Transform(ToVector(left.Translation) - ToVector(onLeft.Translation), leftBack), undo);
        return float.IsFinite(d.M11) && float.IsFinite(d.M41) ? d : Matrix4x4.Identity;
    }

    /// <summary>On its way there - and there, once it's nearer than can be told. (Ever a little less away from it, each number ended up among those
    /// a processor takes a hundred times as long for, and stayed there: every bone of everyone, every frame)</summary>
    private static Matrix4x4 Eased(in Matrix4x4 was, in Matrix4x4 now, float share) {
        const float none = 1e-7f;
        ref readonly var a = ref Unsafe.As<Matrix4x4, Vector512<float>>(ref Unsafe.AsRef(in was));
        ref readonly var b = ref Unsafe.As<Matrix4x4, Vector512<float>>(ref Unsafe.AsRef(in now));
        return Vector512.LessThanOrEqualAll(Vector512.Abs(a - b), Vector512.Create(none)) ? now : Matrix4x4.Lerp(was, now, share);
    }

    /// <summary>Cancels Customize+'s turns on an arm (each bone's own, carried down the chain) - only its turns: its
    /// sizes and shifts stay (a bigger arm / hand stays bigger, as in your profile). Each bone under
    /// <paramref name="root"/> is set so that, once Customize+ is applied on top, it's drawn turned just as posed.
    /// The hand as wanted (before this) comes back in <paramref name="wantedHand"/>, to measure where it's drawn.
    /// <paramref name="share"/>: how much of them - an arm only part of the way into a pose still has the rest of them on it,
    /// or it'd jump by them as it's taken up and let go of. False if Customize+'s changes aren't measured yet.</summary>
    internal static bool CancelAfterUs(Body record, Body body, hkaPose* pose, int root, int handRoot, out Matrix4x4 wantedHand, bool fingers = true, float share = 1) {
        wantedHand = Matrix4x4.Identity;
        var local = record.LocalDelta;
        if(local == null || root < 0 || share <= .001f) return false;
        var parents = pose->Skeleton->ParentIndices;
        var tree = Subtree(body, pose, root);
        // (nobody does anything to that arm: it's drawn as it's posed)
        var theirs = false;
        foreach(var index in tree) if(theirs = index >= local.Length || local[index] != Matrix4x4.Identity) break;
        if(!theirs) {
            if(handRoot >= 0 && BoneAt(pose, handRoot, hkaPose.PropagateOrNot.DontPropagate) is var at_ && at_ != null) wantedHand = ToMatrix(ToVector(at_->Translation), TurnOf(*at_), ToVector(at_->Scale));
            return true;
        }
        // (each bone's by its place in the tree, which is in the order of their numbers. Rigid: turn and place alone)
        using var lentWanted = Spare.Array(tree.Length, out Matrix4x4[] wanted);
        using var lentRigid = Spare.Array(tree.Length, out Matrix4x4[] rigid);
        using var lentWritten = Spare.Array(tree.Length, out Matrix4x4[] written);
        using var lentSets = Spare.Array(tree.Length, out (Vector3 At, Quaternion Turn, Vector3 Scale)[] sets);
        for(var i = 0; i < tree.Length; i++) {
            var index = tree[i];
            if(index >= local.Length) return false;
            var bone = BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) return false;
            wanted[i] = ToMatrix(ToVector(bone->Translation), new Quaternion(bone->Rotation.X, bone->Rotation.Y, bone->Rotation.Z, bone->Rotation.W), ToVector(bone->Scale));
            rigid[i] = Rigid(wanted[i]);
        }
        if(handRoot >= 0 && Array.BinarySearch(tree, handRoot) is >= 0 and var hand) wantedHand = wanted[hand];
        // Customize+ works on the bones as we leave them: its turns (and shifts) on a bone, carried down to its children;
        // its sizes on each bone itself. Measured per bone against its parent (turns and shifts only), it's
        //   drawn (against its parent as drawn) = (its change) x (ours against our parent)
        // and we want each bone drawn turned / placed just as posed against its posed parent - so it's set to
        //   (its change undone) x (as posed) x (posed parent undone) x (parent as we set it)
        // with its size left as posed (Customize+ then puts its own sizes on top: they stay)
        // (fingers: their own turns from Customize+ left be, unless asked - they're carried with the hand either way.
        // Holding a leash / a phone, the hand needs to be where it's posed - the fingers don't, and undoing it there
        // shook them)
        var fingerBones = !fingers && handRoot >= 0 ? Subtree(body, pose, handRoot) : null;
        for(var i = 0; i < tree.Length; i++) {
            var index = tree[i];
            int parent = parents[index];
            Matrix4x4 parentWanted, parentSet;
            if(Array.BinarySearch(tree, parent) is >= 0 and var above) { parentWanted = rigid[above]; parentSet = written[above]; }
            else {
                var p = BoneAt(pose, parent, hkaPose.PropagateOrNot.DontPropagate);
                if(p == null) return false;
                parentSet = parentWanted = ToMatrix(ToVector(p->Translation), Quaternion.Normalize(new Quaternion(p->Rotation.X, p->Rotation.Y, p->Rotation.Z, p->Rotation.W)), Vector3.One);
            }
            var own = fingerBones != null && index != handRoot && Array.BinarySearch(fingerBones, index) >= 0 ? Matrix4x4.Identity : local[index];
            if(share < .999f) own = ToMatrix(own.Translation * share, Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, RigidTurn(own), share)), Vector3.One);
            if(!Matrix4x4.Invert(own, out var undo) || !Matrix4x4.Invert(parentWanted, out var parentUndo)) return false;
            var set = undo * rigid[i] * parentUndo * parentSet;
            var turn = RigidTurn(set);
            var at = set.Translation;
            if(!float.IsFinite(at.X) || !float.IsFinite(turn.W)) return false;
            written[i] = ToMatrix(at, turn, Vector3.One);
            var w = wanted[i];
            var size = new Vector3(new Vector3(w.M11, w.M12, w.M13).Length(), new Vector3(w.M21, w.M22, w.M23).Length(), new Vector3(w.M31, w.M32, w.M33).Length());
            sets[i] = (at, turn, size);
        }
        for(var i = 0; i < tree.Length; i++) {
            var (at, turn, scale) = sets[i];
            var target = BoneAt(pose, tree[i], hkaPose.PropagateOrNot.DontPropagate);
            if(target == null) continue;
            target->Translation.X = at.X; target->Translation.Y = at.Y; target->Translation.Z = at.Z;
            target->Rotation.X = turn.X; target->Rotation.Y = turn.Y; target->Rotation.Z = turn.Z; target->Rotation.W = turn.W;
            target->Scale.X = scale.X; target->Scale.Y = scale.Y; target->Scale.Z = scale.Z;
        }
        return true;
    }

    /// <summary>A bone's turn and place only (its size taken out).</summary>
    internal static Matrix4x4 Rigid(Matrix4x4 m) => ToMatrix(m.Translation, RigidTurn(m), Vector3.One);

    internal static Quaternion RigidTurn(Matrix4x4 m) {
        var x = SafeNormal(new Vector3(m.M11, m.M12, m.M13), Vector3.UnitX);
        var y = SafeNormal(new Vector3(m.M21, m.M22, m.M23), Vector3.UnitY);
        var z = SafeNormal(new Vector3(m.M31, m.M32, m.M33), Vector3.UnitZ);
        var r = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(r));
    }

    /// <summary>Where a bone was drawn last frame (after Customize+ & co), model space; false if not measured.</summary>
    internal static bool DrawnNow(Body record, int index, out Matrix4x4 drawn) {
        drawn = Matrix4x4.Identity;
        var posts = record.Post;
        if(posts == null || index < 0 || index >= posts.Length) return false;
        drawn = posts[index];
        return true;
    }
}
