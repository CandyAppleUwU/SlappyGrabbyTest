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
            var out_ = Bump(phase, .24f, .46f, .70f); b.Fingers(s, .22f, .8f).Arm(s, b.Shoulder(s) + In(w * arm, chest), In(new(1f, .15f, -.10f - .5f * out_), chest), In(new(.55f * out_ - .12f, .9f - .7f * out_, .15f + .5f * out_), chest), In(new(.35f + .3f * out_, -.35f * out_, .9f), chest));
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
            var sweep = MathF.Sin(t * .62f + .4f); b.Fingers(s, .45f).Arm(s, b.Shoulder(s) + new Vector3(x * (.58f + .20f * sweep), -.27f + .03f * MathF.Cos(t * .62f), .56f - .15f * sweep) * arm, new(x, -.55f, -.35f), new(x * (.35f + .25f * sweep), .02f, .9f), new(x * .30f * MathF.Cos(t * .62f), -1, 0));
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
            var reach = Ease(t * 3.4f); b.Fingers(s, .15f, .9f).Arm(s, b.Shoulder(s) + Vector3.Transform(Vector3.Lerp(new(x * .25f, -.85f, .30f), new(-x * .24f, .955f, .05f), reach) * b.ArmLong, chest), Vector3.Transform(new(x, .1f, .25f), chest), Vector3.Transform(new(-x * .10f, 1, 0), chest), Vector3.Transform(new Vector3(-x * .3f, 0, 1), chest));
        }
    }

    // ---- sat
    /// <summary>On a pool's side, legs over it and in the water, a hand either side of them. on: the top of it; sinks: how far their feet go down before there's a floor.</summary>
    public static void Edge(WholeStance b, float on, float floor, float time) {
        var back = WholeStance.X(-7 + 1.2f * MathF.Sin(time * 1.1f)); b.At(new(0, on + b.Sits, 0), WholeStance.X(-4)).Back(back, WholeStance.X(-2));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var swing = MathF.Sin(time * 1.35f + s * 2.1f); var knee = b.Hip(s) + new Vector3(x * .035f, -.03f, .995f) * b.Thigh; var ankle = knee + new Vector3(x * .02f, -.985f, .10f + .16f * swing) * b.Shin; ankle.Y = MathF.Max(ankle.Y, floor + b.Ankle);
            b.Leg(s, ankle, new(x * .06f, .8f, 1), WholeStance.X(18 + 12 * swing));
            var hand = new Vector3(x * (b.Broad + .17f * b.ArmLong), on + .018f, b.Hip(s).Z - .02f); b.Fingers(s, .5f).Arm(s, hand + new Vector3(0, .035f, -.045f) * b.ArmLong / .55f, new(x * .7f, 0, -1), new(x * .25f, -.12f, 1), -Vector3.UnitY);
        }
    }

    /// <summary>What there is under somebody who lies: how high (their own room), how far up their back is (radians: 0 flat), a pillow, how they've their arms and legs.</summary>
    public readonly record struct Bed(float High, float Back, float Pillow, int Way, float Arms);
    /// <summary>On a lounger, a mattress. The hips' joints over 0, 0; their feet ahead.</summary>
    public static void Lounges(WholeStance b, in Bed on, in LieLife life) {
        var breath = life.Breath; var up = on.Back * 180 / MathF.PI; var flat = up < 12; var way = ((on.Way % 4) + 4) % 4;
        if(flat && way == 3) { Front(b, on, life); return; }
        // (in: the ribs up and out, the shoulders with them; now and then over to one side a little)
        var roll = 3.2f * life.Shifts(1, 11, 2.6f); var pelvis = WholeStance.X(-90 + up * .72f - .9f * breath) * WholeStance.Z(-.4f * roll) * WholeStance.Y(1.6f * life.Shifts(2, 13, 2.4f)); var back = WholeStance.X(-90 + up + 2.6f * breath - 1) * WholeStance.Z(roll * .6f); var nod = way == 2 ? 26 : flat ? 12 + 60 * on.Pillow : 12;
        b.At(new(0, on.High + Mix(b.Lies, b.Sits, Math.Clamp(up / 60, 0, 1)), 0), pelvis).Back(back, WholeStance.X(-90 + up + nod + 3.5f * life.Shifts(3, 9, 1.5f) + .8f * breath) * WholeStance.Y(17 * life.Shifts(4, 6.5f, 1.2f)) * WholeStance.Z(5 * life.Shifts(5, 8.5f, 1.6f))).Shrugs(back, 1.5f + 4.5f * breath);
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var bent = way switch { 1 => s == 0, 2 => true, _ => false }; var leg = b.LegLong; var heel = on.High + .042f * leg / .85f; var hip = b.Hip(s);
            // (a knee that's up leans in and out, its foot is drawn up and let go of; one that's down is bent a little at times, its foot falls out, wags)
            if(bent) { var ankle = new Vector3(hip.X + x * .02f, on.High + b.Ankle, hip.Z + ((way == 2 ? .60f : .66f) + .045f * life.Shifts(6 + s, 12, 1.9f)) * leg); b.Leg(s, ankle, new(x * ((way == 2 ? .10f : .22f) + .26f * life.Shifts(8 + s, 7.5f, 1.8f)), 1, .1f), WholeStance.X(6 + MathF.Max(0, 9 * life.Wags(20 + s)))); }
            else {
                var draws = MathF.Max(0, life.Shifts(10 + s, 14, 2.4f)); var ankle = new Vector3(hip.X + x * (.070f + .044f * life.Shifts(12 + s, 10, 1.7f)) * leg, heel, 0); var long_ = (.988f - .055f * draws) * leg; ankle.Z = hip.Z + MathF.Sqrt(MathF.Max(0, long_ * long_ - MathF.Pow(hip.Y - heel, 2)));
                b.Leg(s, ankle, new(x * (.48f + .42f * life.Shifts(14 + s, 8, 1.6f)), 1, .1f), Quaternion.Identity); b.Foot(s, 30 + 8 * life.Shifts(16 + s, 5.5f, .9f) + 9 * life.Wags(20 + s));
            }
            if(way == 1) {   // (both hands behind the head)
                Behind(b, s, back, breath, life);
            } else if(way == 2 && (s == 1 || flat)) {   // (on their belly)
                var belly = (b.Hip(0) + b.Hip(1)) / 2 + Vector3.Transform(new Vector3(.012f * life.Shifts(18, 10, 1.5f), .215f, .114f + .012f * breath) * b.ArmLong / .55f, pelvis); Over(b, s, belly, Vector3.Transform(Vector3.UnitX, pelvis), Vector3.Transform(Vector3.UnitZ, pelvis), Vector3.Transform(new(0, -.12f, 0), pelvis), Vector3.Transform(new(x, -.2f, -.35f), back));
            }
            else if(on.Arms > 0) { var rest = b.Shoulder(s) + Vector3.Transform(new Vector3(x * .20f, -.62f, .50f) * b.ArmLong, back); rest.Y = on.High + on.Arms + .02f; b.Fingers(s, .7f).Arm(s, rest, new(x * .7f, -.6f, -.8f), new(x * .06f, -.05f, 1), -Vector3.UnitY); }
            else { var beside = new Vector3(b.Hip(s).X + x * (.24f + .035f * life.Shifts(18 + s, 10, 1.6f)) * b.ArmLong / .55f, on.High + .035f, b.Hip(s).Z + (.06f + .02f * s + .03f * life.Shifts(22 + s, 12, 1.8f))); b.Fingers(s, .6f).Arm(s, beside, new(x, .1f, -.4f), new(x * (.20f + .12f * life.Shifts(24 + s, 9, 1.4f)), -.03f, 1), -Vector3.UnitY); }
        }
    }
    /// <summary>On their front, up on their elbows a little, chin on their hands, heels in the air.</summary>
    private static void Front(WholeStance b, in Bed on, in LieLife life) {
        // (their head where it would be on their back: turned round)
        var breath = life.Breath; var by = WholeStance.Y(180); Vector3 R(float x, float y, float z) => new(-x, y, -z); var pelvis = by * WholeStance.X(88) * WholeStance.Y(2.2f * life.Shifts(1, 11, 2.4f)); var chest = by * WholeStance.X(67.5f - 2.4f * breath); b.At(new(0, on.High + b.Lies * .95f, 0), pelvis).Back(chest, by * WholeStance.X(4 + 5 * life.Shifts(3, 8, 1.4f) - 1.2f * breath) * WholeStance.Z(6 * life.Shifts(4, 7, 1.3f)) * WholeStance.Y(6 * life.Shifts(5, 9.5f, 1.5f))).Shrugs(chest, 1 + 3 * breath);
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var kicks = .5f + .5f * life.Shifts(6, 9, 2f); var swing = kicks * MathF.Max(0, MathF.Sin(life.Time * 2.1f + s * 2.6f)) + .25f * MathF.Max(0, life.Shifts(8 + s, 7, 1.5f)); var knee = b.Hip(s) + R(x * .04f, -.05f, -.995f) * b.Thigh; knee.Y = on.High + .055f * b.LegLong; var ankle = knee + R(x * .05f * life.Shifts(10 + s, 8, 1.6f), .93f - .26f * swing, -.18f - .50f * swing) * b.Shin;
            b.Leg(s, ankle, R(x * .1f, -1, -.4f), Quaternion.Identity); b.Foot(s, 42 + 10 * life.Shifts(12 + s, 5, .9f));
            // (the chin on the backs of them)
            var chin = b.HeadAt + R(0, -.086f, .070f) * (b.ArmLong / .55f); Over(b, s, chin, R(1, 0, 0), Vector3.UnitY, R(0, 0, .18f), R(x * .8f, -1, .1f));
        }
    }

    /// <summary>In a ring: their bottom in the hole, their back laid on the tube behind them, their knees over the one in front, the calves down along it. One that's a good deal too big for that: sat up on the back of it, their legs down in the hole.</summary>
    /// <param name="over">How high its top is over the water; hole: how wide (half); out_: how far its outer edge is; apart: what their knees go round, if there's a head there.</param>
    public static void Ring(WholeStance b, float water, float over, float hole, float out_, float apart, int way, in LieLife life) {
        var tube = (out_ - hole) / 2; var round = (out_ + hole) / 2; var core = new Vector2(round, water + over - tube); var top = water + over; var leg = b.LegLong; var breath = life.Breath; way = ((way % 4) + 4) % 4;
        if(hole > RingFits * leg) { Perched(b, top, round, hole, way, life); return; }
        // (the knees just over the front of it, the hips as far behind them as the thighs are long, hung a little way down the hole)
        var hips = new Vector2(0, top - .105f * leg / .81f); var knees = top + .105f * leg / .81f; hips.X = round - .01f - MathF.Sqrt(MathF.Max(b.Thigh * b.Thigh * .985f - (knees - hips.Y) * (knees - hips.Y), .01f));
        // (back till it lies on the tube behind: that round, and as much again as a back's thick)
        var need = tube + .104f * leg / .81f; var to = new Vector2(-round, core.Y) - hips; var lean = 24f; for(var deg = 24f; deg <= 62; deg += 1) { var (sin, cos) = MathF.SinCos(deg * MathF.PI / 180); if(-to.X * sin + to.Y * cos < 0 || MathF.Abs(to.X * cos + to.Y * sin) >= need) lean = deg; else break; }
        lean -= 1.2f * breath - 1.5f * MathF.Sin(life.Time * .9f) * .5f; var back = WholeStance.X(-lean) * WholeStance.Z(2.6f * life.Shifts(1, 10, 2.4f));
        b.At(new(0, hips.Y, hips.X), WholeStance.X(-lean * .86f) * WholeStance.Y(2 * life.Shifts(2, 12, 2.2f))).Back(back, WholeStance.X(-lean + (way == 1 ? 22 : 34) + 5 * life.Shifts(3, 8, 1.4f)) * WholeStance.Y(18 * life.Shifts(4, 6.5f, 1.2f)) * WholeStance.Z(5 * life.Shifts(5, 9, 1.5f))).Shrugs(back, 1 + 4 * breath);
        for(var s = 0; s < 2; s++) {
            // (the calf down along the round of it: never nearer to its middle than that and half a calf; it swings up off that now and then)
            var x = WholeStance.Way(s); var side = MathF.Max((.125f + .045f * life.Shifts(8 + s, 8, 1.7f)) * leg, apart + (.018f + .018f * life.Shifts(8 + s, 8, 1.7f)) * leg); var knee = new Vector2(round - .01f, knees); var d = core - knee; var along = MathF.Atan2(d.Y, d.X) + MathF.Asin(Math.Clamp((tube + .050f * leg / .81f) / d.Length(), 0, 1));
            along += .05f + .09f * MathF.Max(0, life.Shifts(6 + s, 9, 2)) + .16f * MathF.Max(0, life.Wags(20 + s)); var (sin, cos) = MathF.SinCos(along); var ankle = new Vector3(x * (side + .02f * leg), knee.Y + sin * b.Shin, knee.X + cos * b.Shin);
            b.Leg(s, ankle, new(x * (.14f + .26f * life.Shifts(14 + s, 7.5f, 1.7f)), 1, -.1f), Quaternion.Identity); b.Foot(s, 26 + 8 * life.Shifts(12 + s, 5.5f, .9f) + 7 * life.Wags(20 + s));
            if(way == 1) { Behind(b, s, back, breath, life); continue; }
            // (an arm out along the top of it, bent a little; the other way one hand lies on their thigh)
            if(way == 2 && s == 0) { var hip = b.Hip(s); var lies = Vector3.Lerp(hip, new Vector3(x * side, knee.Y, knee.X), .60f) + new Vector3(-x * .015f, .092f, 0) * leg / .81f; b.Arm(s, lies, new(x * .9f, .2f, -.7f), new(-x * .20f, -.10f, 1), -Vector3.UnitY); continue; }
            var turn = (84 + 6 * life.Shifts(18 + s, 9, 1.6f)) * MathF.PI / 180; var at = new Vector3(x * MathF.Sin(turn) * round, top + .030f, -MathF.Cos(turn) * round); var from = b.Shoulder(s); var way_ = at - from; if(way_.Length() > b.ArmLong * .97f) at = from + way_ * (b.ArmLong * .97f / way_.Length()); at.Y = MathF.Max(at.Y, top + .030f);
            b.Arm(s, at, Rests(b, s, at, MathF.Max(top + .055f, at.Y + (from.Y - at.Y) * .42f)), new(x * .55f, -.05f, 1), -Vector3.UnitY);
        }
    }
    /// <summary>The way an elbow goes to come to rest at that height, out and back from them: where the round it can be on, between the shoulder and the hand, is that high.</summary>
    private static Vector3 Rests(WholeStance b, int s, Vector3 hand, float high) {
        var from = b.Shoulder(s); var far = MathF.Max(Vector3.Distance(from, hand), .01f); var on = (hand - from) / far; var along = (far * far + b.UpperArm * b.UpperArm - b.LowerArm * b.LowerArm) / (2 * far); var round = MathF.Sqrt(MathF.Max(b.UpperArm * b.UpperArm - along * along, 1e-6f));
        var up = Vector3.UnitY - on * on.Y; if(up.LengthSquared() < .01f) return new(WholeStance.Way(s), 0, -.5f); up = Vector3.Normalize(up); var out_ = Vector3.Cross(on, up); if(Vector3.Dot(out_, new(WholeStance.Way(s) * .6f, 0, -.8f)) < 0) out_ = -out_;
        var cos = Math.Clamp((high - from.Y - on.Y * along) / (round * up.Y), -1, 1); return up * cos + out_ * MathF.Sqrt(1 - cos * cos);
    }
    private const float RingFits = .365f;                   // (the hole, of how long their legs are: wider, and they'd fall through between the two sides of it)
    // ---- hands together: one over the other, never through it
    private static void Behind(WholeStance b, int s, Quaternion back, float breath, in LieLife life) {
        var x = WholeStance.Way(s); var opens = .10f * breath + .12f * life.Shifts(18 + s, 9.5f, 1.8f); var middle = b.HeadAt + Vector3.Transform(new Vector3(0, .040f, -.070f) * b.ArmLong / .55f, back);
        Over(b, s, middle, Vector3.Transform(Vector3.UnitX, back), Vector3.Transform(-Vector3.UnitZ, back), Vector3.Transform(new(0, .22f, 0), back), Vector3.Transform(new(x, .35f, .22f - opens), back));
    }
    /// <summary>A hand laid with its palm on something, its fingers to the other side, the other one's over it: there (the middle between them), left: to their left, away: off what it lies on.</summary>
    private static void Over(WholeStance b, int s, Vector3 middle, Vector3 left, Vector3 away, Vector3 tips, Vector3 elbow) {
        var x = WholeStance.Way(s); var k = b.ArmLong / .55f; b.Fingers(s, s == 0 ? .40f : .22f, .15f).Arm(s, middle + (left * (x * .098f) + away * (s == 0 ? .016f : .050f)) * k, elbow, left * -x + tips - away * (s == 0 ? .02f : .03f), -away);
    }
    private static void Perched(WholeStance b, float top, float round, float hole, int way, in LieLife life) {
        var leg = b.LegLong; var breath = life.Breath; var sway = MathF.Sin(life.Time * .9f); var back = WholeStance.X(-9 + 1.2f * sway + 1.6f * breath) * WholeStance.Z(2.4f * life.Shifts(1, 10, 2.4f)); var hipsZ = MathF.Min(-round + .05f, .10f * leg - hole);
        b.At(new(0, top + b.Sits * .92f, hipsZ), WholeStance.X(-7) * WholeStance.Y(2 * life.Shifts(2, 12, 2.2f))).Back(back, WholeStance.X(-2 + 5 * life.Shifts(3, 8, 1.4f)) * WholeStance.Y(18 * life.Shifts(4, 6.5f, 1.2f)) * WholeStance.Z(4 * life.Shifts(5, 9, 1.5f))).Shrugs(back, 1 + 4 * breath);
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var kick = MathF.Sin(life.Time * 1.2f + s * 1.9f) * (.55f + .45f * life.Shifts(6, 9, 2)); var hip = b.Hip(s); var knee = hip + new Vector3(x * (.05f + .02f * life.Shifts(8 + s, 8, 1.7f)), -.03f, .99f) * b.Thigh; var ankle = knee + new Vector3(x * .02f, -.93f, MathF.Max(.16f, (-hole + .10f * leg - knee.Z) / b.Shin) + .14f * kick) * b.Shin;
            b.Leg(s, ankle, new(x * .10f, 1, .7f), Quaternion.Identity); b.Foot(s, 22 + 10 * kick + 6 * life.Wags(20 + s));
            if(way == 1) { Behind(b, s, back, breath, life); continue; }
            var lap = way == 2; var hand = lap ? knee + new Vector3(-x * .02f, .075f, -.14f * leg) : new Vector3(x * (b.Broad + .20f * b.ArmLong), top + .035f, hipsZ - .04f - .02f * life.Shifts(18 + s, 9, 1.6f));
            b.Arm(s, hand, new(x * .8f, -.1f, -.8f), lap ? new(-x * .15f, -.10f, 1) : new(x * .55f, -.10f, .9f), -Vector3.UnitY);
        }
    }

    // ---- down on it, and up again
    /// <summary>Sat on its edge, about to lie down or to get up: looking away from it, their feet on what's under them (or hanging down, if that's too far). edge: where, turned: which way they look (degrees; 0: the way their feet are to go).</summary>
    public static void OnEdge(WholeStance b, Vector3 edge, float turned, float floor) {
        var face = WholeStance.Y(turned); b.At(edge + Vector3.UnitY * b.Sits, face * WholeStance.X(6)).Back(face * WholeStance.X(13), face * WholeStance.X(14));
        for(var s = 0; s < 2; s++) {
            var x = WholeStance.Way(s); var hip = b.Hip(s); var ankle = hip + Vector3.Transform(new Vector3(x * .035f, 0, .93f) * b.Thigh, face); ankle.Y = MathF.Max(floor + b.Ankle, hip.Y - .985f * b.Shin); b.Leg(s, ankle, Vector3.Transform(new(x * .10f, .9f, 1), face), face);
            var hand = edge + Vector3.Transform(new Vector3(x * (b.Broad + .16f * b.ArmLong), .045f, -.10f), face); b.Arm(s, hand, Vector3.Transform(new(x * .7f, .1f, -1), face), Vector3.Transform(new(x * .55f, -.10f, .8f), face), -Vector3.UnitY);
        }
    }
    /// <summary>How far they've sat down on its edge by then, and how far they're over from that to how they lie (0 to 1: up on their feet to lying). First the one, then the other.</summary>
    public static (float Sat, float Lies) Downs(float t) => (Ease(t / .50f), Ease((t - .42f) / .58f));
}
