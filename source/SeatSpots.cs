using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How somebody's on a seat. The numbers are told to pairs.</summary>
internal enum SeatWay : byte { In, Rim, Lap }

/// <summary>What somebody has moved themselves by on their seat: to their left, up, ahead (metres), round (radians).</summary>
internal readonly record struct SeatNudge(float Left, float Up, float Ahead, float Turn) {
    internal const float Side = .6f, Low = -.4f, High = 1f;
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
    private const float Wall = .86f, Back = .145f, Edge = .90f, Shoulders = .125f;   // (a tub's: how far out its side is, a back that thick before it; so far in from its rim's edge are the shoulders of somebody who leans on it)
    private const float Feet = .36f;                     // (how far out they stand in one)
    private const float Bench = .47f;                    // (how far out it begins)
    private const float Least = .03f;                    // (a cushion thinner than that isn't worth it)
    private const float Lap = .17f;                      // (how far before whoever has them on their lap)

    /// <param name="k">How big they are to the seat.</param>
    internal static SeatPlace Of(PropRig rig, int seat, SeatWay way, SitPose sit, float k, in SeatNudge by, float metres) {
        var s = rig.Sits[Math.Clamp(seat, 0, rig.Sits.Length - 1)]; var tub = rig.Wet > 0; SeatPlace at;
        if(!tub) { var small = Math.Clamp(1 - sit.Legs * k / .90f, 0, .6f); at = new(new(s[0], s[1] - small * .46f, s[2]), -MathF.PI / 2, 0, 0); }
        else {
            var (sin, cos) = MathF.SinCos(s[3]);
            if(way == SeatWay.Rim) { var r = OnRim(k); var top = rig.Rim[2] + .006f; at = new(new(r * cos, r * sin, top), s[3] + MathF.PI, MathF.Max(s[2], top + (sit.Flesh - sit.Shin * .97f) * k), 0); }   // (their knees over its edge, their feet as far down as they go)
            else {
                // (their back at its side, however small they are: their arms wouldn't reach its rim else)
                var r = Math.Clamp(Wall - Back * k, .50f, .83f); var boost = Math.Clamp(rig.Rim[2] + .01f * k - sit.Torso * .93f * k - s[2], 0, rig.Rim[2] - s[2]); if(boost < Least) boost = 0;   // (their shoulders up where its rim is: a cushion under them, if it takes one)
                // (their feet no further down than their knees let them: those who are small sat there with their legs straight down, as if they stood. On the bench, if their knees don't come out over it)
                var feet = MathF.Max(s[2] + boost + (sit.Flesh - sit.Shin * .97f) * k, r - sit.ThighBone * k > Bench ? s[2] : rig.Deep);
                at = new(new(r * cos, r * sin, s[2] + boost), s[3] + MathF.PI, feet, boost);
            }
        }
        return Moved(at with { Big = k }, by, metres);
    }
    /// <summary>Where somebody who sits there gets up on their feet: before it, on the ground; in a tub on its bottom, clear of a table in it.</summary>
    internal static Vector3 UpFrom(PropRig rig, in SeatPlace at) {
        var tub = rig.Wet > 0; var ahead = tub ? MathF.Max(0, new Vector2(at.Spot.X, at.Spot.Y).Length() - Feet) : .42f;
        return (at.Spot + at.Ahead * ahead) with { Z = tub ? rig.Deep : 0 };
    }
    /// <summary>On the lap of whoever sits there.</summary>
    /// <param name="thigh">How high that one's legs come over what they sit on, in the seat's metres; big: how big they are to it.</param>
    internal static SeatPlace OnLap(in SeatPlace host, float thigh, float big, in SeatNudge by, float metres) =>
        Moved(host with { Spot = host.Spot + host.Ahead * (Lap * big) + Vector3.UnitZ * thigh, Boost = 0 }, by, metres);
    // (up: the floor under their feet along with them, so all of them goes up as they are)
    private static SeatPlace Moved(in SeatPlace at, in SeatNudge by, float metres) =>
        !by.Any ? at : at with { Spot = at.Spot + (at.Ahead * by.Ahead + new Vector3(-at.Ahead.Y, at.Ahead.X, 0) * by.Left + Vector3.UnitZ * by.Up) / metres, Looks = at.Looks + by.Turn, Floor = at.Floor + MathF.Max(by.Up, 0) / metres };

    /// <summary>How far out on the rim somebody sits or has their hands: in the middle of it, or as far as they get.</summary>
    private static float OnRim(float k) => Edge + .085f * MathF.Min(1, k * 1.15f);
    /// <summary>How far back somebody down in a tub leans to have their back on its side, radians. shoulders: how far out they are; torso: how high.</summary>
    internal static float Leans(float shoulders, float k, float torso) => Math.Clamp((Edge - Shoulders * k - shoulders) / MathF.Max(torso, .01f) * 1.1f, -.05f, .42f);

    /// <summary>An arm along a tub's rim: the elbow on it, the forearm along it, the hand laid down. Null: it isn't in reach.</summary>
    /// <param name="shoulder">In the tub's own metres. left: 1 for that arm, -1 for the other.</param>
    internal static (Vector3 Elbow, Vector3 Palm, Vector3 Fingers)? AlongRim(PropRig rig, float round, float left, Vector3 shoulder, float upper, float lower, float palm, float k) {
        var r = OnRim(k); var thick = .038f * k; var top = rig.Rim[2] + .006f;
        Vector3 On(float by, float over) { var (sin, cos) = MathF.SinCos(round - left * by); return new(r * cos, r * sin, top + over); }
        // (from right beside the shoulder on)
        var elbow = MathF.IEEERemainder((round - MathF.Atan2(shoulder.Y, shoulder.X)) * left, MathF.Tau); if(MathF.Abs(elbow) > 1.2f || Vector3.Distance(On(elbow, thick), shoulder) > upper * 1.2f) return null;
        while(elbow < 1.3f && Vector3.Distance(On(elbow, thick), shoulder) < upper * .985f) elbow += .01f;
        var joint = On(elbow, thick); var hand = elbow; Vector3 Along(float by) { var (sin, cos) = MathF.SinCos(round - left * by); return Vector3.Normalize(new Vector3(sin, -cos, 0) * left + new Vector3(cos, sin, 0) * .08f); }
        while(hand < 2.2f && Vector3.Distance(On(hand, palm * .30f) - Along(hand) * palm * .55f, joint) < lower * .985f) hand += .01f;
        return (joint, On(hand, 0), Along(hand));
    }
}
