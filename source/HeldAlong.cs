using System.Numerics;

namespace GrabbySlappy;

/// <summary>Hands go along with a body that's put somewhere else between two frames. What a hold knows of the world is looked up in the UI, a frame before: the hand
/// went for where the body was, or landed on whatever skin was there by then, and turned round after a body that had turned.</summary>
internal sealed class HeldAlong(Holds holds, Pairs pairs) {
    private const float Least = 1e-4f, Tells = .02f;     // (metres: less than this isn't worth it; from here on a hand that lands anew is told of in the log)
    private readonly (HandHold? Hold, int Spot)[] was = new (HandHold?, int)[2];

    /// <summary>(The bone update, before the hands) that body's been moved from there to there and turned round so much, the world's.</summary>
    internal void Goes(nint who, Vector3 from, Vector3 to, Quaternion turn) {
        var far = Vector3.Distance(from, to); if(!(far > Least || turn.W < 1 - 1e-7f) || !float.IsFinite(far)) return;
        var by = new Shift(from, to, turn);
        if(SelfActor() is { } me) { Along(who, me.Address, holds.ActingNow.Hands, by); if(LoggingOn && who == me.Address) Watch(holds.ActingNow.Hands, far); }
        foreach(var pair in pairs.All) if(pair.Owner != 0) Along(who, pair.Owner, pair.Hands, by);
    }

    private readonly record struct Shift(Vector3 From, Vector3 To, Quaternion Turn) {
        internal void Spot(ref Vector3 at) { if(at != Vector3.Zero) at = To + Vector3.Transform(at - From, Turn); }
        internal void Way(ref Vector3 way) => way = Vector3.Transform(way, Turn);
    }

    private void Along(nint who, nint owner, HandSlots set, in Shift by) {
        for(var side = 0; side < 2; side++) {
            if(set[side] is not { } hold) continue;
            // (whoever's held: the spots the hand's bound for)
            if(hold.Actor == who) {
                by.Spot(ref hold.Part.SurfaceWorld); by.Way(ref hold.Part.OutwardWorld); by.Way(ref hold.Part.UpWorld);
                by.Spot(ref hold.Grip.GripPointWorld); by.Way(ref hold.Grip.ShaftDirWorld); by.Way(ref hold.Grip.RestDirWorld); by.Spot(ref hold.Grip.ChainBase); by.Spot(ref hold.Grip.ChainTip); by.Spot(ref hold.Grip.FingerReachWorld);
                by.Spot(ref hold.Arm.TargetWorld); by.Way(ref hold.Spot.SpotLag); by.Way(ref hold.Spot.SpotLagSpeed); by.Way(ref hold.Spot.FacingFrom); by.Way(ref hold.Spot.AnchorFacing);
            }
        }
        if(owner == who) Moved(set, by.Turn, Vector3.Distance(by.From, by.To));
    }

    /// <summary>Whose hands these are, they've been moved so far and turned so much: which way a hand's turned, and where its arm is, is kept from frame to frame in the room they stand in, not on their body.</summary>
    internal void Moved(HandSlots set, Quaternion turn, float far) {
        if(!(far > Least || turn.W < 1 - 1e-7f)) return;
        for(var side = 0; side < 2; side++) {
            if(set[side] is not { } hold) continue;
            hold.Arm.SmoothFace = Vector3.Transform(hold.Arm.SmoothFace, turn); hold.Arm.SmoothFingers = Vector3.Transform(hold.Arm.SmoothFingers, turn);
            hold.Arm.Pole = Vector3.Transform(hold.Arm.Pole, turn); hold.Spot.RoundWayWas = Vector3.Transform(hold.Spot.RoundWayWas, turn); hold.Arm.Put.Moved(turn);
        }
    }

    /// <summary>For the log: a hand of yours that's found itself another spot while you went over.</summary>
    private void Watch(HandSlots set, float far) {
        for(var side = 0; side < 2; side++) {
            var hold = set[side]; var spot = hold == null ? -1 : hold.Spot.SurfMesh != null ? hold.Spot.SurfTri : hold.Spot.Anchor is { Length: > 0 } points ? points[0] : -1;
            if(far > Tells && hold != null && was[side].Hold == hold && was[side].Spot != spot && was[side].Spot >= 0)
                Log.Warning($"[hands] your {new OurText(SideName[side])} hand on {new OurText(ZoneDef.All[hold.Zone].Name)} landed anew while you went over ({far * 100:0} cm this frame): {was[side].Spot} to {spot}, by {new OurText(hold.Spot.LandedHow)}");
            was[side] = (hold, spot);
        }
    }
}
