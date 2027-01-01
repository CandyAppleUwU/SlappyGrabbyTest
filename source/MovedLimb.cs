using System;
using System.Collections.Generic;
using System.Numerics;
using Ape.Posing;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using static GrabbySlappy.Arms;

namespace GrabbySlappy;

/// <summary>A hand or a foot moved off where a pose has it, its elbow or knee swung round: how far it's got, and where it ended up.</summary>
// (What's kept of one is a SignEditData, as of a sign's or a prop's hand: the move in the lengths of that limb and the turn, in the frame of the
// chest or the hips, so it fits whoever has it and goes along with them. Where the joints go for it is APE's)
internal sealed unsafe class MovedLimb {
    /// <summary>What was done to it with the mouse this frame, in the world's axes.</summary>
    internal readonly record struct Done(Vector3 Move, Quaternion Turn, bool Back);

    private static readonly string[] Root_ = ["j_ude_a_", "j_asi_a_"], Middle = ["j_ude_b_", "j_asi_b_"], End = ["j_te_", "j_asi_d_"], Further = ["j_naka_a_", "j_asi_e_"];
    private const float ArmMost = .985f, LegMost = .995f;    // (of its length: as far as it goes)
    private readonly RpEditSeen shown = new(SignEditData.None);
    private Quaternion frame = Quaternion.Identity;          // (the chest or the hips, as posed: off how they are at rest)
    private Vector3 usual;                                   // (where the pose has the end, off the limb's root, in that frame, in its lengths)
    private float length, most;

    /// <summary>Its joints as they ended up, in their own room. Whose elbow or knee it is to drag.</summary>
    internal ArmJoints Joints { get; private set; }
    /// <summary>The middle of the hand, or the ankle; the knuckle or the toes past it.</summary>
    internal Vector3 At { get; private set; }
    internal Vector3 Past { get; private set; }
    internal bool Moved => !shown.Shown.Nothing;
    internal bool Fresh => renderFrame - Joints.Frame is >= 0 and <= 3;

    /// <summary>The limb as it's posed now, moved as it's wanted. True: something of it was written.</summary>
    /// <param name="mine">Yours to drag: right where the mouse has it.</param>
    internal bool Pose(Body body, hkaPose* pose, int side, bool leg, SignEditData want, bool mine, float weight, HashSet<int> touched) {
        shown.AimAt(want);
        shown.Step(mine ? lastDt * 3 : lastDt);
        var edit = shown.Shown;
        if(edit.Nothing && !mine) return false;
        var (kind, s) = (leg ? 1 : 0, SideName[side]);
        int root = BoneIndex(body, pose, Sided.Bone(Root_[kind], s)), middle = BoneIndex(body, pose, Sided.Bone(Middle[kind], s)), end = BoneIndex(body, pose, Sided.Bone(End[kind], s)),
            on = BoneIndex(body, pose, leg ? "j_kosi" : "j_sebo_c");
        if(!Read(pose, on, out _, out var trunk) || !Read(pose, root, out var from, out _) || !Read(pose, middle, out var joint, out _) || !Read(pose, end, out var at, out var turn)) return false;
        (length, most) = (Vector3.Distance(from, joint) + Vector3.Distance(joint, at), leg ? LegMost : ArmMost);
        if(!(length > .02f)) return false;
        frame = Quaternion.Normalize(trunk * Quaternion.Inverse(RestTurn(pose, on)));
        usual = Vector3.Transform(at - from, Quaternion.Inverse(frame)) / length;
        var wrote = !edit.Nothing && weight > .001f && Put(body, pose, side, leg, (root, middle, end), (from, joint, at), turn, edit, weight, touched);
        if(mine) Look(body, pose, side, leg, root, middle, end, edit.Swing);
        return wrote;
    }

    private bool Put(Body body, hkaPose* pose, int side, bool leg, (int Root, int Middle, int End) bones, (Vector3 Root, Vector3 Middle, Vector3 End) now, Quaternion turn, SignEditData edit, float weight, HashSet<int> touched) {
        using var lent = Spare.Map(out Dictionary<int, hkQsTransformf> starts);
        foreach(var index in Subtree(body, pose, bones.Root)) {
            var bone = BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate);
            if(bone != null) starts[index] = *bone;
        }
        // (bent on from how the pose has it, its middle on the side it's on there: nothing of it jumps as it's taken hold of)
        var goal = now.Root + Vector3.Transform(ArmPlacer.Within(Vector3.Zero, usual + edit.Move, most), frame) * length;
        var pole = Vector3.Transform(now.Middle - now.Root, Quaternion.CreateFromAxisAngle(SafeNormal(goal - now.Root, -Vector3.UnitY), side == 0 ? edit.Swing : -edit.Swing));
        if(!TwoBone.Toward(now.Root, now.Middle, now.End, goal, pole, out var upper, out var joint, out var lower)) return false;
        RotateSubtree(body, pose, bones.Root, now.Root, upper, touched);
        RotateSubtree(body, pose, bones.Middle, joint, lower, touched);
        TurnTo(body, pose, bones.End, Quaternion.Normalize(frame * edit.Turn * Quaternion.Inverse(frame) * turn), touched);
        foreach(var (index, start) in starts) {
            var bone = BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) continue;
            if(weight < .999f) *bone = Blend(start, *bone, weight);
            // (posed already this frame: what the game had stays what it was)
            var under = body.Last.TryGetValue(index, out var had) && had.Valid && Same(start, had.Result) ? had.Base : start;
            body.Last[index] = new Written { Valid = true, Base = under, Result = *bone };
        }
        return true;
    }

    private void Look(Body body, hkaPose* pose, int side, bool leg, int root, int middle, int end, float swing) {
        Joints = ArmJointsOf(pose, root, middle, end, frame) with { Swing = swing };
        if(!Read(pose, BoneIndex(body, pose, Sided.Bone(Further[leg ? 1 : 0], SideName[side])), out var past, out _)) past = Joints.Wrist;
        (Past, At) = (past, leg ? Joints.Wrist : Vector3.Lerp(Joints.Wrist, past, .6f));
    }

    /// <summary>What was wanted of it with that drag on top, no further than it reaches: dragged on from there, not from out of reach.</summary>
    internal SignEditData Dragged(SignEditData edit, in Done done, Quaternion rootTurn, Vector3 rootScale) {
        if(done.Back) return SignEditData.None with { Swing = edit.Swing };
        var by = Vector3.Transform(Vector3.Transform(done.Move, Quaternion.Inverse(rootTurn)) / rootScale, Quaternion.Inverse(frame)) / MathF.Max(length, .02f);
        var world = Quaternion.Normalize(rootTurn * frame);
        return edit with {
            Move = ArmPlacer.Within(Vector3.Zero, usual + edit.Move + by, most) - usual,
            Turn = Quaternion.Normalize(Quaternion.Inverse(world) * done.Turn * world * edit.Turn),
        };
    }
}
