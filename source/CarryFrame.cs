using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>A carry from one end of the bone update to the other: the bodies, their hands and feet as they've been moved, the head, and the hands that waited for all of that.</summary>
internal sealed class CarryFrame(CarryPoser poser, CarryEdits edits, CarrySwap swap, CarryHands hands, Scene scene, KissBones bones, StandingBody standing, SeatGaze gaze, Func<nint, Vector3?> picked, BodyHandles handles) {
    private readonly CarryHeads heads = new(scene, bones, standing, gaze, picked, who => PassedOut.Is(who) || scene.Kisses.Lips(who) || poser.PhoneSide(who) >= 0);
    private readonly CarryLimbs limbs = new(scene, edits, poser.PhoneSide, NoteLowered);

    internal CarryEdits Edits => edits;
    internal CarrySwap Swap => swap;

    internal void Apply() {
        poser.ApplyCarry();
        // (where they stand says nothing of where their left is: a hand of theirs goes by how they hang)
        foreach(var c in scene.Carries) if(scene.CarryMoved(c.Carried)) bones.PutWhole(c.Carried);
        limbs.Apply();
        heads.Apply();
        hands.Apply();   // (on and of whoever's in one: where all that has put them)
    }

    /// <summary>A kiss bent either of them after that: the holding hands onto the other again, and as they've been moved from there.</summary>
    internal void HandsAfterKiss(IReadOnlySet<nint> moved, HashSet<nint> changed) {
        poser.HandsAfterKiss(moved, changed);
        if(changed.Count > 0) limbs.Apply(changed);
    }

    /// <summary>(The UI, once it's said who carries whom)</summary>
    internal void Step() => heads.Step();

    /// <summary>(The UI, with the other handles)</summary>
    internal void DrawHandles() => handles.Draw(limbs);

    internal void Clear() => poser.ClearCarryPoses();
}
