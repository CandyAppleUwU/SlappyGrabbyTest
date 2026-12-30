using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What a ride is heard of: rolling, a push with the foot, a jump, the landing, a bicycle's freewheel.</summary>
internal sealed class RideSounds(GameParts parts, GameHub games) : Game(parts, games) {
    private const float Far = 16;

    internal void Gets(nint who, Rides.Rider r) => PlaySound(r.Shape.Kind == RideKind.Bike ? "rp_bike_bell" : "rp_board_down", r.At.At, .30f, Far, who);

    /// <summary>(The UI, every frame) what's to be heard now: over and over, a piece a little longer than the time to the next.</summary>
    internal void Step(nint who, Rides.Rider r, float dt) {
        if(r.Motion is not { } m || r.W < .9f) return;
        var at = r.At.At; var fast = MathF.Min(m.Speed / 9, 1); var kind = r.Shape.Kind;
        if(m.Now.Pops) PlaySound(kind == RideKind.Skateboard ? "rp_board_pop" : "rp_ride_hop", at, .42f, Far, who);
        if(m.Now.Lands) PlaySound(kind == RideKind.Skateboard ? "rp_board_land" : "rp_ride_land", at, .30f + .30f * m.Hard, Far, who);
        if(m.Now.Pushes) PlaySound("rp_foot_push", at, .26f, Far, who);
        if((r.Rolls -= dt) <= 0 && m.Speed > .5f && m.Up < .3f) { r.Rolls = .46f; PlaySound(kind switch { RideKind.Skateboard => "rp_board_roll", RideKind.Bike => "rp_bike_roll", _ => "rp_scooter_roll" }, at, (kind == RideKind.Skateboard ? .34f : .20f) * (.35f + .65f * fast), Far, who); }
        if((r.Hums -= dt) <= 0 && m.Speed > .8f) { r.Hums = .46f; if(kind == RideKind.Scooter) PlaySound("rp_scooter_hum", at, .16f + .14f * fast, Far, who); else if(kind == RideKind.Bike && m.Effort < .05f && MathF.Abs(m.Thrust) < 2 && m.Rushes < .1f && m.Coasts) PlaySound("rp_bike_wheel", at, .12f + .10f * fast, Far, who); }
    }
}
