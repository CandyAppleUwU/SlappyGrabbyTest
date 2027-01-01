using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Sat on something of ours your keys don't get you up, and they don't take you out of a pool: there's a button for that. In the water you go where you like, as far as its side.</summary>
internal sealed class SeatStays(GameParts parts, GameHub games) : Game(parts, games) {
    private const float Side = .38f, Slows = .8f, Tugs = .5f, Says = 6;   // (metres from a pool's side you're held at, and from where on it's slower; seconds of pulling till you're told, and till you're told again)
    private double since = -1, said = -99;

    private bool Sat => config.Enabled && Games.Around.Seats.Settled;
    private bool OnEdge => config.Enabled && Games.Around.Swimmers is { You: not null, Mine: SwimWay.Edge, Leaves: false };
    /// <summary>You're on something, or in the water: no jumping either.</summary>
    internal bool On => Sat || config.Enabled && Games.Around.Swimmers is { You: not null, Leaves: false };

    /// <summary>(The game's asked which way you walk) True: nowhere.</summary>
    internal bool Holds(ref float left, ref float forward, ref float turn) {
        if(Sat || OnEdge) { Told(MathF.Abs(left) + MathF.Abs(forward) > .2f, Sat ? "You're sat down. Use its button to get up." : "Use Get out to leave the pool."); (left, forward, turn) = (0, 0, 0); return true; }
        if(!On || SelfActor() is not { } me || Games.Around.Swimmers.You is not { } you || Games.Around.Pools.Of(you.Pool) is not { } pool || MathF.Abs(left) + MathF.Abs(forward) < .01f) { since = -1; return false; }
        // (which way that is in the world, and how much of it goes out over the side: that much is taken off)
        var from = Walker.HeadsBy(me); var (sin, cos) = MathF.SinCos(from); var way = new Vector3(sin * forward + cos * left, 0, cos * forward - sin * left);
        var stays = Kept(pool, me.Position, way); Told(stays != way && stays.Length() < way.Length() * .5f, "Use Get out to leave the pool."); if(stays == way) return false;
        (forward, left) = (stays.X * sin + stays.Z * cos, stays.X * cos - stays.Z * sin); return false;
    }

    /// <summary>A way to go in there that doesn't go out over its side: slower and slower toward that, along it as ever. (At full speed toward it they'd be taken for somebody about to get out: Swimmers)</summary>
    internal static Vector3 Kept(in Pools.Pool pool, Vector3 at, Vector3 way) {
        for(var i = 0; i < 2; i++) {
            var own = pool.In(at + (way.LengthSquared() > 1e-6f ? Vector3.Normalize(way) * .05f : default)); var spot = new Vector2(own.X, own.Y); var left = Math.Clamp((-pool.Shape.Off(spot) * pool.Size - Side) / Slows, 0, 1); if(left >= 1) return way;
            var out_ = pool.Way(pool.Shape.Out(spot)) with { Y = 0 }; if(out_.LengthSquared() < 1e-6f) return way; out_ = Vector3.Normalize(out_); var much = Vector3.Dot(way, out_); if(much <= 0) return way; way -= out_ * (much * (1 - left)); if(left > 0) return way;
        }
        return way;
    }
    private void Told(bool tugs, string what) {
        var now = RpClock; if(!tugs) { since = -1; return; } if(since < 0) since = now; else if(now - since > Tugs && now - said > Says) { said = now; rpSaid = what; }
    }
}
