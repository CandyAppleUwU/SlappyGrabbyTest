using System;
using System.Numerics;

namespace SlappyProps;

/// <summary>Where somebody gets on a lounger, a mattress, a ring: at which edge they sit down first, where they stand for that. In its own metres, seen from above: x across it, y along it, their feet to go to -y.</summary>
public static class LoungeSpots {
    private const float Inside = .13f, Before = .30f;       // (how far in from its edge they sit; how far off it they stand)

    /// <summary>The edge that's nearest to whoever stands there: either side of it; a ring's front.</summary>
    /// <returns>Where on it; which way they look as they sit there (degrees round from how they'll lie, to their left).</returns>
    public static (Vector2 At, float Turned) Edge(PropRig rig, int seat, Vector3 from) {
        var s = rig.Sits[Math.Clamp(seat, 0, rig.Sits.Length - 1)]; var box = rig.Box; var half = box.Length >= 6 ? (box[3] - box[0]) / 2 : .35f;
        if(rig.Garden?.Carries == "ring") return (new(s[0], (box.Length >= 6 ? MathF.Max(box[1], -.70f) : -.55f) + Inside), 0);
        // (for two: each at their own side. A round one isn't as wide further up)
        var side = MathF.Abs(s[0]) > .2f ? MathF.Sign(s[0]) : from.X < 0 ? -1 : 1; if(rig.Sits.Length > 1) half *= .90f;
        return (new(side * (half - Inside), s[1]), side * 90);
    }
    /// <summary>Where to walk next to get there: round it, not over it.</summary>
    public static Vector2 Way(PropRig rig, int seat, Vector3 from, float metres) {
        var to = Stand(rig, seat, from, metres).At; var box = rig.Box; if(box.Length < 6) return to; var beside = (box[3] - box[0]) / 2 + .12f / MathF.Max(metres, .1f); var past = beside + .20f / MathF.Max(metres, .1f); var side = from.X < 0 ? -1 : 1;
        if(rig.Garden?.Carries != "ring") return MathF.Abs(from.X) < beside && MathF.Abs(from.X - to.X) > .05f ? new(to.X, from.Y) : to;
        // (a ring's got on from its front)
        return from.Y < to.Y + .20f ? to : MathF.Abs(from.X) < beside ? new(side * past, from.Y) : new(from.X, to.Y);
    }
    /// <summary>Where they stand, their back to it; which way they look.</summary>
    /// <param name="metres">How big it is: they stand as far off a small one.</param>
    public static (Vector2 At, Vector2 Looks) Stand(PropRig rig, int seat, Vector3 from, float metres) {
        var (at, turned) = Edge(rig, seat, from); var looks = turned == 0 ? -Vector2.UnitY : new Vector2(MathF.Sign(turned), 0); return (at + looks * (Inside + Before / MathF.Max(metres, .1f)), looks);
    }
}
