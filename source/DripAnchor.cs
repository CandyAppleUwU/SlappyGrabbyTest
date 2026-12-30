using System.Numerics;

namespace GrabbySlappy;

/// <summary>Keeps a hanging drip on the skin when the tip bone changes scale or rotation.</summary>
internal sealed class DripAnchor {
    private Rig? rig;
    private uint owner;
    private int index, posedFrame = -1, measuredFrame = -1;
    private Vector3 posedScale, scaleRatio;
    private Quaternion posedRotation, rotationDelta;

    // The existing tip correction moves the joint. Only the offset from the joint to the skin needs adjusting here.
    internal Vector3 Offset(int frame, uint who, Rig skeleton, int bone, Vector3 local, Vector3 size, Quaternion rotation) {
        var canReuse = who != 0 && who == owner && skeleton == rig && index == bone && measuredFrame == frame - 1;
        (posedFrame, owner, rig, index) = (frame, who, skeleton, bone);
        (posedScale, posedRotation) = (size, rotation);
        measuredFrame = -1;
        var raw = Vector3.Transform(local * size, rotation);
        if(!canReuse) return raw;
        var drawn = Vector3.Transform(local * size * scaleRatio, rotation * rotationDelta);
        return Vector3.DistanceSquared(raw, drawn) <= TipPointMost * TipPointMost ? drawn : raw;
    }

    internal unsafe void Drawn(nint actor) {
        if(posedFrame != renderFrame || owner == 0 || owner != Presence.Number(actor)) return;
        var pose = Pose(actor, out _);
        if(pose == null || pose->ModelInSync == 0 || rig != Skeletons.Of(pose) || !PeekModel(pose, index, out var bone)) return;
        Measure(ToVector(bone.Scale), TurnOf(bone));
    }

    private void Measure(Vector3 size, Quaternion rotation) {
        // A hidden bone can have zero scale. Skip the sample until it is visible again.
        static bool ValidRatio(float n) => n is >= 0.01f and <= 100f;
        static bool UnitRotation(Quaternion q) => q.LengthSquared() is > 0.99f and < 1.01f;
        var ratio = size / posedScale;
        if(!ValidRatio(ratio.X) || !ValidRatio(ratio.Y) || !ValidRatio(ratio.Z)) return;
        if(!UnitRotation(posedRotation) || !UnitRotation(rotation)) return;
        scaleRatio = ratio;
        rotationDelta = Quaternion.Normalize(Quaternion.Conjugate(posedRotation) * rotation);
        measuredFrame = posedFrame;
    }
}
