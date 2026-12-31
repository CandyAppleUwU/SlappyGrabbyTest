using System.Numerics;
using GrabbySlappy;

namespace SlappyProps;

/// <summary>From one way a body is to another with every bone as long as it is: each turned on what it hangs on. (Each joint straight to where it's to be: legs grew short on the way, and came apart at the knee)</summary>
public static class BoneBlend {
    /// <summary>One of them, that far.</summary>
    /// <param name="up">What it hangs on, as that's been put already; upA, upB: as that was in either.</param>
    public static RaceBone On(in RaceBone up, in RaceBone upA, in RaceBone upB, in RaceBone a, in RaceBone b, float t) {
        var (backA, backB) = (Quaternion.Inverse(upA.Turn), Quaternion.Inverse(upB.Turn));
        var at = Vector3.Lerp(Vector3.Transform(a.At - upA.At, backA), Vector3.Transform(b.At - upB.At, backB), t);
        return new(up.At + Vector3.Transform(at, up.Turn), Quaternion.Normalize(up.Turn * RaceSeat.Mid(Quaternion.Normalize(backA * a.Turn), Quaternion.Normalize(backB * b.Turn), t)));
    }
    /// <summary>What one hangs on, of those that are said anything of. Under 0: nothing.</summary>
    public static int Holder(int[] parents, bool[] own, int bone) { var p = parents[bone]; while(p >= 0 && !own[p]) p = parents[p]; return p; }
    /// <summary>All of them. own: which are said anything of; the rest as in b.</summary>
    public static void Between(int[] parents, bool[] own, RaceBone[] a, RaceBone[] b, RaceBone[] into, float t) {
        for(var i = 0; i < parents.Length; i++) {
            // (on the nearest one that's said anything of: there's a bone between a knee and its foot that isn't)
            var p = Holder(parents, own, i);
            into[i] = !own[i] ? b[i] : p >= 0 ? On(into[p], a[p], b[p], a[i], b[i], t) : new(Vector3.Lerp(a[i].At, b[i].At, t), RaceSeat.Mid(a[i].Turn, b[i].Turn, t));
        }
    }
}
