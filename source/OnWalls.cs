using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What a hoop and a dart board are like on a wall: without their stand, as high as they've been put.</summary>
internal static class OnWalls {
    internal static bool Hangs(Prop p) => p.Rig.Kind switch { "hoop" => p.Pose == BallShapes.Hung, "dartboard" => p.Pose == 1, _ => false };

    /// <summary>What there is of any prop to point at, its own axes, as big as it's made: on a wall there's nothing of its stand.</summary>
    internal static (Vector3 Least, Vector3 Most) Box(Prop p) {
        var b = p.Rig.Box;
        Vector3 least = new(b[0], b[1], b[2]), most = new(b[3], b[4], b[5]);
        if(!Hangs(p)) return (least, most);
        var hoop = p.Rig.Kind == "hoop";
        (least.Z, most.Y) = (hoop ? BallShapes.PoleFrom : BallShapes.BullHigh - BallShapes.BoardWide, hoop ? BallShapes.HangsOff : .01f);
        return (least, most);
    }
}
