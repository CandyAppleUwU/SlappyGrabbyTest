using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>How quick the spot a hand lies on goes about, seen from its owner's body, and whether that's too quick for an arm that's worked out beside the frame.</summary>
internal struct SpotPace {
    private const float Quick = .4f, PulledBy = .015f, PulledRound = .12f;   // (metres a second; metres; radians)
    private Vector3 was;
    private float? going;   // (metres a second, eased. None: not seen yet)

    /// <summary>Every frame: where it is, in metres from its owner's root.</summary>
    /// <param name="moved">It's another spot than in the last frame: no pace to tell from that.</param>
    internal void Goes(Vector3 at, bool moved, float dt) {
        var pace = going ?? 0;
        if(going != null && !moved && dt > 1e-4f) pace += (MathF.Min(Vector3.Distance(at, was) / dt, 5) - pace) * (1 - MathF.Exp(-7 * dt));
        (was, going) = (at, pace);
    }

    /// <summary>A breast or a cheek that's pulled, or anybody who moves that much. The measured arm slides after the spot, and only as far round as its joints
    /// like: at two pulls a second the hand was a forearm's length off. The plain way is on it in every frame.</summary>
    internal readonly bool TooQuick(HandHold hold) {
        if(hold.Releasing || hold.DpsRest) return false;
        if(going > Quick) return true;
        return ZoneDef.All[hold.Zone].Kind is ZoneKind.Breasts or ZoneKind.Butt && bodies.TryGetValue(hold.Actor, out var body) && body.Springs[hold.Zone] is { Held: true } pulled &&
            (pulled.OffsetTarget.Length() > PulledBy || pulled.TurnTarget.Length() > PulledRound);
    }
}
