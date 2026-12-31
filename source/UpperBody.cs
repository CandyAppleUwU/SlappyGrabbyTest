using System.Numerics;

namespace GrabbySlappy;

/// <summary>Where somebody's shoulders, neck and hips are just now (the world's), which way they face and lean; how big they are.</summary>
internal readonly record struct UpperBody(Vector3 Left, Vector3 Right, Vector3 Neck, Vector3 Ahead, Vector3 Up, Vector3 Hips, float Size) {
    /// <summary>Null: they aren't there, or have no such bones.</summary>
    internal static unsafe UpperBody? Of(nint who) {
        var pose = Skeletons.Pose(who, out _); if(pose == null || !Root(who, out var at, out var turn, out var scale)) return null; var body = HandBody(who);
        Vector3? One(string name) { var i = BoneIndex(body, pose, name); return i >= 0 && Read(pose, i, out var own, out _) ? at + Vector3.Transform(own * scale, turn) : null; }
        if(One("j_ude_a_l") is not { } l || One("j_ude_a_r") is not { } r || One("j_kubi") is not { } neck || One("j_kosi") is not { } hips) return null;
        var left = Vector3.Normalize(l - r); var up = Vector3.Normalize(neck - hips); return new(l, r, neck, Vector3.Normalize(Vector3.Cross(left, up)), up, hips, scale.Y);
    }
}
