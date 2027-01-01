using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>(The bone update, once a carry has both bodies) hands and feet put where whoever they belong to has moved them.</summary>
internal sealed class CarryLimbs(Scene scene, CarryEdits edits, Func<nint, int> phoneSide, Action<nint, HashSet<int>> noteLowered) {
    private readonly Dictionary<(nint Who, int Part), MovedLimb> limbs = ByAddress.Map<(nint, int), MovedLimb>(k => k.Item1);
    private readonly HashSet<nint> first = ByAddress.Set();

    /// <summary>One of them as it was last posed: for its handle. (carrier: the hands that hold)</summary>
    internal MovedLimb? Of(nint who, bool carrier, int part) => limbs.TryGetValue((who, (carrier ? CarryEdits.Parts : 0) + part), out var limb) && limb.Fresh ? limb : null;

    /// <param name="only">Just whoever's in there: posed again since. Null: everybody.</param>
    internal void Apply(HashSet<nint>? only = null) {
        first.Clear();
        foreach(var c in scene.Carries) {
            if(c.Weight <= .001f) continue;
            if(scene.Carrier(c.Carrier) && first.Add(c.Carrier) && only?.Contains(c.Carrier) != false) Pose(c, true);
            if(scene.CarryMoved(c.Carried) && only?.Contains(c.Carried) != false) Pose(c, false);
        }
    }

    private unsafe void Pose(in CarryPair c, bool carrier) {
        var who = carrier ? c.Carrier : c.Carried;
        var pose = Skeletons.Pose(who, out _);
        if(pose == null || pose->ModelInSync == 0) return;
        var body = HandBody(who);
        var mine = edits.Mine(c, carrier) != null;
        using var lent = Spare.Set(out HashSet<int> touched);
        for(var part = 0; part < (carrier ? 2 : CarryEdits.Parts); part++) {
            var key = (who, (carrier ? CarryEdits.Parts : 0) + part);
            var want = phoneSide(who) == part ? SignEditData.None : edits.Of(c, carrier, part);   // (the phone's in that hand)
            if(!limbs.TryGetValue(key, out var limb)) {
                if(want.Nothing && !mine) continue;
                ByAddress.MakeRoom(limbs, 128, key);
                limbs[key] = limb = new();
            }
            limb.Pose(body, pose, part & 1, part >= 2, want, mine, c.Weight, touched);
        }
        if(touched.Count > 0) noteLowered(who, touched);
    }
}
