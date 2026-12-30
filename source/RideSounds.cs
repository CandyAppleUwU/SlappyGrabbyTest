using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What a ride is heard of: rolling, a push with the foot, a jump, the landing, a bicycle's freewheel. (A scooter's driving isn't: the user's wish)</summary>
internal sealed class RideSounds(GameParts parts, GameHub games) : Game(parts, games) {
    private const float Far = 8;                         // (metres: only close by)

    internal void Gets(nint who, Rides.Rider r) => PlaySound(r.Shape.Kind == RideKind.Bike ? "rp_bike_bell" : "rp_board_down", r.At.At, .15f, Far, who);

    /// <summary>(The UI, every frame) what's to be heard now. What rolls goes on in one piece, as loud as it's fast: never a clip begun anew.</summary>
    internal void Step(nint who, Rides.Rider r, float dt) {
        if(r.Motion is not { } m || r.W < .9f) return;
        var at = r.At.At; var kind = r.Shape.Kind;
        if(m.Now.Pops) PlaySound(kind == RideKind.Skateboard ? "rp_board_pop" : "rp_ride_hop", at, .20f, Far, who);
        if(m.Now.Lands) PlaySound(kind == RideKind.Skateboard ? "rp_board_land" : "rp_ride_land", at, .14f + .15f * m.Hard, Far, who);
        if(m.Now.Pushes) PlaySound("rp_foot_push", at, .11f, Far, who);
        if(kind == RideKind.Scooter) return;
        // (nothing in the air, hardly anything slow; softly in and out of both)
        var rolls = r.Rolls = Math.Clamp(r.Rolls + (MathF.Pow(Math.Clamp(m.Speed / 8, 0, 1.15f), .7f) * (1 - m.Up) - r.Rolls) * (1 - MathF.Exp(-dt * 9)), 0, 1.2f);
        if(rolls > .02f) its.Effects.Sounds(r.Item, kind == RideKind.Skateboard ? "rp_board_roll" : "rp_bike_roll", at, (kind == RideKind.Skateboard ? .15f : .085f) * rolls, Far, who);
        if(kind != RideKind.Bike) return;
        var coasts = r.Hums = Math.Clamp(r.Hums + ((m.Coasts && m.Up < .3f ? Math.Clamp(m.Speed / 5, 0, 1) : 0) - r.Hums) * (1 - MathF.Exp(-dt * 6)), 0, 1);
        if(coasts > .02f) its.Effects.Sounds(r.Item, "rp_bike_wheel", at, .05f * coasts, Far, who);
    }
}
