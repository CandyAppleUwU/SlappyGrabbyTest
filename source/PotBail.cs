using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A pot's bail: up while it's carried by it, over to the side once the pot's put down.</summary>
internal static class PotBail {
    private const float Down = 1.36f;

    internal static void Set(RpItem item, float dt) {
        if(item.DrinkParts is not { } parts) return;
        var bone = (int)item.P.Rig.Bail[0]; var pin = new Vector3(0, 0, item.P.Rig.Bail[1]);
        // (it falls over by itself: quick at the end)
        item.StrawBy += ((item.P.Placed ? 1 : 0) - item.StrawBy) * (1 - MathF.Exp(-dt * (item.P.Placed ? 7 : 12)));
        var by = Down * item.StrawBy * item.StrawBy;
        parts[bone] = Part.Map(pin, pin, Quaternion.CreateFromAxisAngle(Vector3.UnitX, by), Vector3.One);
    }
}
