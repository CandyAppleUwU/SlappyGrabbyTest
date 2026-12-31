using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Where somebody's wrists are as they're drawn, and which way their forearms come to them.</summary>
internal static unsafe class Wrists {
    /// <summary>Both, a little up the arm from the joint: where something goes round them, as they're drawn (Customize+ turns an arm once it's posed). False: they aren't there. (size: how big they are)</summary>
    internal static bool Of(nint who, Span<Vector3> wrist, Span<Vector3> along, out float size) {
        size = 1; var pose = Skeletons.Pose(who, out _); if(pose == null || !Root(who, out var rootAt, out var rootTurn, out var rootScale)) return false; size = rootScale.Y; var body = HandBody(who);
        for(var s = 0; s < 2; s++) {
            var e = SideName[s]; int te = BoneIndex(body, pose, "j_te_" + e), fore = BoneIndex(body, pose, "j_ude_b_" + e); if(te < 0 || fore < 0 || te >= pose->ModelPose.Length || fore >= pose->ModelPose.Length) return false;
            var seen = BodyFor(who).Legs; var known = seen.Known(renderFrame - 1) && seen.Has(te) && seen.Has(fore);
            Vector3 At(int bone) { var t = pose->ModelPose.Data[bone].Translation; var at = new Vector3(t.X, t.Y, t.Z); if(known && seen.DrawnAt(bone) - seen.LeftAt(bone) is var off && off.LengthSquared() < .25f) at += off; return rootAt + Vector3.Transform(at * rootScale, rootTurn); }
            wrist[s] = At(te); along[s] = SafeNormal(wrist[s] - At(fore), -Vector3.UnitY); wrist[s] -= along[s] * (.016f * rootScale.Y);
        }
        return true;
    }
    /// <summary>How far that hand is drawn from where it was posed (the world's metres), a frame ago. None: not known.</summary>
    internal static Vector3 Off(nint who, int side) {
        var pose = Skeletons.Pose(who, out _); if(pose == null || !Root(who, out _, out var rootTurn, out var rootScale)) return default; var body = HandBody(who); var te = BoneIndex(body, pose, "j_te_" + SideName[side]); var seen = BodyFor(who).Legs;
        if(!seen.Known(renderFrame - 1) || !seen.Has(te)) return default; var off = Vector3.Transform((seen.DrawnAt(te) - seen.LeftAt(te)) * rootScale, rootTurn); return off.LengthSquared() < .12f ? off : default;
    }
}
