using System.Numerics;

namespace GrabbySlappy;

/// <summary>How you and somebody are joined - by the hand, a leash, a carry, the tail - and taking hold again just so on the other side of a door.</summary>
internal sealed class TripTies(Holds holds, HandGrips handGrips, Leashes leashes, LeashCommands leashCommands, Carrying carrying, TailDrag tailDrag) {
    /// <summary>What you have of them. Holds: it's yours to take up again, not theirs.</summary>
    /// <param name="Hands">Your left, your right: which hand of theirs each has (its zone, -1: none).</param>
    internal sealed record Tied(TripTie Tie, bool Holds, int Left, int Right, LeashLine? Leash, int Slot, int Kind);

    private const float HandWithin = 2.2f, CarryWithin = 1.9f, LeashWithin = 4.5f;
    private HandSlots hands => holds.ActingNow.Hands;

    /// <summary>Null: they aren't joined to you in any way that has one of you walk after the other.</summary>
    internal Tied? With(RemotePlayer pair, nint self) {
        if(pair.Owner == 0) return null;
        if(carrying.Way(pair.Owner) is { } way) return new(TripTie.Carry, true, -1, -1, null, way.Slot, way.Kind);
        if(carrying.CarriesMe(pair)) return new(TripTie.Carry, false, -1, -1, null, 0, 0);
        if(leashes.LeashLineOf(pair.Owner) is { } line && !leashes.FreeFor(line)) return new(line.Balloon ? TripTie.Balloon : TripTie.Leash, true, -1, -1, line, 0, 0);
        foreach(var theirs in pair.Leashes.LeashLines)
            if(theirs.Actor == self && (pair.Leashes.LeashMode != 2 || theirs.Balloon)) return new(theirs.Balloon ? TripTie.Balloon : TripTie.Leash, false, -1, -1, null, 0, 0);
        if(tailDrag.Dragging(pair.Owner)) return new(TripTie.Tail, true, -1, -1, null, 0, 0);
        if(DragsMyTail(pair, self)) return new(TripTie.Tail, false, -1, -1, null, 0, 0);
        int left = HandOn(0, pair.Owner), right = HandOn(1, pair.Owner);
        return left >= 0 || right >= 0 || HoldsMyHandOnly(pair, self) ? new(TripTie.Hand, left >= 0 || right >= 0, left, right, null, 0, 0) : null;
    }

    private int HandOn(int side, nint who) => hands[side] is { Releasing: false } h && ZoneDef.All[h.Zone].Kind == ZoneKind.Hand && carrying.RealOf(h.Actor) == who ? h.Zone : -1;

    /// <summary>Taken hold of again, as it was: asked for like any other time, and it's their yes that counts. False: not from here, or not now.</summary>
    internal bool Again(Tied was, nint who, string ident, float off) {
        switch(was.Tie) {
            case TripTie.Hand: return off <= HandWithin && (Take(0, was.Left, who) | Take(1, was.Right, who));
            case TripTie.Carry: return off <= CarryWithin && carrying.Again(who, ident, was.Slot, was.Kind);
            case TripTie.Tail: return off <= HandWithin && tailDrag.Again(who);
            case TripTie.Leash or TripTie.Balloon when was.Leash is { } line && off <= LeashWithin:
                leashCommands.AttachLeash(who, line.Side, line.Skin, line.Balloon);
                if(leashes.LeashLineOf(who) is not { } now) return false;
                (now.Length, now.CuffFront, now.Crotch, now.SpotRest, now.SpotOut, now.NippleRest, now.NippleOut) = (line.Length, line.CuffFront, line.Crotch, line.SpotRest, line.SpotOut, line.NippleRest, line.NippleOut);
                return true;
            default: return false;
        }
    }

    private bool Take(int side, int zone, nint who) {
        if(zone < 0 || hands[side] is { Releasing: false } || !Root(who, out var at, out _, out _)) return false;
        var hold = HandHold.TakeHand(side, who, at, zone);
        hands.Take(side, hold);
        handGrips.StartGrip(hold, hold.Part.SurfaceWorld);
        return true;
    }

    /// <summary>How near somebody led by it comes by themselves.</summary>
    internal static float Beside(TripTie tie) => tie == TripTie.Tail ? .55f : 1.3f;
}
