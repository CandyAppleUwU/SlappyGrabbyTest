using System;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>The handles on hands, feet, elbows and knees in a carry: on yours, and on those of whoever you carry that nobody plays.</summary>
internal sealed class CarryHandles(Scene scene, CarryEdits edits, Holds holds, MouseOwner mouseOwner, LimbHandle handle, Grabbing grabbing, Func<nint, bool, int, bool> hangs) {
    private static readonly LimbHandle.Tip HandTip = new("Hand", "For this way of carrying.", LimbHandle.Ways), FootTip = new("Foot", "For this way of carrying.", LimbHandle.Ways);
    // (by whose end of the carry: two of them can be lit on one body, carried and carrying)
    private static readonly string[] Hand = ["carried", "carrier", "yours"], Foot = ["carried foot", "carrier foot", "your foot"];

    internal void Draw(CarryLimbs limbs, bool may) {
        var any = false;
        if(may) foreach(var c in scene.Carries) {
            if(c.Weight < .9f) continue;
            if(edits.Mine(c, true) is { } carrier && limbs.Of(c.Carrier, true, 0) != null) { Both(limbs, c, c.Carrier, carrier); any = true; }
            if(edits.Mine(c, false) is { } carried) { Both(limbs, c, c.Carried, carried); any = true; }
        }
        if(!any) mouseOwner.End(MouseOwner.Kind.Carry);
        if(mouseOwner.Dragging is not (MouseOwner.Kind.Carry or MouseOwner.Kind.Elbow)) edits.Settle();
    }

    private void Both(CarryLimbs limbs, in CarryPair c, nint who, CarryEdits.Role role) {
        var carrier = role == CarryEdits.Role.Carrier;
        var parts = carrier ? 2 : CarryEdits.Parts;
        for(var part = 0; part < parts; part++) {
            if(limbs.Of(who, carrier, part) is not { } limb || Busy(who, part)) continue;
            var foot = part >= 2;
            if(handle.Move(new(MouseOwner.Kind.Carry, who, part & 1, (foot ? Foot : Hand)[(int)role]), limb, foot, foot ? FootTip : HandTip, edits.Of(c, carrier, part), out var next)) edits.Set(c.Kind, role, part, next);
        }
        // (the elbows and knees: once no hand or foot's under the mouse)
        for(var part = 0; part < parts; part++) {
            if(limbs.Of(who, carrier, part) is not { } limb || Busy(who, part)) continue;
            var edit = edits.Of(c, carrier, part);
            if(!grabbing.ElbowHandle((part >= 2 ? Foot : Hand)[(int)role], who, part & 1, limb.Joints, edit.Swing, true, out var swing, part >= 2 ? PosePart.Knee : PosePart.Elbow)) continue;
            edits.Set(c.Kind, role, part, edit with { Swing = swing });
            if(ImGui.GetIO().KeyCtrl) edits.Set(c.Kind, role, part ^ 1, edits.Of(c, carrier, part ^ 1) with { Swing = swing });
        }
    }

    /// <summary>That hand's on somebody just now, or the limb hangs loose.</summary>
    private bool Busy(nint who, int part) => hangs(who, part >= 2, part & 1) || part < 2 && SelfActor()?.Address == who && holds.ActingNow.Hands[part] != null;
}
