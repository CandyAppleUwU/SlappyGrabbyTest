using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A phone that's scrolled or typed on: how the hand has it then, and where that's been moved to. It's kept apart from where it's only held.</summary>
internal sealed class PhoneInUse(Func<Settings> settings, Props props) {
    /// <summary>It's looked at just now: where it is then can be set.</summary>
    internal static bool Is(Prop p, PropScene? scene) => p.Rig.Kind == "phone" && scene?.Doing(p.Id) is { Action: Use.Scroll };
    /// <summary>What where it is now is kept by, that or any other prop.</summary>
    internal static string NameOf(Prop p, PropScene? scene) => Is(p, scene) ? GripWork.RpHoldType(p) + ".use" : GripWork.RpHoldType(p);

    /// <summary>How it's been moved as it's had now, as pairs are told. (Theirs: that's what they've said)</summary>
    /// <param name="held">...as it's only held.</param>
    internal SignEditData Told(RpItem item, SignEditData held) {
        if(item.From.Length > 0 || item.P.Side is not { } hand || !Is(item.P, props.Scene)) return held;
        return (settings().RpEdits is { } all && all.TryGetValue($"{NameOf(item.P, props.Scene)}:{RpSide(hand)}", out var kept) && SignEditRead(kept) is { } e ? e : SignEditData.None) with { Swing = held.Swing };
    }

    /// <summary>(Every frame) told to the scene; the thumb off one that isn't used any more.</summary>
    internal void Step(float dt, Func<RpItem, SignEditData> held) {
        foreach(var item in props.All) {
            if(item.P.Rig.Kind != "phone") continue; var works = item.P.Works;
            if(Is(item.P, props.Scene)) { var edit = Told(item, held(item)); (works.Moved, works.Turned) = (edit.Move, edit.Turn); continue; }
            var fades = MathF.Exp(-Math.Clamp(dt, 0, .1f) * 12); works.ThumbOn = works.ThumbOn < .02f ? 0 : works.ThumbOn * fades; works.HandOver *= fades; works.Tipped = works.ThumbOn == 0 ? 0 : works.Tipped * fades;
        }
    }

    /// <summary>The hand on what it holds: with the thumb's side of it brought up round that, if it's tipped over to it.</summary>
    /// <param name="front">Which way its front is.</param>
    internal static (Vector3 Wrist, Vector3 Fingers, Vector3 Palm) HandAt(PropWorks works, RpGripped hold, Vector3 grip, Vector3 axis, Vector3 side, Vector3 front, float palm) {
        var hand = hold.Hand(grip, axis, side, palm); if(works.Tipped == 0) return hand;
        var thumb = Vector3.Cross(hand.Palm, hand.Fingers);   // (either hand: its own room is the left one's)
        var way = MathF.Sign(Vector3.Dot(Vector3.Cross(thumb, front), axis));
        return hold.Hand(grip, axis, Vector3.Transform(side, Quaternion.CreateFromAxisAngle(axis, way * works.Tipped)), palm);
    }
}
