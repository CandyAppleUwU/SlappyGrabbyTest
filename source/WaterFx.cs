using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>What water does that's stirred: drops thrown up, a spray, what runs off somebody who's wet. All of it the air's (SmokeAir), gone in a second or two.</summary>
internal sealed class WaterFx(GameParts its) {
    /// <summary>The game's own: used instead of what's made here wherever it has one.</summary>
    internal GameEffects Theirs { get; } = new(its.Own);
    private static readonly float Drop = Aftertouch.Render.EffectSprite.Colour(new(.80f, .92f, .98f));
    internal static float Some(float from, float to) => from + (to - from) * Random.Shared.NextSingle();
    private const float Far = 26;

    /// <summary>Somebody lands in it. hard: 1 a cannonball, .3 let down into it. wide: how big they are.</summary>
    internal void Splash(Vector3 at, Vector3 way, float hard, float wide) {
        if(!Seen(at)) return;
        // (a cannonball: the big one, and somebody landing in it as well)
        if(Theirs.Works) { Theirs.Show(hard > .4f ? "water_in1f" : "foot_splash0f", at, Some(-3, 3), wide * (.75f + .65f * hard)); if(hard > .8f) Theirs.Show("foot_splash0f", at, Some(-3, 3), wide * 1.3f); return; }
        var n = (int)(26 + 110 * hard);
        // (a crown of drops, most of it up and out, some of it on the way they came; then what hangs in the air)
        for(var i = 0; i < n; i++) {
            var (sin, cos) = MathF.SinCos(Some(0, MathF.Tau)); var out_ = new Vector3(cos, 0, sin); var up = Some(.35f, 1) * (1.3f + 2.6f * hard); var big = i % 5 == 0;
            Puff(at + out_ * (wide * Some(.08f, .30f)), out_ * Some(.25f, 1.35f) * (.5f + .9f * hard) + Vector3.UnitY * up + way * Some(0, .5f), Some(.35f, .95f), (big ? Some(.010f, .020f) : Some(.0035f, .0085f)) * (.7f + .4f * hard));
        }
        for(var i = 0; i < 4 + (int)(16 * hard); i++) {
            var (sin, cos) = MathF.SinCos(Some(0, MathF.Tau)); var out_ = new Vector3(cos, 0, sin);
            its.Effects.Puff(new SmokeAir.Puff { At = at + out_ * (wide * Some(.05f, .28f)) + Vector3.UnitY * .03f, Go = out_ * Some(.15f, .75f) + Vector3.UnitY * Some(.5f, 1.7f) * (.4f + .8f * hard), Life = Some(.35f, .85f), From = .06f * wide, To = Some(.16f, .34f) * wide * (.6f + .6f * hard), Thick = Some(.16f, .34f), Grow = .7f, Turn = Some(-3, 3), Spin = Some(-.6f, .6f), Own = Some(0, 60), Stretch = Some(1, 1.4f), Light = 1.25f, Rise = -3.2f, Drag = 1.6f, Tile = 8 + Random.Shared.Next(4) });
        }
    }
    /// <summary>Somebody comes up out of it.</summary>
    internal void Leaves(Vector3 at, float size) { if(Seen(at)) Theirs.Show("water_out1f", at, Some(-3, 3), .8f * size); }
    /// <summary>Rings on it, round somebody who swims that way.</summary>
    internal void Rings(Vector3 at, float yaw, float size) { if(Seen(at)) Theirs.Show("foot_swim0f", at, yaw, .55f * size, 2.5f); }
    /// <summary>A handful thrown that way.</summary>
    internal void Thrown(Vector3 at, Vector3 way, float size) {
        if(!Seen(at)) return;
        for(var i = 0; i < 34; i++) Puff(at + new Vector3(Some(-.10f, .10f), 0, Some(-.10f, .10f)) * size, way * Some(1.4f, 3.4f) * size + new Vector3(Some(-.5f, .5f), Some(.7f, 2.0f), Some(-.5f, .5f)) * size, Some(.4f, .8f), (i % 4 == 0 ? Some(.008f, .014f) : Some(.003f, .007f)) * size);
    }
    /// <summary>One drop off somebody, or off what's wet.</summary>
    internal void Drips(Vector3 at, float size) { if(Seen(at)) Puff(at, new(Some(-.04f, .04f), 0, Some(-.04f, .04f)), Some(.30f, .50f), Some(.0022f, .0042f) * size); }
    /// <summary>A stroke, a hand through it: a little thrown up.</summary>
    internal void Stirs(Vector3 at, Vector3 way, float much) { if(!Seen(at)) return; for(var i = 0; i < (int)(3 + 7 * much); i++) Puff(at + new Vector3(Some(-.05f, .05f), .01f, Some(-.05f, .05f)), way * Some(.1f, .5f) + new Vector3(Some(-.3f, .3f), Some(.35f, 1.0f), Some(-.3f, .3f)), Some(.18f, .40f), Some(.0025f, .0065f)); }

    /// <summary>Steam, or what comes off hot stones: a slow wide veil. thick: of a usual puff.</summary>
    internal void Steam(Vector3 at, Vector3 go, float from, float to, float life, float thick) =>
        its.Effects.Puff(new SmokeAir.Puff { At = at, Go = go, Life = life, From = from, To = to, Thick = thick, Grow = .8f, Turn = Some(-3, 3), Spin = Some(-.15f, .15f), Own = Some(0, 60), Stretch = Some(1, 1.5f), Light = 1.10f, Rise = .02f, Drag = 1.1f, Sway = .06f, Tile = 8 + Random.Shared.Next(4) });

    private static bool Seen(Vector3 at) => CameraPosition(out var eye) && Vector3.DistanceSquared(eye, at) < Far * Far;
    private void Puff(Vector3 at, Vector3 go, float life, float size) => its.Effects.Puff(new SmokeAir.Puff { At = at, Go = go, Life = life, From = size, To = size * .6f, Thick = 1.3f, Grow = 1, Stretch = 1, Light = 1.05f, Rise = -9.8f, Drag = .35f, Hot = 5, Own = Drop });
}
