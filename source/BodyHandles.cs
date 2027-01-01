using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>The handles on your own hands, feet, elbows and knees while you're at something with somebody: a carry, hands held, a leash.</summary>
internal sealed class BodyHandles(Settings config, Keys keys, HoldPoses holdPoses, LeashHands leashHands, MouseOwner mouseOwner, LimbHandle handle, Grabbing grabbing, CarryHandles carry) {
    private static readonly LimbHandle.Tip HeldTip = new("Held hands", "Moves both hands. Either of you can.", [("Move", "LMB + drag"), ("Closer or further", "Wheel"), ("Reset", "Double-click")]),
        AloneTip = new("Hand", "Only yours, for this pose.", [("Move", "LMB + drag"), ("Closer or further", "Wheel"), ("Reset", "Double-click")]), LeashTip = new("Leash hand", null, LimbHandle.Ways);

    /// <summary>(The UI, with the other handles. The grab key held: it's a grab that's meant)</summary>
    internal void Draw(CarryLimbs limbs) {
        var may = !GameGui.GameUiHidden && config.UseHands && !grabbing.GrabPressed &&
            (!keys.Down(config.Key) || mouseOwner.Dragging is MouseOwner.Kind.Carry or MouseOwner.Kind.HeldHand or MouseOwner.Kind.LeashHand);
        carry.Draw(limbs, may);
        var me = SelfActor()?.Address ?? 0;
        Held(me, may && me != 0);
        Leash(me, may && me != 0);
    }

    private bool heldMoved;
    private void Held(nint me, bool may) {
        var any = false;
        for(var side = 0; may && side < 2; side++) {
            if(holdPoses.Held(side) is not { Who: not 0 } held || holdPoses.Moves.Seen(me, side) is not { } joined || !HandNow(me, side, out var at)) continue;
            any = true;
            var its = new MouseOwner.Handle(MouseOwner.Kind.HeldHand, me, side, "held");
            if(handle.Draw(its, at, PosePart.Hand, held.Alone ? AloneTip : HeldTip, out var done, out var inHand) && (done.Back || done.Move != Vector3.Zero)) {
                holdPoses.Moves.Set(held.Way, done.Back ? default : joined.Dragged(me, side, done.Move));
                heldMoved = true;
            }
            if(mouseOwner.Owns(its) && !inHand) mouseOwner.End(its);
        }
        if(!any) mouseOwner.End(MouseOwner.Kind.HeldHand);
        if(heldMoved && mouseOwner.Dragging != MouseOwner.Kind.HeldHand) { heldMoved = false; holdPoses.Moves.Save(); }
    }

    private static bool HandNow(nint who, int side, out Vector3 world) {
        world = default;
        var (body, s) = (BodyFor(who), SideName[side]);
        if(!ModelPoint(who, body, Sided.Bone("j_te_", s), out var wrist) || !Root(who, out var at, out var turn, out var size)) return false;
        if(!ModelPoint(who, body, Sided.Bone("j_naka_a_", s), out var knuckle)) knuckle = wrist;
        world = at + Vector3.Transform(Vector3.Lerp(wrist, knuckle, .6f) * size, turn);
        return true;
    }

    private void Leash(nint me, bool may) {
        var any = false;
        for(var side = 0; may && side < 2; side++) {
            if(leashHands.Mine(me, side) is not { } limb) continue;
            any = true;
            if(handle.Move(new(MouseOwner.Kind.LeashHand, me, side, "leash"), limb, false, LeashTip, leashHands.Kept(side), out var next)) leashHands.Set(side, next);
            if(grabbing.ElbowHandle("leash", me, side, limb.Joints, leashHands.Kept(side).Swing, true, out var swing, PosePart.Elbow)) leashHands.Set(side, leashHands.Kept(side) with { Swing = swing });
        }
        if(!any) mouseOwner.End(MouseOwner.Kind.LeashHand);
        if(mouseOwner.Dragging is not (MouseOwner.Kind.LeashHand or MouseOwner.Kind.Elbow)) leashHands.Settle();
    }
}
