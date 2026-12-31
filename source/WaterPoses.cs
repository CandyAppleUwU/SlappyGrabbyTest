using System;
using System.Numerics;

namespace SlappyProps;

/// <summary>What somebody does in a pool, on a float, on their way in: where all of them is for it. (Their own room: y up from where they stand, z ahead, x left; water: how high it is there)</summary>
public static class WaterPoses {
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static float Mix(float a, float b, float t) => a + (b - a) * t;
    /// <summary>From one key to the next, the last back to the first: when each is, 0 to 1 of a round.</summary>
    private static Vector3 Keys(float t, ReadOnlySpan<(float At, Vector3 Is)> keys) {
        t -= MathF.Floor(t); for(var i = 0; i < keys.Length; i++) { var next = i + 1 < keys.Length ? keys[i + 1] : (At: 1 + keys[0].At, keys[0].Is); if(t >= keys[i].At && t < next.At) return Vector3.Lerp(keys[i].Is, next.Is, Ease((t - keys[i].At) / (next.At - keys[i].At))); }
        return keys[0].Is;
    }
    private static float Bump(float t, float from, float top, float to) { t -= MathF.Floor(t); return t < from || t > to ? 0 : t < top ? Ease((t - from) / (top - from)) : 1 - Ease((t - top) / (to - top)); }

    /// <summary>Breaststroke. phase: 1 for each stroke.</summary>
    public static void Swims(WholeStance b, float water, float phase) {
        // (reached out and gliding; the arms out and round; the head up for a breath, heels drawn up; a kick, the arms shot ahead)
        var pull = Bump(phase, .26f, .58f, .92f); var tilt = 80 - 15 * pull; var pelvis = WholeStance.X(tilt + 3); var chest = WholeStance.X(tilt - 9 - 9 * pull);
        b.At(new(0, water - .135f * b.HipsHigh - .012f * MathF.Sin(phase * MathF.Tau), -.20f * b.HipsHigh), pelvis).Back(chest, WholeStance.X(MathF.Max(tilt - 46 - 26 * pull, 6)));
        var arm = b.ArmLong; var leg = b.LegLong;
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); Vector3 In(Vector3 own, Quaternion by) => Vector3.Transform(own with { X = own.X * x }, by);
            // (of the arm's length: out to the side, on past the head, down)
            var w = Keys(phase, [(0, new(-.22f, .96f, .10f)), (.24f, new(-.20f, .97f, .12f)), (.44f, new(.55f, .62f, .30f)), (.60f, new(.42f, .02f, .52f)), (.72f, new(-.20f, .10f, .52f)), (.90f, new(-.22f, .84f, .20f))]);
            var out_ = Bump(phase, .24f, .46f, .70f); b.Arm(s, b.Shoulder(s) + In(w * arm, chest), In(new(1f, .15f, -.10f - .5f * out_), chest), In(new(.55f * out_ - .12f, .9f - .7f * out_, .15f + .5f * out_), chest), In(new(.35f + .3f * out_, -.35f * out_, .9f), chest));
            var a = Keys(phase, [(0, new(.02f, -.985f, .02f)), (.46f, new(.03f, -.975f, .05f)), (.66f, new(.16f, -.50f, -.14f)), (.76f, new(.36f, -.60f, -.10f)), (.87f, new(.24f, -.90f, -.02f)), (.96f, new(.03f, -.985f, .02f))]);
            var draws = Bump(phase, .46f, .70f, .92f); b.Leg(s, b.Hip(s) + In(a * leg, pelvis), In(new(.25f + 1.1f * draws, 0, 1), pelvis), default(Quaternion) with { W = 1 }); b.Foot(s, Mix(62, -8, Bump(phase, .50f, .70f, .90f)));
        }
    }

    /// <summary>Upright, kept up by their legs going round and their hands on the water.</summary>
    public static void Treads(WholeStance b, float water, float time) {
        var t = time * 4.1f; var chest = WholeStance.X(5 + 1.5f * MathF.Sin(t * .5f)); b.At(new(0, water - b.Shoulders - .035f * b.HipsHigh + .010f * MathF.Sin(t), .02f), WholeStance.X(-4)).Back(chest, WholeStance.X(-3));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var (sin, cos) = MathF.SinCos(t + (s == 0 ? 0 : MathF.PI)); var leg = b.LegLong; var arm = b.ArmLong;
            b.Leg(s, b.Hip(s) + new Vector3(x * (.16f + .11f * cos) * leg, (-.74f + .10f * sin) * leg, (.14f + .15f * sin) * leg), new(x * .75f, .1f, 1), WholeStance.X(28 + 14 * cos));
            var sweep = MathF.Sin(t * .62f + .4f); b.Arm(s, b.Shoulder(s) + new Vector3(x * (.58f + .20f * sweep), -.27f + .03f * MathF.Cos(t * .62f), .56f - .15f * sweep) * arm, new(x, -.55f, -.35f), new(x * (.35f + .25f * sweep), .02f, .9f), new(x * .30f * MathF.Cos(t * .62f), -1, 0));
        }
    }

    /// <summary>On their back on the water, arms out, hardly moving. head: how far up it is, for whoever lies on something with a pillow.</summary>
    public static void Floats(WholeStance b, float water, float time) {
        var by = WholeStance.X(-85); var slow = MathF.Sin(time * .8f); b.At(new(0, water - .040f * b.HipsHigh + .006f * slow, .10f * b.HipsHigh), by).Back(WholeStance.X(-88 - 2 * slow), WholeStance.X(-76 + 2 * slow));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var kick = MathF.Sin(time * 1.5f + (s == 0 ? 0 : MathF.PI)); var leg = b.LegLong;
            b.Leg(s, b.Hip(s) + Vector3.Transform(new Vector3(x * .15f, -.965f, .02f + .035f * kick) * leg, by), Vector3.Transform(new(x * .25f, 0, 1), by), Quaternion.Identity); b.Foot(s, 40 + 9 * kick);
            var sway = MathF.Sin(time * .55f + 1 + s * .7f); b.Arm(s, b.Shoulder(s) + Vector3.Transform(new Vector3(x * .84f, (-.42f + .10f * sway), .02f) * b.ArmLong, by), Vector3.Transform(new(x * .3f, -.6f, -.7f), by), Vector3.Transform(new(x * .85f, -.4f, .12f), by), Vector3.Transform(new Vector3(0, -.15f, 1), by));
        }
    }

    // ---- on their way in, or out: 0 to 1
    /// <summary>Over the side: hands on top of it, up, legs tucked through between them, down the other way. first, last: how high their root is before and after; top: the side's top, straight ahead of them; way: which way over it.</summary>
    public static void Vaults(WholeStance b, float first, float last, Vector3 top, Vector3 way, float t) {
        way = way.LengthSquared() > .01f ? Vector3.Normalize(way) : Vector3.UnitZ; var along = Vector3.Cross(Vector3.UnitY, way); var face = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z));
        var over = Math.Max(top.Y + .27f * b.LegLong, Math.Max(first, last) + b.HipsHigh * .9f); var rise = Ease((t - .06f) / .36f); var fall = MathF.Pow(Math.Clamp((t - .56f) / .44f, 0, 1), 1.7f); var from = first + b.HipsHigh * (1 - .10f * MathF.Sin(MathF.PI * Math.Clamp(t / .14f, 0, 1)));
        var tuck = Ease((t - .14f) / .24f) * (1 - Ease((t - .60f) / .28f)); var lean = 42 * Ease(t / .26f) * (1 - Ease((t - .48f) / .34f)); var pass = Ease((t - .30f) / .26f);
        b.At(new(0, Mix(Mix(from, over, rise), last + b.HipsHigh, fall), 0), face * WholeStance.X(lean * .55f)).Back(face * WholeStance.X(lean), face * WholeStance.X(lean * .25f));
        for(var s = 0; s < 2; s++) {
            // (under them and behind while they go up, ahead of them once they're over it)
            var x = WholeStance.Way(s); var leg = b.LegLong; var free = new Vector3(x * .07f, -.985f, s == 0 ? .06f : -.04f); var small = Vector3.Lerp(new(x * .11f, -.40f, -.20f), new(x * .10f, -.30f, .34f), pass); b.Leg(s, b.Hip(s) + Vector3.Transform(Vector3.Lerp(free, small, tuck) * leg, face), Vector3.Transform(new(x * .25f, .5f, 1), face), WholeStance.X(24 * tuck) * face);
            // (as far as their arms go)
            var on = top + along * (x * .30f * b.Broad / .118f) - b.Shoulder(s); var on_ = Ease(t / .16f) * (1 - Ease((t - .60f) / .16f)) * (1 - Ease((on.Length() / b.ArmLong - 1.02f) / .35f)); var rest = Vector3.Transform(new Vector3(x * .42f, -.62f, .42f) * b.ArmLong, face); var goal = Vector3.Lerp(rest, on, on_); if(goal.Length() > b.ArmLong * .985f) goal *= b.ArmLong * .985f / goal.Length();
            b.Arm(s, b.Shoulder(s) + goal, Vector3.Transform(new(x * .9f, .1f, -.6f), face), Vector3.Lerp(Vector3.Transform(new(x * .2f, -.5f, 1), face), way * .9f + along * (x * .35f), on_), Vector3.Lerp(Vector3.Transform(new(-x * .4f, -1, 0), face), -Vector3.UnitY, on_));
        }
    }
    /// <summary>Knees hugged, over once a little, into the water like a stone. spins: how far round, degrees.</summary>
    public static void Bombs(WholeStance b, float up, float t) {
        // (off the ground with the arms up, then all of them round their knees)
        var hug = Ease((t - .12f) / .28f) * (1 - .55f * Ease((t - .93f) / .07f)); var by = WholeStance.X(Mix(8, -26, Ease(t * 1.2f)) + 10 * hug); var chest = by * WholeStance.X(44 * hug);
        b.At(new(0, up + b.HipsHigh, 0), by).Back(chest, by * WholeStance.X(34 * hug));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var leg = b.LegLong; var open = new Vector3(x * .08f, -.98f, s == 0 ? .10f : -.12f) * leg; var tight = new Vector3(x * .09f, -.24f, .36f) * leg;
            b.Leg(s, b.Hip(s) + Vector3.Transform(Vector3.Lerp(open, tight, hug), by), Vector3.Transform(new(x * .12f, 1, .9f), by), by * WholeStance.X(28));
            var high = new Vector3(x * .30f, .80f, .34f) * b.ArmLong; var knees = b.Hip(s) + Vector3.Transform(new Vector3(-x * .02f, .02f, .60f) * leg, by) - b.Shoulder(s); var goal = Vector3.Lerp(Vector3.Transform(high, by), knees, hug);
            b.Arm(s, b.Shoulder(s) + goal, Vector3.Transform(new(x, -.35f, -.1f), by), Vector3.Transform(new(-x, -.25f, .15f), by), Vector3.Transform(new(0, -.3f, -1), by));
        }
    }
    /// <summary>Head first, flat enough for water that's no deeper than that.</summary>
    public static void Dives(WholeStance b, float up, float t) {
        var over = Mix(12, 122, Ease((t - .06f) / .74f)) - 38 * Ease((t - .82f) / .18f); var by = WholeStance.X(over); var pike = MathF.Sin(MathF.PI * Math.Clamp((t - .05f) / .6f, 0, 1)); var chest = WholeStance.X(over + 26 * pike);
        b.At(new(0, up + b.HipsHigh, 0), by).Back(chest, chest * WholeStance.X(-4 + 14 * pike));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); b.Leg(s, b.Hip(s) + Vector3.Transform(new Vector3(x * .02f, -.988f, -.03f * pike) * b.LegLong, by), Vector3.Transform(new(0, 0, 1), by), Quaternion.Identity); b.Foot(s, 25 + 40 * Ease(t * 3));
            var reach = Ease(t * 3.4f); b.Arm(s, b.Shoulder(s) + Vector3.Transform(Vector3.Lerp(new(x * .25f, -.85f, .30f), new(-x * .24f, .955f, .05f), reach) * b.ArmLong, chest), Vector3.Transform(new(x, .1f, .25f), chest), Vector3.Transform(new(-x * .10f, 1, 0), chest), Vector3.Transform(new Vector3(-x * .3f, 0, 1), chest));
        }
    }

    // ---- sat
    /// <summary>On a pool's side, legs over it and in the water, a hand either side of them. on: the top of it; sinks: how far their feet go down before there's a floor.</summary>
    public static void Edge(WholeStance b, float on, float floor, float time) {
        var back = WholeStance.X(-7 + 1.2f * MathF.Sin(time * 1.1f)); b.At(new(0, on + b.Sits, 0), WholeStance.X(-4)).Back(back, WholeStance.X(-2));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var swing = MathF.Sin(time * 1.35f + s * 2.1f); var knee = b.Hip(s) + new Vector3(x * .035f, -.03f, .995f) * b.Thigh; var ankle = knee + new Vector3(x * .02f, -.985f, .10f + .16f * swing) * b.Shin; ankle.Y = MathF.Max(ankle.Y, floor + b.Ankle);
            b.Leg(s, ankle, new(x * .06f, .8f, 1), WholeStance.X(18 + 12 * swing));
            var hand = new Vector3(x * (b.Broad + .17f * b.ArmLong), on + .018f, b.Hip(s).Z - .02f); b.Arm(s, hand + new Vector3(0, .035f, -.045f) * b.ArmLong / .55f, new(x * .7f, 0, -1), new(x * .25f, -.12f, 1), -Vector3.UnitY);
        }
    }

    /// <summary>What there is under somebody who lies: how high (their own room), how far up their back is (radians: 0 flat), a pillow, how they've their arms and legs.</summary>
    public readonly record struct Bed(float High, float Back, float Pillow, int Way, float Arms);
    /// <summary>On a lounger, a mattress. The hips' joints over 0, 0; their feet ahead.</summary>
    public static void Lounges(WholeStance b, in Bed on, float time) {
        var breath = MathF.Sin(time * 1.25f); var up = on.Back * 180 / MathF.PI; var flat = up < 12; var way = ((on.Way % 4) + 4) % 4;
        if(flat && way == 3) { Front(b, on, time); return; }
        var pelvis = WholeStance.X(-90 + up * .72f); var back = WholeStance.X(-90 + up + 1.0f * breath); var nod = way == 2 ? 26 : flat ? 12 + 60 * on.Pillow : 12;
        b.At(new(0, on.High + Mix(b.Lies, b.Sits, Math.Clamp(up / 60, 0, 1)), 0), pelvis).Back(back, WholeStance.X(-90 + up + nod + .6f * breath));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var bent = way switch { 1 => s == 0, 2 => true, _ => false }; var leg = b.LegLong; var heel = on.High + .042f * leg / .85f;
            if(bent) { var ankle = new Vector3(b.Hip(s).X + x * .02f, on.High + b.Ankle, b.Hip(s).Z + (way == 2 ? .60f : .66f) * leg); b.Leg(s, ankle, new(x * (way == 2 ? .10f : .22f), 1, .1f), WholeStance.X(6)); }
            else { var ankle = new Vector3(b.Hip(s).X + x * (.055f + .012f * MathF.Sin(time * .4f + s)) * leg, heel, 0); ankle.Z = b.Hip(s).Z + MathF.Sqrt(MathF.Max(0, .988f * .988f * leg * leg - MathF.Pow(b.Hip(s).Y - heel, 2))); b.Leg(s, ankle, new(x * .45f, 1, .1f), Quaternion.Identity); b.Foot(s, 30 + 3 * MathF.Sin(time * .7f + s * 2)); }
            if(way == 1) {   // (both hands behind the head)
                var behind = b.HeadAt + Vector3.Transform(new Vector3(x * .055f, .045f, -.075f) * b.ArmLong / .55f, back); b.Arm(s, behind, Vector3.Transform(new(x, .35f, .22f), back), Vector3.Transform(new(-x, .25f, -.1f), back), Vector3.Transform(new(0, .1f, 1), back));
            } else if(way == 2 && s == 1 || way == 2 && flat) { var belly = b.Hip(s) + Vector3.Transform(new Vector3(-x * .10f, .30f, .215f) * b.ArmLong / .55f, pelvis); b.Arm(s, belly, Vector3.Transform(new(x, -.2f, -.35f), back), Vector3.Transform(new(-x, .15f, -.05f), back), Vector3.Transform(new(0, 0, -1), back)); }
            else if(on.Arms > 0) { var rest = b.Shoulder(s) + Vector3.Transform(new Vector3(x * .20f, -.62f, .50f) * b.ArmLong, back); rest.Y = on.High + on.Arms + .02f; b.Arm(s, rest, new(x * .7f, -.6f, -.8f), new(x * .06f, -.05f, 1), -Vector3.UnitY); }
            else { var beside = new Vector3(b.Hip(s).X + x * .24f * b.ArmLong / .55f, on.High + .035f, b.Hip(s).Z + (.06f + .02f * s)); b.Arm(s, beside, new(x, .1f, -.4f), new(x * .20f, -.03f, 1), -Vector3.UnitY); }
        }
    }
    /// <summary>On their front, up on their elbows a little, chin on their hands, heels in the air.</summary>
    private static void Front(WholeStance b, in Bed on, float time) {
        // (their head where it would be on their back: turned round)
        var by = WholeStance.Y(180); Vector3 R(float x, float y, float z) => new(-x, y, -z); var pelvis = by * WholeStance.X(88); var chest = by * WholeStance.X(66 + .8f * MathF.Sin(time * 1.2f)); b.At(new(0, on.High + b.Lies * .95f, 0), pelvis).Back(chest, by * WholeStance.X(4 + 2 * MathF.Sin(time * .5f)));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var swing = MathF.Sin(time * 1.4f + s * 2.4f); var knee = b.Hip(s) + R(x * .04f, -.05f, -.995f) * b.Thigh; knee.Y = on.High + .055f * b.LegLong; var ankle = knee + R(0, .93f - .20f * MathF.Max(0, swing), -.18f - .32f * MathF.Max(0, swing)) * b.Shin;
            b.Leg(s, ankle, R(x * .1f, -1, -.4f), Quaternion.Identity); b.Foot(s, 42);
            var chin = b.HeadAt + R(x * .045f, -.055f, .075f) * (b.ArmLong / .55f); var at = b.Shoulder(s) + (chin - b.Shoulder(s)); b.Arm(s, at + R(x * .03f, -.05f, .01f) * (b.ArmLong / .55f), R(x * .5f, -1, .15f), R(-x * .55f, .55f, -.15f), R(-x * .1f, .75f, -.5f));
        }
    }

    /// <summary>In a ring: hung in the hole, knees over its front, arms along it. over: how high its top is over the water, hole: how wide (half), out: how far its outer edge is, apart: what their knees go round, if there's a head there.</summary>
    public static void Ring(WholeStance b, float water, float over, float hole, float out_, float apart, int way, float time) {
        var sway = MathF.Sin(time * .9f); var back = WholeStance.X(-48 + 1.5f * sway); b.At(new(0, water - .055f * b.HipsHigh / .9f, -hole * .30f), WholeStance.X(-52)).Back(back, WholeStance.X(way == 1 ? -44 : -30 + 2 * sway));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var kick = MathF.Sin(time * 1.2f + s * 1.9f); var knee = new Vector3(x * MathF.Max(.13f * b.LegLong, apart), water + over + .10f * b.LegLong, hole + (out_ - hole) * .55f); var ankle = knee + new Vector3(x * .02f, -.83f + .06f * kick, .42f + .10f * kick) * b.Shin; b.Leg(s, ankle, new(x * .12f, 1, .35f), Quaternion.Identity); b.Foot(s, 34 + 8 * kick);
            if(way == 1) { var behind = b.HeadAt + Vector3.Transform(new Vector3(x * .055f, .045f, -.075f) * b.ArmLong / .55f, back); b.Arm(s, behind, Vector3.Transform(new(x, .35f, .22f), back), Vector3.Transform(new(-x, .25f, -.1f), back), Vector3.Transform(new(0, .1f, 1), back)); continue; }
            var mid = (hole + out_) / 2; var trail = way == 2 && s == 0; var at = trail ? new Vector3(x * (out_ + .07f), water - .02f + .02f * sway, .10f) : new Vector3(x * mid * 1.0f, water + over + .030f, .12f + .03f * sway); b.Arm(s, at, new(x * .9f, -.2f, -.7f), trail ? new(x * .35f, -.75f, .5f) : new(x * .10f, -.06f, 1), -Vector3.UnitY);
        }
    }
}
