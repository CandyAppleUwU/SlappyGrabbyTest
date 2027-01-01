using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy.Tests;

// Hands of somebody in a carry, and on somebody in one (source/CarryHands.cs): on them where the carry has put both.
internal static unsafe partial class Program {
    /// <summary>One's hand on the other, both in a carry: how far the wrist is from the spot it holds, and from where it'd be without the carry waited for.</summary>
    private static (float Off, float Reach, bool Waited, bool Gone) Carried(int kind, bool carrier, int side, bool waits, string onto) {
        Around(fingers: true, legs: true);
        Begin(false);
        var (from, on) = carrier ? (0, 1) : (1, 0);
        h.Call("armsAhead.PrepareArmContact", people[on].Address);
        var hold = Hold(side, "Breasts", ("Actor", people[on].Address), ("NewArm", false));
        var set = Array.CreateInstance(Headless.Kind("HandHold")!, 2);
        set.SetValue(hold, side);
        Vector3 At(int who, string bone) {
            var p = model[who][Array.FindIndex(rig, b => b.Name == bone)].Translation;
            return (who == 0 ? MyPlace : World(new(0, 0, .5f))) + Vector3.Transform(new(p.X, p.Y, p.Z), who == 0 ? MyTurn : MyTurn * Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI));
        }
        var (s, spot, waited) = ("lr"[side], Vector3.Zero, true);
        for(var frame = 0; frame < 60; frame++) {
            Rest();
            Headless.Kind("Presence")!.GetMethod("Begin", Headless.Any)!.Invoke(null, ["test"]);
            h.Call("BoneUpdate");
            h["lastDt"] = h["lastDtReal"] = 1 / 60f;
            h.Going("Carries", "", [new object?[] { people[0].Address, people[1].Address, kind, 1f, 0f, 1f, false, Vector3.Zero, Quaternion.Identity, null }]);
            h["inBoneUpdate"] = true;
            var me = people[from].Address;
            if(frame > 0) {
                Headless.Set(hold, "SurfaceWorld", spot);
                Headless.Set(hold, "OutwardWorld", Vector3.Normalize(At(from, $"j_ude_a_{s}") - spot));
                if(waits) waited &= (bool)h.Call("liveHands.carryHands.Wait", me, set, true, false)!;
                else h.Call("handPoser.ApplyHandSet", me, set, true, new List<nint>(), false, false, false);
            }
            h.Call("carryFrame.Apply");
            h["inBoneUpdate"] = false;
            // (on that of the other one, or what's nearest to it in the arm's reach)
            var (shoulder, chest) = (At(from, $"j_ude_a_{s}"), At(on, onto));
            var far = Vector3.Distance(shoulder, chest);
            spot = shoulder + (chest - shoulder) / far * Math.Clamp(far - .1f, .25f, .42f);
        }
        h.Going("Carries", "");
        return (Vector3.Distance(At(from, $"j_te_{s}"), spot), Vector3.Distance(At(from, $"j_ude_a_{s}"), spot), waited, Headless.HandValue(hold, "Weight") is 0f);
    }

    /// <summary>A breast of whoever's carried, off their chest as it ends up: pulled by this much before the carry has them.</summary>
    private static Vector3 Pulled(int kind, float by) {
        Around(fingers: true, legs: true, breasts: true);
        Begin(false);
        int chest = Array.FindIndex(rig, b => b.Name == "j_sebo_c"), breast = Array.FindIndex(rig, b => b.Name == "j_mune_l");
        for(var frame = 0; frame < 20; frame++) {
            NewFrame();
            h.Going("Carries", "", [new object?[] { people[0].Address, people[1].Address, kind, 1f, 0f, 1f, false, Vector3.Zero, Quaternion.Identity, null }]);
            model[1][breast].Translation.Z += by;
            h["inBoneUpdate"] = true;
            h.Call("carryFrame.Apply");
            h["inBoneUpdate"] = false;
        }
        h.Going("Carries", "");
        var (at, turn, from) = (model[1][breast].Translation, model[1][chest].Rotation, model[1][chest].Translation);
        return Vector3.Transform(new Vector3(at.X - from.X, at.Y - from.Y, at.Z - from.Z), Quaternion.Inverse(new(turn.X, turn.Y, turn.Z, turn.W)));
    }

    private static void InACarry() {
        foreach(var kind in new[] { 0, 1, 3 }) {
            var off = Vector3.Distance(Pulled(kind, .04f), Pulled(kind, 0));
            Check($"way {kind}: what's pulled of whoever's carried stays pulled", MathF.Abs(off - .04f) < .004f, $"{off * 100:0.0} of 4 cm");
        }
        var (early, gone) = (0, 0);
        for(var kind = 0; kind < 15; kind++) foreach(var carrier in new[] { true, false }) for(var side = 0; side < 2; side++) {
            // (whoever's on the back of the one who carries: no arm goes round to their chest. Their knee then)
            var (now, old) = (Carried(kind, carrier, side, true, "j_sebo_c"), Carried(kind, carrier, side, false, "j_sebo_c"));
            var on = "chest";
            if(now.Off > .16f) { on = "knee"; var s = "lr"[side]; (now, old) = (Carried(kind, carrier, side, true, $"j_asi_b_{s}"), Carried(kind, carrier, side, false, $"j_asi_b_{s}")); }
            if(old.Off > .16f) early++;
            if(now.Gone) gone++;
            Check($"way {kind}: {(carrier ? "who carries" : "who's carried")} has their {(side == 0 ? "left" : "right")} hand on the other one", (now.Off < .16f || now.Gone) && now.Waited,
                $"the {on}, {now.Off * 100:0} cm from it, {now.Reach * 100:0} from the shoulder; {old.Off * 100:0} posed before the carry");
        }
        Check("...let go of only where no arm goes: behind them", gone < 9, gone);
        Check("...as they weren't, posed before the carry", early > 20, early);
    }
}
