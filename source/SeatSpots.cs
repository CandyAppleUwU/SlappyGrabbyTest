using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How somebody's on a seat. The numbers are told to pairs.</summary>
internal enum SeatWay : byte { In, Rim, Lap }
/// <summary>An arm on a tub's rim: how far it's turned in off it, radians, away from whoever sits next; how far round half of the way to them was.</summary>
internal struct SeatArm { internal float Turned, Room; }

/// <summary>What somebody has moved themselves by on their seat: to their left, up, ahead (metres), round (radians).</summary>
internal readonly record struct SeatNudge(float Left, float Up, float Ahead, float Turn) {
    internal const float Side = .6f, Low = -1.2f, High = 1f;   // (as deep as a big tub goes: an older version takes no more than .4 down)
    internal const float Dry = -.4f;                       // (...on a chair, whose foot is the ground)
    internal bool Any => MathF.Abs(Left) + MathF.Abs(Up) + MathF.Abs(Ahead) + MathF.Abs(Turn) > .004f;
    /// <summary>As far as it goes, and nothing that's no number.</summary>
    internal SeatNudge Fair() => new(Within(Left, -Side, Side), Within(Up, Low, High), Within(Ahead, -Side, Side), Within(Turn, -MathF.PI, MathF.PI));
    private static float Within(float v, float least, float most) => float.IsFinite(v) ? Math.Clamp(v, least, most) : 0;
}

/// <summary>Where somebody sits, in the seat's own metres: the point under their hips, which way they look (round its middle), what's under their feet, how high the cushion under them is, how big they are to it.</summary>
internal readonly record struct SeatPlace(Vector3 Spot, float Looks, float Floor, float Boost, float Big = 1) {
    internal static SeatPlace Between(in SeatPlace a, in SeatPlace b, float t) =>
        new(Vector3.Lerp(a.Spot, b.Spot, t), a.Looks + MathF.IEEERemainder(b.Looks - a.Looks, MathF.Tau) * t, a.Floor + (b.Floor - a.Floor) * t, a.Boost + (b.Boost - a.Boost) * t, b.Big);
    internal Vector3 Ahead { get { var (sin, cos) = MathF.SinCos(Looks); return new(cos, sin, 0); } }
}

/// <summary>Works out where on a chair or in a tub somebody of that size goes.</summary>
internal static class SeatSpots {
    private const float Back = .145f, Shoulders = .125f;   // (a back that thick before a tub's side; so far in from its rim's edge are the shoulders of somebody who leans on it. The tub's own: TubShape)
    private const float Least = .03f;                    // (a cushion thinner than that isn't worth it)
    private const float Lap = .17f;                      // (how far before whoever has them on their lap)

    /// <param name="k">How big they are to the seat.</param>
    internal static SeatPlace Of(PropRig rig, float[][] places, int seat, SeatWay way, SitPose sit, float k, in SeatNudge by, float metres) {
        var s = places[Math.Clamp(seat, 0, places.Length - 1)]; var tub = rig.Wet > 0; SeatPlace at;
        if(!tub) { var small = Math.Clamp(1 - sit.Legs * k / .90f, 0, .6f); var looks = Looks(rig, s); at = new(new Vector3(s[0], s[1], s[2]) + new Vector3(MathF.Cos(looks), MathF.Sin(looks), 0) * (small * .46f), looks, rig.Garden is { Room.Length: 4 } g ? g.Room[3] : 0, 0); }
        else {
            var (sin, cos) = MathF.SinCos(s[3]); var tubs = TubShape.Of(rig); var far = tubs.Far(s[3]);
            if(way == SeatWay.Rim) { var r = OnRim(tubs, s[3], k); var top = rig.Rim[2] + .006f; at = new(new(r * cos, r * sin, top), s[3] + MathF.PI, MathF.Max(s[2], top + (sit.Flesh - sit.Shin * .97f) * k), 0); }   // (their knees over its edge, their feet as far down as they go)
            else {
                // (their back at its side, however small they are: their arms wouldn't reach its rim else)
                var wall = tubs.Wall * far; var r = Math.Clamp(wall - Back * k, MathF.Max(wall - .36f, .08f), wall - .03f); var boost = Math.Clamp(rig.Rim[2] + .01f * k - sit.Torso * .93f * k - s[2], 0, rig.Rim[2] - s[2]); if(boost < Least) boost = 0;   // (their shoulders up where its rim is: a cushion under them, if it takes one)
                // (their feet no further down than their knees let them: those who are small sat there with their legs straight down, as if they stood. On the bench, if their knees don't come out over it)
                var feet = MathF.Max(s[2] + boost + (sit.Flesh - sit.Shin * .97f) * k, r - sit.ThighBone * k > tubs.Bench * far ? s[2] : rig.Deep);
                at = new(new(r * cos, r * sin, s[2] + boost), s[3] + MathF.PI, feet, boost);
                // (moved up or down: never through its floor, and what's under them as high as it takes, or nothing)
                var up = MathF.Max(by.Up / metres, rig.Deep + .02f * k - at.Spot.Z); var under = Math.Clamp(boost + up, 0, rig.Rim[2] - s[2]);
                return Moved(at with { Big = k, Boost = under < Least ? 0 : under }, by with { Up = up * metres }, metres);
            }
        }
        return Moved(at with { Big = k }, by, metres);
    }
    /// <summary>On the lap of whoever sits there.</summary>
    /// <param name="thigh">How high that one's legs come over what they sit on, in the seat's metres; big: how big they are to it.</param>
    internal static SeatPlace OnLap(in SeatPlace host, float thigh, float big, in SeatNudge by, float metres) =>
        Moved(host with { Spot = host.Spot + host.Ahead * (Lap * big) + Vector3.UnitZ * thigh, Boost = 0 }, by, metres);
    // (up: the floor under their feet along with them, so all of them goes up as they are)
    private static SeatPlace Moved(in SeatPlace at, in SeatNudge by, float metres) =>
        !by.Any ? at : at with { Spot = at.Spot + (at.Ahead * by.Ahead + new Vector3(-at.Ahead.Y, at.Ahead.X, 0) * by.Left + Vector3.UnitZ * by.Up) / metres, Looks = at.Looks + by.Turn, Floor = at.Floor + MathF.Max(by.Up, 0) / metres };

    /// <summary>How far out on the rim somebody sits or has their hands: in the middle of it, or as far as they get.</summary>
    private static float OnRim(in TubShape tub, float way, float k) => tub.Edge * tub.Far(way) + .085f * MathF.Min(1, k * 1.15f);
    /// <summary>Which way whoever sits on a dry seat looks, round its middle: straight ahead (-y), or as that place says.</summary>
    internal static float Looks(PropRig rig, float[] place) => rig.Garden != null && place.Length > 3 ? place[3] : -MathF.PI / 2;
    /// <summary>How far back somebody down in a tub leans to have their back on its side, radians. shoulders: how far out they are; torso: how high.</summary>
    /// <param name="edge">...how far out its rim begins there.</param>
    internal static float Leans(float shoulders, float k, float torso, float edge) => Math.Clamp((edge - Shoulders * k - shoulders) / MathF.Max(torso, .01f) * 1.1f, -.05f, .42f);

    /// <summary>So far round and further there's nobody whose arm could be in the way; how far off the middle between two a hand stays (metres, of somebody who's one tall).</summary>
    internal const float Alone = 1.3f; private const float Apart = .05f;
    /// <summary>An arm along a tub's rim: the elbow on it, the forearm along it, the hand laid down. Null: it isn't in reach.</summary>
    /// <param name="shoulder">In the tub's own metres. left: 1 for that arm, -1 for the other.</param>
    /// <param name="room">How far round the rim is theirs on that side, radians: half of the way to whoever sits next. Their elbow stays on the rim, the forearm turns in over its edge as far as it takes to be on their side of that.</param>
    /// <param name="now">How far it's turned in by now: over to where it has to be, in so many seconds of time.</param>
    internal static (Vector3 Elbow, Vector3 Palm, Vector3 Fingers)? AlongRim(PropRig rig, float round, float left, Vector3 shoulder, float upper, float lower, float palm, float k, float room, ref SeatArm now, float seconds) {
        var tub = TubShape.Of(rig); var thick = .038f * k; var top = rig.Rim[2] + .006f;
        Vector3 On(float by, float over) { var way = round - left * by; var (sin, cos) = MathF.SinCos(way); var r = OnRim(tub, way, k); return new(r * cos, r * sin, top + over); }
        // (from right beside the shoulder on)
        var elbow = MathF.IEEERemainder((round - MathF.Atan2(shoulder.Y, shoulder.X)) * left, MathF.Tau); if(MathF.Abs(elbow) > 1.2f || Vector3.Distance(On(elbow, thick), shoulder) > upper * 1.2f) return null;
        // (from step to step, and then as far on between the last two as it still goes: only the steps, and a chest that breathes had the hand hop along the rim, a centimetre at a time)
        float Arm(float by) => Vector3.Distance(On(by, thick), shoulder) - upper * .985f; float before = Arm(elbow), here = before; while(elbow < 1.3f && here < 0) { elbow += .01f; before = here; here = Arm(elbow); } if(before < 0 && here > 0) elbow -= .01f * here / (here - before);
        var joint = On(elbow, thick); var hand = elbow; Vector3 Along(float by) { var (sin, cos) = MathF.SinCos(round - left * by); return Vector3.Normalize(Vector3.Normalize(On(by + .03f, 0) - On(by, 0)) + new Vector3(cos, sin, 0) * .08f); }
        float Fore(float by) => Vector3.Distance(On(by, palm * .30f) - Along(by) * palm * .55f, joint) - lower * .985f; before = here = Fore(hand); while(hand < 2.2f && here < 0) { hand += .01f; before = here; here = Fore(hand); } if(before < 0 && here > 0) hand -= .01f * here / (here - before);
        // (the line between the two of them: how far on their side of it something is)
        if(room < Alone) now.Room = room; var (between, along) = MathF.SinCos(round - left * now.Room); var inward = new Vector3(-along, -between, 0); var side = new Vector3(-between, along, 0) * left; float Theirs(Vector3 at) => Vector3.Dot(at, side); var keeps = Apart * k;
        var free = room >= Alone || Theirs(On(hand, 0) + Along(hand) * palm * .5f) >= keeps; if(free && now.Turned <= 0) return (joint, On(hand, 0), Along(hand));
        // (a big one's elbow has to come nearer too)
        var least = MathF.IEEERemainder((round - MathF.Atan2(shoulder.Y, shoulder.X)) * left, MathF.Tau); if(!free) while(elbow > least && Theirs(joint) < keeps) { elbow -= .01f; joint = On(elbow, thick); }
        // (how far the forearm points to the other one's half as it lies along the rim; how far it may, for the fingers to be on this one)
        var goes = Along(elbow); var out_ = MathF.Atan2(-Theirs(goes), Vector3.Dot(goes, inward)); var to = free ? 0 : MathF.Max(0, out_ - MathF.Asin(Math.Clamp((Theirs(joint) - keeps) / (lower * .985f + palm * 1.05f), 0, 1)));
        (Vector3 Palm, Vector3 Fingers) Turned(float by) {
            var way = inward * MathF.Cos(out_ - by) - side * MathF.Sin(out_ - by); var droops = MathF.Sin(MathF.Min(by, MathF.PI / 2)); var fingers = Vector3.Normalize(way - Vector3.UnitZ * (.45f * droops)); var up = Vector3.Normalize(Vector3.UnitZ - fingers * fingers.Z);
            return (joint + Vector3.Normalize(way - Vector3.UnitZ * (.04f * droops)) * (lower * .985f) + fingers * (palm * .55f) - up * (palm * .30f), fingers);
        }
        // (the turn goes slowly, not how much room there is: the first bit less of that takes a good bit of a turn)
        now.Turned += Math.Clamp((to - now.Turned) * (1 - MathF.Exp(-seconds * 6)), -seconds * 1.8f, seconds * 1.8f); if(MathF.Abs(to - now.Turned) < .002f) now.Turned = to; var turned = now.Turned;
        var (rests, lies) = Turned(turned); var w = MathF.Min(1, turned / .35f); w = w * w * (3 - 2 * w); return (joint, Vector3.Lerp(On(hand, 0), rests, w), Vector3.Normalize(Vector3.Lerp(Along(hand), lies, w)));
    }
}
