using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What bursts as it hits something: a tomato, all red; a snowball, in a puff. Drops and flecks of the air's, gone in a few seconds; nothing sticks to anybody.</summary>
internal sealed class Splats(SmokeAir air) {
    /// <summary>One that bursts, however softly it lands, once it's been thrown.</summary>
    internal static bool Bursts(string type) => type is "rp_tomato" or "rp_snowball";
    internal const float Hard = 1.4f;                      // (metres a second)

    /// <summary>In its own colours (Dyes: as it's coloured).</summary>
    internal void Burst(string type, string dyes, Vector3 at, Vector3 out_, Vector3 went, float size) {
        var snow = type == "rp_snowball"; Vector3 skin = PropDyes.RpDyeAt(dyes, 0), inside = PropDyes.RpDyeAt(dyes, 1);
        float snowy = Colour(skin * .96f), red = Colour(skin * .80f), flesh = Colour(Vector3.Lerp(skin, inside, .25f)), pip = Colour(inside);
        out_ = out_.LengthSquared() > .01f ? Vector3.Normalize(out_) : Vector3.UnitY; var along = went - out_ * Vector3.Dot(went, out_); var fast = MathF.Min(went.Length(), 12);
        // (off what it's hit, and on the way it was going)
        Vector3 Way(float wide) { var side = new Vector3(air.Some(-1, 1), air.Some(-1, 1), air.Some(-1, 1)); side -= out_ * Vector3.Dot(side, out_); return out_ * air.Some(.25f, 1) + side * wide; }
        for(var i = 0; i < (snow ? 40 : 64) && air.Room(60); i++) {
            var big = i % 4 == 0; var tint = snow ? snowy : i % 9 == 0 ? pip : i % 3 == 0 ? flesh : red;
            air.Add(new SmokeAir.Puff { At = at + out_ * (.014f * size), Go = Way(1.2f) * air.Some(.5f, 1.5f + .17f * fast) + along * .16f, Life = air.Some(.5f, 1.1f), From = (big ? air.Some(.0075f, .0140f) : air.Some(.0028f, .0065f)) * size, To = .0015f * size, Thick = 1.4f, Grow = 1, Stretch = 1, Light = snow ? 1.15f : 1, Rise = -9.8f, Drag = .5f, Hot = 5, Own = tint });
        }
        // (what sticks where it hit, thick in the middle, thinner out; it runs down a little and goes. Of snow less, and not for long)
        for(var i = 0; i < (snow ? 14 : 46) && air.Room(60); i++) {
            var way = Way(1); way -= out_ * Vector3.Dot(way, out_); way = way.LengthSquared() > 1e-6f ? Vector3.Normalize(way) : Vector3.Zero; var far = MathF.Pow(air.Some(0, 1), .8f);
            air.Add(new SmokeAir.Puff { At = at + out_ * (.004f * size) + way * ((snow ? .055f : .145f) * far * size), Go = new(0, -air.Some(.006f, .030f) * (1 - MathF.Abs(out_.Y)), 0), Life = snow ? air.Some(1.2f, 2.6f) : air.Some(3.0f, 6.5f), From = ((snow ? .0255f : .0310f) - (snow ? .0185f : .0225f) * far) * air.Some(.55f, 1) * size, To = .003f * size, Thick = 1.5f, Grow = 1.6f, Stretch = 1, Light = snow ? 1.12f : 1, Drag = 3, Hot = 5, Own = snow ? snowy : i % 4 == 0 ? flesh : i % 11 == 0 ? pip : red });
        }
        // powder
        if(snow) for(var i = 0; i < 9 && air.Room(60); i++) air.Add(new SmokeAir.Puff { At = at + out_ * .02f, Go = Way(.8f) * air.Some(.15f, .55f), Life = air.Some(.5f, 1.1f), From = .030f * size, To = air.Some(.10f, .19f) * size, Thick = .34f, Grow = .7f, Turn = air.Some(-3, 3), Spin = air.Some(-.6f, .6f), Own = air.Some(0, 60), Stretch = 1, Light = 1.25f, Rise = -.10f, Drag = 2.4f, Sway = .02f, Tile = 8 + air.Chance.Next(4) });
    }
    private static float Colour(Vector3 of) => Aftertouch.Render.EffectSprite.Colour(of);
}
