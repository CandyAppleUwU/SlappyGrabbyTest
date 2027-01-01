using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>Hands on somebody in a carry, or of somebody in one: put off till that has the bodies where they're going to be, as with a mouth or a phone.</summary>
// (Posed with the other hands they went to where the one carried would stand, and the carry put the arms back after them: you couldn't grab at all)
internal sealed class CarryHands(Scene scene, HandPoser handPoser, MouthHands mouthHands, SkinNow skinNow, Perf perf) {
    private readonly record struct Waiting(nint Who, HandSlots Set, bool Local, bool Cheap);
    private readonly List<Waiting> waiting = new();

    internal void Forget() => waiting.Clear();

    /// <summary>True: not posed now.</summary>
    internal bool Wait(nint who, HandSlots set, bool local, bool cheap) {
        if(scene.Carries.Count == 0 || !Concerns(who, set)) return false;
        waiting.Add(new(who, set, local, cheap));
        return true;
    }

    private bool Concerns(nint who, HandSlots set) {
        var moved = scene.Carries.Moves(who);
        foreach(var h in set) if(h is { Leash: false } && (moved || h.Actor != who && scene.Carries.Moves(h.Actor))) return true;
        return false;
    }

    /// <summary>(The carry has posed them) the hands, on the bodies as they are now.</summary>
    internal void Apply() {
        if(waiting.Count == 0) return;
        using var lent = Spare.List(out List<nint> followed);
        foreach(var one in waiting) {
            if(!ObjectAlive(one.Who) || mouthHands.Wait(one.Who, one.Set, one.Local, followed, one.Cheap)) continue;
            // (read as they are from here on, not as they were drawn last frame)
            BodyFor(one.Who).FinalFrame = renderFrame;
            skinNow.Forget(one.Who);
            foreach(var h in one.Set) if(h != null && h.Actor != one.Who && ObjectAlive(h.Actor)) { BodyFor(h.Actor).FinalFrame = renderFrame; skinNow.Forget(h.Actor); }
            using(perf.Time("hands: after the carry")) handPoser.ApplyHandSet(one.Who, one.Set, one.Local, followed, false, true, one.Cheap);
        }
        waiting.Clear();
        foreach(var who in followed) { RecordPre(who); Follow(who); }
    }
}
