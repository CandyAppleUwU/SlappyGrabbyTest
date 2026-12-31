using System;
using System.Collections.Generic;
using System.Numerics;
using static GrabbySlappy.PlainMath;

namespace SlappyProps;

/// <summary>What there is on a ride for hands, feet and the rest of somebody, off its model (PropRig): x ahead, y left, z up, metres as it's made.</summary>
public sealed record RideShape(RideKind Kind, Vector3 Bars, Vector3 Crank, float CrankLong, float PedalOut, Vector3 Saddle, Vector3 PostWay, Vector3 HeadFoot, Vector3 HeadWay, float Deck, float Front, float Back, float Wheel) {
    public static RideShape Of(PropRig r) {
        static Vector3 At(float[] a, int i = 0) => a.Length >= i + 3 ? new(a[i], a[i + 1], a[i + 2]) : default;
        var kind = r.Crank.Length > 0 ? RideKind.Bike : r.Trucks.Length > 0 ? RideKind.Skateboard : RideKind.Scooter; var bike = kind == RideKind.Bike;
        return new(kind, At(r.Bars), At(r.Crank), bike ? r.Crank[3] : 0, bike ? r.Crank[4] : 0, At(r.Saddle), At(r.Saddle, 3), At(r.Steer), At(r.Steer, 3), r.Deck.Length > 1 ? r.Deck[1] : 0, r.Wheels[0][0], r.Wheels[1][0], r.Wheels[0][3]);
    }
}

// How somebody rides: the whole of them, off their own skeleton's measures, worked out anew each frame from how the ride moves (RideMotion). The knees and elbows are APE's (TwoBone); what's here is only
// where the hips, the feet, the shoulders and the eyes are to be. In their own room: y up, z ahead, x left, 0 where they stand.
/// <summary>Whoever's on a ride: where each of their bones is.</summary>
public sealed class RidePose {
    private readonly int[] parents; private readonly RaceBone[] rest; private readonly string[] names; private readonly Quaternion[] turn; private readonly bool[] set; private readonly Vector3[] at;
    private readonly RideBones its; private readonly List<(int Bone, int Side, float Of)> skirts = new();
    private int hara => its.Hara; private int kosi => its.Kosi; private int waist => its.Waist; private int spine => its.Spine; private int chest => its.Chest; private int neck => its.Neck; private int head => its.Head;
    private int[] thigh => its.Thigh; private int[] shin => its.Shin; private int[] foot => its.Foot; private int[] toes => its.Toes; private int[] collar => its.Collar; private int[] upper => its.Upper; private int[] fore => its.Fore; private int[] hand => its.Hand;
    private int[,] finger => its.Finger; private int[,] thumb => its.Thumb; private int[,] half => its.Half;
    private float upperLeg => its.UpperLeg * longer.Upper; private float lowerLeg => its.LowerLeg * longer.Lower; private float ankle => its.Ankle; private float ball => its.Ball; private float upperArm => its.UpperArm; private float lowerArm => its.LowerArm; private float palm => its.Palm; private float sits => its.Sits;
    public bool[] Own { get; }
    public int[] Parents => parents;
    public bool Good { get; }
    /// <summary>How long their legs are, foot and all; how big a ride that has made for somebody of the usual size is for them.</summary>
    public float Legs => upperLeg + lowerLeg + ankle;
    public float Fits { get; private set; }
    private readonly float made;
    private float sole, drops;                              // (drops: how much further up they're drawn than their shoes are thick. That's all of them down again, with what they ride)
    /// <summary>What something else does to them once they're posed (Customize+): their legs so much longer than they're made, all of them moved by so much at the hips, at the shoulders.</summary>
    /// <param name="Upper">Thighs, as much of what they're made.</param>
    public readonly record struct Drawn(float Upper, float Lower, Vector3 Hips, Vector3 Shoulders) { public static readonly Drawn AsMade = new(1, 1, default, default); }
    private Drawn longer = Drawn.AsMade;
    /// <summary>The joints that's told by: of each leg the hip, the knee, the ankle, and the shoulder.</summary>
    public (int Hip, int Knee, int Ankle, int Shoulder) Joints(int side) => (thigh[side], shin[side], foot[side], upper[side]);
    /// <summary>As they were drawn last. What's put on a pedal, a bar, a saddle is what's seen, not what's posed.</summary>
    public void Seen(in Drawn as_, float dt) {
        static bool Leg(float of) => of is > .6f and < 1.7f; if(!Leg(as_.Upper) || !Leg(as_.Lower) || !(as_.Hips.Length() < .5f) || !(as_.Shoulders.Length() < .5f)) return;
        var t = 1 - MathF.Exp(-dt * 7); longer = new(Mix(longer.Upper, as_.Upper, t), Mix(longer.Lower, as_.Lower, t), Vector3.Lerp(longer.Hips, as_.Hips, t), Vector3.Lerp(longer.Shoulders, as_.Shoulders, t));
        Fit();
    }
    /// <summary>How thick their shoes are under where their feet are made to end (a heels plugin lifts them by it): what they ride is that much lower than they are.</summary>
    /// <param name="thick">All it lifts them by: the ground's that far under them. With legs made longer (Customize+) some of that only makes up for those, and is no shoe: they stood that much over the deck.</param>
    public void Wears(float thick) { sole = MathF.Max(0, thick - MathF.Max(0, upperLeg + lowerLeg - its.UpperLeg - its.LowerLeg - longer.Hips.Y)); drops = thick - sole; Fit(); }
    // (a bigger one for longer legs, for high shoes: not all of it, their arms are no longer)
    private void Fit() => Fits = made * MathF.Pow((upperLeg + lowerLeg) / (its.UpperLeg + its.LowerLeg), .6f) * (1 + .45f * sole / Legs);
    /// <summary>Where it is, as last worked out, and how it's turned; how far its post and its bars are out for them (as it's made: metres); its wheels off the ground, tucked up.</summary>
    public Vector3 RideAt { get; private set; }
    public Quaternion RideTurn { get; private set; } = Quaternion.Identity;
    public float Post { get; private set; }
    public float BarsUp { get; private set; }
    private float short_, further;                          // (how much too short the arms were for the bars, metres; how much further over that has them since, degrees)
    private float lean;                                     // (how far over the bars they are: found once, then only followed)

    public RidePose(string[] names, int[] parents, RaceBone[] rest, RideKind kind) {
        (this.names, this.parents, this.rest) = (names, parents, rest); var n = names.Length; (Own, set, turn, at) = (new bool[n], new bool[n], new Quaternion[n], new Vector3[n]);
        its = new(names, rest); if(!its.Good) return;
        // (somebody of the usual size: .86 from the hips to the ground)
        Fits = Math.Clamp((upperLeg + lowerLeg + ankle) / (kind == RideKind.Skateboard ? .92f : .885f), .30f, 1.6f); if(kind == RideKind.Skateboard) Fits = .45f + .55f * Fits; made = Fits;
        for(var i = 0; i < n; i++) {
            var s = names[i]; bool A(string a) => s.StartsWith(a, StringComparison.Ordinal);
            Own[i] = Array.IndexOf(Flat(finger), i) >= 0 || Array.IndexOf(Flat(thumb), i) >= 0 || Array.IndexOf(Flat(half), i) >= 0 || s is "n_hara" or "j_kosi" or "j_kubi" or "j_kao" || A("j_sebo") || A("j_asi") || A("j_sako") || A("j_ude") || A("j_te_");
            if(A("j_sk_")) skirts.Add((i, s.EndsWith("_l", StringComparison.Ordinal) ? 0 : 1, A("j_sk_f_a") ? .86f : A("j_sk_s_a") ? .60f : A("j_sk_b_a") ? .40f : 0));
        }
        foreach(var (bone, _, of) in skirts) if(of > 0) Own[bone] = true; Good = true;
        static int[] Flat(int[,] of) { var all = new int[of.Length]; Buffer.BlockCopy(of, 0, all, 0, of.Length * sizeof(int)); return all; }
    }

    private static Quaternion X(float degrees) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, degrees * MathF.PI / 180);
    private static Quaternion Y(float degrees) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * MathF.PI / 180);
    private static Quaternion Zed(float degrees) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, degrees * MathF.PI / 180);
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static float Mix(float a, float b, float t) => a + (b - a) * t;
    /// <summary>A ride's own axes to somebody's: ahead, left, up.</summary>
    internal static Vector3 Of(Vector3 ride) => new(ride.Y, ride.Z, ride.X);
    /// <summary>How a prop's model (x ahead, z up) is turned to stand in somebody's room.</summary>
    internal static readonly Quaternion Stood = new(-.5f, -.5f, -.5f, .5f);
    private void Turn(int bone, Quaternion to) { if(bone >= 0) (turn[bone], set[bone]) = (to, true); }

    /// <summary>Everything where the hips have it: what isn't set goes with what it hangs on.</summary>
    private void Run(Vector3 hips) {
        for(var i = 0; i < parents.Length; i++) {
            var p = parents[i]; if(!set[i]) turn[i] = p >= 0 ? turn[p] : Quaternion.Identity; at[i] = p >= 0 ? at[p] + Vector3.Transform(rest[i].At - rest[p].At, turn[p]) : rest[i].At;
            if(i == hara || i == kosi) at[i] = hips + Vector3.Transform(rest[i].At - Middle(rest), turn[i == hara ? i : kosi]); if(i == waist) at[i] = hips + Vector3.Transform(rest[i].At - Middle(rest), turn[kosi]);
        }
    }
    private Vector3 Middle(RaceBone[] of) => (of[thigh[0]].At + of[thigh[1]].At) / 2;

    // ---- a leg: the hip where it is, the ball of the foot (its sole) there, the foot turned so
    private readonly record struct Foot(Vector3 Ball, Quaternion Turn, Vector3 Knee, float Toes = 0);
    private static Foot Between(in Foot a, in Foot b, float t) => t <= 0 ? a : t >= 1 ? b : new(Vector3.Lerp(a.Ball, b.Ball, t), Quaternion.Slerp(a.Turn, b.Turn, t), Vector3.Lerp(a.Knee, b.Knee, t), Mix(a.Toes, b.Toes, t));
    private void Leg(int s, in Foot to) {
        var hip = at[thigh[s]] + longer.Hips; var goal = Ankle(to); var (joint, end) = Bent(hip, goal, upperLeg, lowerLeg, to.Knee, .998f);
        var pelvis = turn[kosi]; var up = AlongTo(Vector3.Transform(rest[shin[s]].At - rest[thigh[s]].At, pelvis), joint - hip, pelvis, to.Knee); var low = AlongTo(Vector3.Transform(rest[foot[s]].At - rest[shin[s]].At, up), end - joint, up, to.Knee);
        Turn(thigh[s], up); Turn(shin[s], low); Turn(foot[s], to.Turn); if(toes[s] >= 0) Turn(toes[s], Quaternion.Normalize(to.Turn * X(-to.Toes)));
        foreach(var (bone, side, of) in skirts) if(side == s && of > 0) Turn(bone, Quaternion.Slerp(pelvis, up, of));
    }
    private Vector3 Ankle(in Foot to) => to.Ball + Vector3.Transform(new Vector3(0, ankle, -ball), to.Turn);
    /// <summary>The turn that takes a bone from the way it goes to another, and its front on toward the knee's way, half as far as that asks for: a thigh turns in its socket, it doesn't screw.</summary>
    private static Quaternion AlongTo(Vector3 from, Vector3 to, Quaternion had, Vector3 front) {
        var by = FromTo(from, to); var q = Quaternion.Normalize(by * had); var axis = Vector3.Normalize(to); var is_ = Vector3.Transform(Vector3.UnitZ, q); is_ -= axis * Vector3.Dot(is_, axis); front -= axis * Vector3.Dot(front, axis); if(is_.LengthSquared() < .01f || front.LengthSquared() < .01f) return q;
        var a = MathF.Atan2(Vector3.Dot(Vector3.Cross(is_, front), axis), Vector3.Dot(is_, front)); return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis, Math.Clamp(a, -.9f, .9f)) * q);
    }

    // ---- an arm nothing holds: so far out, ahead, bent; the hand on as the forearm goes
    private void Arm(int s, float out_, float ahead, float bend, Quaternion chestTurn) {
        var side = s == 0 ? 1f : -1; var way = Vector3.Transform(Vector3.Transform(-Vector3.UnitY, Zed(side * out_) * X(-ahead)), chestTurn); var up = Quaternion.Normalize(FromTo(Vector3.Transform(rest[fore[s]].At - rest[upper[s]].At, chestTurn), way) * chestTurn);
        var on = Vector3.Transform(way, Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Transform(new Vector3(-1, side * .25f, side * .10f), chestTurn)), bend * MathF.PI / 180)); var low = Quaternion.Normalize(FromTo(Vector3.Transform(rest[hand[s]].At - rest[fore[s]].At, up), on) * up);
        Turn(collar[s], Quaternion.Slerp(chestTurn, Quaternion.Normalize(chestTurn * Zed(side * out_ * .18f)), 1)); Turn(upper[s], up); Turn(fore[s], low); Turn(hand[s], low);
    }

    // ---- a hand round a grip: there, the fingers over it that way, the thumb in; the elbow out and down
    private void Holds(int s, Vector3 grip, Vector3 fingers, Vector3 thumbs, Vector3 elbow, float thick, Quaternion chestTurn) {
        int mid = finger[s, 3], first = finger[s, 0], last = finger[s, 9]; if(mid < 0 || first < 0 || last < 0) { Arm(s, 14, 30, 40, chestTurn); return; }
        var side = s == 0 ? 1f : -1; fingers = Vector3.Normalize(fingers); thumbs = Vector3.Normalize(thumbs - fingers * Vector3.Dot(thumbs, fingers)); var faces = Vector3.Normalize(Vector3.Cross(fingers, thumbs)) * side;
        var wrist = grip - faces * (thick + palm * .16f) - fingers * palm * .86f; var from = at[upper[s]] + longer.Shoulders; short_ = MathF.Max(short_, Vector3.Distance(from, wrist) - (upperArm + lowerArm) * .995f); var (joint, end) = Bent(from, wrist, upperArm, lowerArm, elbow, .995f);
        var up = Quaternion.Normalize(FromTo(Vector3.Transform(rest[fore[s]].At - rest[upper[s]].At, chestTurn), joint - from) * chestTurn); var low = Quaternion.Normalize(FromTo(Vector3.Transform(rest[hand[s]].At - rest[fore[s]].At, up), end - joint) * up);
        var te = TurnFrame(Vector3.Normalize(rest[mid].At - rest[hand[s]].At), Vector3.Normalize(rest[first].At - rest[last].At), fingers, thumbs);
        // (the forearm turns half of the way with the hand)
        var axis = Vector3.Normalize(end - joint); var rel = te * Quaternion.Inverse(low); var p = Vector3.Dot(new Vector3(rel.X, rel.Y, rel.Z), axis); var twist = Quaternion.Normalize(new Quaternion(axis * p, rel.W)); var with = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, twist.W < 0 ? -twist : twist, .5f) * low);
        Turn(upper[s], up); Turn(fore[s], with); Turn(hand[s], te); var curl = Vector3.Normalize(Vector3.Cross(fingers, faces)); Quaternion Curl(float by) => Quaternion.Normalize(Quaternion.CreateFromAxisAngle(curl, by * MathF.PI / 180) * te);
        for(var f = 0; f < 4; f++) { Turn(finger[s, f * 3], Curl(44)); Turn(finger[s, f * 3 + 1], Curl(118)); Turn(finger[s, f * 3 + 2], Curl(164)); } Turn(thumb[s, 0], Curl(16)); Turn(thumb[s, 1], Curl(-34));   // (under the grip, and round it to the fingertips)
        Turn(half[s, 0], Quaternion.Slerp(with, te, .5f)); Turn(half[s, 1], Quaternion.Slerp(up, with, .5f)); Turn(half[s, 2], Quaternion.Slerp(up, with, .5f)); Turn(half[s, 3], Quaternion.Slerp(chestTurn, up, .6f));
    }

    /// <summary>All of them, now. facing: the way they look, off the way they stand (radians, left is more). left, right: that hand's the ride's to use (it holds nothing). to: where each bone is.</summary>
    public void Pose(RideMotion m, RideShape r, float facing, bool left, bool right, float dt, RaceBone[] to) {
        Array.Clear(set); var k = Fits; var yaw = facing * 180 / MathF.PI; float leanBy = m.Lean * 180 / MathF.PI, pitch = (m.Pitch - m.Slope) * 180 / MathF.PI, hill = m.Slope * 180 / MathF.PI, still = Ease(m.Stands), rides = 1 - still;
        // the ride: round, over, its nose up; stood still a bicycle leans on the foot that's down. Tucked up under them in the air
        var rests = r.Kind == RideKind.Bike ? 9f : 0; var rolls = leanBy * (r.Kind == RideKind.Skateboard ? .55f : 1) + rests * still + (r.Kind == RideKind.Bike ? m.Rushes * 5.5f * MathF.Sin(m.Cranks + MathF.PI / 2) + m.Effort * 2.5f * MathF.Sin(m.Cranks + MathF.PI / 2) : 0);
        var base_ = Y(yaw) * X(-pitch); RideTurn = Quaternion.Normalize(base_ * Zed(-rolls)); var lift = m.Tuck * (r.Kind switch { RideKind.Skateboard => .20f, RideKind.Bike => .13f, _ => .075f }) * Legs + MathF.Abs(MathF.Sin(m.Pitch - m.Slope)) * MathF.Abs(r.Front - r.Back) * .5f * k * .92f;
        RideAt = new(0, lift - sole, 0); var ride = RideTurn; var where = RideAt; Vector3 On(Vector3 spot) => where + Vector3.Transform(Of(spot) * k, ride); Vector3 Way(float x, float y, float z) => Vector3.Transform(Of(new(x, y, z)), base_);
        // (a foot on it: its shoe's between)
        Vector3 Trod(Vector3 spot) => On(spot) + Vector3.Transform(Vector3.UnitY, base_) * sole;
        // (on the ground, whatever the ride does)
        Vector3 Ground(float x, float y) { var p = Vector3.Transform(Of(new(x, y, 0)) * k, Y(yaw)); return p with { Y = 0 }; }
        Span<Foot> feet = stackalloc Foot[2]; Vector3 hips; Quaternion pelvis; float over, round = 0, side = 0, look = 0, chestRound = 0;
        switch(r.Kind) {
            case RideKind.Bike: Bike(feet, out hips, out pelvis, out over); break;
            case RideKind.Skateboard: Board(feet, out hips, out pelvis, out over, out round, out side, out chestRound); break;
            default: Scooter(feet, out hips, out pelvis, out over); break;
        }
        // (on a hill all of it's tilted at the end. Stood on one they lean half of the way back up: over their feet, not off behind)
        var stands = r.Kind == RideKind.Bike ? 0 : hill * (hill > 0 ? .55f : .25f); if(stands != 0) { var by = Quaternion.Normalize(Y(yaw) * X(stands) * Y(-yaw)); hips = Vector3.Transform(hips * (1 - .0035f * MathF.Abs(stands)), by); pelvis = Quaternion.Normalize(by * pelvis); }
        // the back: over as far as it takes, each piece a little further than the one under it; the head up again, level, looking where it goes
        var face = Y(yaw + round); var upright = r.Kind == RideKind.Bike ? .55f : .75f; Quaternion Bow(float much, float side_, float more) => Quaternion.Normalize(Y(yaw + round + chestRound * more) * X(over * much + stands) * Zed(-side_));
        var tilt = leanBy * (1 - upright * .5f) + side; Turn(hara, pelvis); Turn(kosi, pelvis); Turn(waist, Bow(.62f, tilt * .85f, .25f)); Turn(spine, Bow(.86f, tilt * .65f, .60f)); Turn(chest, Bow(1, tilt * .45f, 1)); _ = face;
        look = yaw + m.Steer * 24 + leanBy * .30f; var nods = r.Kind == RideKind.Bike ? 5 + over * .10f : 3 + over * .10f; Turn(neck, Quaternion.Normalize(Y(Mix(yaw + round + chestRound, look, .45f)) * X(over * .42f + Mix(stands, hill, .4f)) * Zed(-leanBy * .22f))); Turn(head, Quaternion.Normalize(Y(Mix(yaw + round + chestRound, look, .92f)) * X(nods - m.Crouch * 4 + hill * .85f) * Zed(-leanBy * .12f)));
        hips -= longer.Hips; Run(hips); for(var s = 0; s < 2; s++) Leg(s, feet[s]);
        short_ = 0; var ribs = turn[chest]; if(left) Hand(0); if(right) Hand(1); Run(hips);
        // (up or down a hill: they and their ride, round where it stands)
        var tilt_ = Quaternion.Normalize(Y(yaw) * X(-hill) * Y(-yaw)); var foot_ = new Vector3(0, -sole, 0); Vector3 Tilted(Vector3 v) => foot_ + Vector3.Transform(v - foot_, tilt_) - Vector3.UnitY * drops;
        for(var i = 0; i < to.Length && i < at.Length; i++) to[i] = new(Tilted(at[i]), Quaternion.Normalize(tilt_ * turn[i] * rest[i].Turn));
        (RideAt, RideTurn) = (Tilted(RideAt), Quaternion.Normalize(tilt_ * RideTurn));

        void Hand(int s) {
            if(r.Kind == RideKind.Skateboard) { Free(s); return; } var way = s == 0 ? 1f : -1; var turned = Quaternion.Normalize(base_ * Zed(-rolls) * Quaternion.CreateFromAxisAngle(Vector3.Normalize(Of(r.HeadWay)), m.Steer)); var spot = r.Bars with { Y = way * r.Bars.Y }; spot = r.HeadFoot + r.HeadWay * BarsUp + Vector3.Transform(spot - r.HeadFoot, Quaternion.CreateFromAxisAngle(r.HeadWay, m.Steer));
            var down = r.Kind == RideKind.Bike ? .55f : .62f; Holds(s, On(spot), Vector3.Transform(Of(new(1, way * -.10f, -down)), turned), Vector3.Transform(Of(new(.15f, -way, .05f)), turned), Vector3.Transform(new Vector3(way * .80f, -.62f, -.35f), Y(yaw)), .017f * k, ribs);
        }
        void Free(int s) {
            // (to keep the balance: out, more in a turn and in the air, one ahead of the other while a foot pushes)
            var way = s == 0 ? 1f : -1; var through = m.Push >= 0 ? Ease(m.Push) : 0; var push = MathF.Sin(through * MathF.PI); var swing = MathF.Sin(through * MathF.Tau); var skate = r.Kind == RideKind.Skateboard ? 1f : .35f;
            var out_ = Mix(13, 24 + 4 * MathF.Sin(m.Time * 1.25f + s * 2), rides * skate) + 38 * m.Tuck * skate + 60 * MathF.Max(0, m.Lean * -way) * skate + 26 * m.Crouch * skate; var ahead = Mix(3, 9, rides) + 24 * swing * way * skate - 6 * push + 14 * m.Crouch; var bend = Mix(18, 38, rides) + 20 * m.Tuck + 16 * push;
            Arm(s, Math.Clamp(out_, 8, 88), ahead, bend, ribs);
        }

        // ---- on the saddle, a foot on each pedal
        void Bike(Span<Foot> f, out Vector3 hip, out Quaternion turned, out float bowed) {
            var pedal = stackalloc_(); float cr = r.CrankLong, a = m.Cranks; var (sn, cs) = MathF.SinCos(a);
            // (how far its post is out: the leg nearly straight at the bottom, never quite. Up for high shoes too: else the knees come up to the chest)
            var low = r.Crank + new Vector3(.035f, 0, -cr); var wants = (upperLeg + lowerLeg) * .958f / k; var top = r.Saddle; for(var g = 0; g < 8; g++) { var h = top + new Vector3(.012f, 0, sits / k); var an = low + new Vector3(-ball * .97f / k + .02f, 0, (ankle * 1.18f + sole * 1.00f) / k + .012f); top += r.PostWay * Math.Clamp((wants - Vector3.Distance(h, an)) * .8f, -.08f, .08f); }
            Post = Math.Clamp(Vector3.Dot(top - r.Saddle, r.PostWay), -.17f, .17f); BarsUp = 0; top = r.Saddle + r.PostWay * Post;
            // out of the saddle: at a sprint, setting off, in a jump
            var rises = Math.Clamp(m.Rushes * .9f + m.Effort * .55f + m.Up * .95f, 0, 1) * rides; var bob = MathF.Sin(2 * a) * .0045f + rises * .016f * MathF.Sin(2 * a + .6f); var sways = MathF.Sin(a) * (.0060f + .022f * rises);
            var seat = top + new Vector3(.012f, sways, sits / k + bob); var out_ = new Vector3(Mix(top.X, r.Crank.X, .62f) + .02f, sways, seat.Z + .055f); var stood = new Vector3(top.X + .205f, .030f, MathF.Min(seat.Z - .060f, ((upperLeg + lowerLeg + ankle) * .975f + sole) / k));
            var p = Vector3.Lerp(Vector3.Lerp(seat, out_, rises), stood, still); hip = On(p) - Vector3.UnitY * (m.Crouch * .15f * Legs * Mix(.35f, 1, MathF.Max(rises, m.Up)));
            for(var s = 0; s < 2; s++) {
                var way = s == 0 ? -1f : 1; var spot = r.Crank + new Vector3(way * cr * cs, s == 0 ? r.PedalOut : -r.PedalOut, -way * cr * sn + .010f);
                // (the heel: a little up over the top and going down behind, level as it pushes)
                var phase = a + (s == 0 ? MathF.PI : 0); var toe = 9 + 13 * MathF.Sin(phase + 2.5f) * (1 - still) - 4 * rises; var fy = s == 0 ? 5f : -5; f[s] = new(Trod(spot), Quaternion.Normalize(base_ * Zed(-rolls * .5f) * Y(fy) * X(toe)), Way(1, s == 0 ? .10f : -.10f, .30f));
            }
            // stood still: the left foot down beside it, flat
            var down = new Foot(Ground(.115f, .235f), Y(yaw + 12), Way(1, .16f, .2f)); var lifts = f[0]; f[0] = Between(lifts, down, still); f[0] = f[0] with { Ball = f[0].Ball + Vector3.UnitY * (.075f * Legs * MathF.Sin(MathF.PI * still)) };
            // over the bars as far as the arms ask for it: 2 or 3 fingers of give left in the elbows
            var grip = r.Bars + r.HeadWay * BarsUp; var want = Reaches(hip, On(grip with { Y = grip.Y }), On(grip with { Y = -grip.Y }), 6, 70, rises * 6 + still * -4); further = Math.Clamp(further + (short_ > .005f ? MathF.Min(short_ * 500, 22) : -3 * MathF.Min(1, further)) * dt, 0, 24); bowed = Follow(want + further, dt);
            turned = Quaternion.Normalize(Y(yaw + 3.0f * MathF.Sin(a) * rides) * X(bowed * .42f + pitch * -.35f) * Zed(-leanBy * .7f - rests * still * .25f + 2.0f * MathF.Sin(a) * rides * (1 + rises)));
        }
        static int stackalloc_() => 0;

        // ---- sideways on a board, the left foot ahead
        void Board(Span<Foot> f, out Vector3 hip, out Quaternion turned, out float bowed, out float faces, out float leans, out float chests) {
            var p = m.Push; float P(float a, float b) => p < 0 ? 0 : Ease((p - a) / (b - a)); var opens = p < 0 ? 0 : P(0, .22f) * (1 - P(.72f, 1)); var off = p < 0 ? 0 : P(.06f, .20f) * (1 - P(.70f, .92f)); var open = MathF.Max(opens, still * .80f);
            faces = Mix(-66, -14, open); chests = Mix(30, 8, open); var deck = r.Deck; var tail = r.Back - .055f; var pops = m.Up * Math.Clamp(1 - m.Air * 5, 0, 1);
            // on it: over the bolts ahead, on the tail behind; their own width on a small one
            var ahead = new Vector3(Mix(r.Front - .045f, r.Front - .075f, open), Mix(-.012f, 0, open), deck + .002f); var front = new Foot(Trod(ahead), Quaternion.Normalize(base_ * Zed(-rolls) * Y(Mix(-58, -9, open)) * X(pops * 14)), Way(Mix(.30f, 1, open), Mix(-1, -.05f, open), .15f));
            var behind = new Vector3(tail + .02f, -.010f, deck + .006f); var back = new Foot(Trod(behind), Quaternion.Normalize(base_ * Zed(-rolls) * Y(-82) * X(pops * 18)), Way(-.12f, -1, .15f));
            // the push: down beside the front foot, back along the ground, up behind and on again
            if(p >= 0) {
                var sweep = P(.24f, .60f); var gone = P(.58f, .80f); var x = Mix(Mix(.24f, -.50f, sweep), tail, gone); var y = Mix(-.205f, -.03f, gone); var up = (.10f * MathF.Sin(MathF.PI * P(.06f, .24f)) + .18f * MathF.Sin(MathF.PI * P(.58f, .90f))) * Legs; var heel = Mix(-6, 34, P(.40f, .62f)) * (1 - P(.72f, .9f)) + 26 * MathF.Sin(MathF.PI * P(.60f, .9f));
                var on = new Foot(Ground(x, y) + Vector3.UnitY * (up + deck * k * gone), Quaternion.Normalize(Y(yaw + Mix(-6, -70, gone)) * X(heel)), Way(1, -.10f, .1f), 22 * P(.44f, .60f) * (1 - gone)); back = Between(back, on, off);
            }
            // stood still: a foot on it, the other one on the ground, the weight on that
            var down = new Foot(Ground(-.020f, -.215f), Quaternion.Normalize(Y(yaw - 16)), Way(1, -.12f, .1f)); if(still > 0) { back = Between(back, down, still); back = back with { Ball = back.Ball + Vector3.UnitY * (.08f * Legs * MathF.Sin(MathF.PI * still)) }; }
            (f[0], f[1]) = (front, back);
            // (a kickflip: both feet well clear of it while it goes round)
            if(m.Flip is > 0 and < 1) { var clear = Vector3.UnitY * (.085f * Legs * MathF.Sin(MathF.PI * m.Flip)); f[0] = f[0] with { Ball = f[0].Ball + clear }; f[1] = f[1] with { Ball = f[1].Ball + clear }; }
            var deep = Math.Clamp(.055f + .030f * MathF.Abs(m.Lean) * 3 + m.Crouch * .22f + opens * .045f + m.Tuck * .015f, 0, .34f) * rides + m.Crouch * .05f * still; var height = Legs * (1 - deep) - sits * .10f; var hx = Mix(Mix(-.045f, .105f, opens), -.045f, still); var hy = Mix(.018f, Mix(.0f, -.105f, still), open) - leanBy * -.0016f;
            hip = Ground(hx, hy) + Vector3.UnitY * (height + (deck * k + .002f) * Mix(1, .08f, still)); hip = hip with { Y = hip.Y + m.Tuck * 0 }; if(m.Up > 0) hip.Y = MathF.Max(hip.Y, where.Y + sole + deck * k + Legs * .58f);
            hip += Way(0, 1, 0) * (leanBy * .0042f * Legs); leans = -leanBy * .35f; bowed = Mix(Mix(9, 17, opens), 2, still) + m.Crouch * 24 + m.Tuck * 9 + MathF.Abs(leanBy) * .18f + Math.Clamp(m.Thrust * 1.2f, -5, 7);
            turned = Quaternion.Normalize(Y(yaw + faces) * X(bowed * .40f) * Zed(-leanBy * .5f)); Post = BarsUp = 0;
        }

        // ---- stood on a scooter, one foot ahead of the other, both hands on the bars
        void Scooter(Span<Foot> f, out Vector3 hip, out Quaternion turned, out float bowed) {
            var deck = r.Deck; var p = m.Push; float P(float a, float b) => p < 0 ? 0 : Ease((p - a) / (b - a)); var off = p < 0 ? 0 : P(.04f, .20f) * (1 - P(.70f, .94f));
            f[0] = new(Trod(new(.135f, .022f, deck)), Quaternion.Normalize(base_ * Zed(-rolls) * Y(4)), Way(1, .10f, .1f)); var back = new Foot(Trod(new(-.120f, -.030f, deck)), Quaternion.Normalize(base_ * Zed(-rolls) * Y(-30)), Way(1, -.32f, .1f));
            if(p >= 0) { var sweep = P(.22f, .58f); var gone = P(.56f, .82f); var on = new Foot(Ground(Mix(Mix(.16f, -.46f, sweep), -.16f, gone), Mix(-.190f, -.05f, gone)) + Vector3.UnitY * ((.08f * MathF.Sin(MathF.PI * P(.04f, .22f)) + .13f * MathF.Sin(MathF.PI * P(.56f, .92f))) * Legs + deck * k * gone), Quaternion.Normalize(Y(yaw - 4) * X(Mix(-4, 34, P(.38f, .60f)) * (1 - gone))), Way(1, -.10f, .1f), 20 * P(.42f, .58f) * (1 - gone)); back = Between(back, on, off); }
            var down = new Foot(Ground(-.020f, -.215f), Quaternion.Normalize(Y(yaw - 14)), Way(1, -.12f, .1f)); if(still > 0) { back = Between(back, down, still); back = back with { Ball = back.Ball + Vector3.UnitY * (.07f * Legs * MathF.Sin(MathF.PI * still)) }; } f[1] = back;
            var deep = Math.Clamp(.030f + m.Crouch * .22f + off * .035f + MathF.Abs(m.Lean) * .05f, 0, .34f) * rides + m.Crouch * .05f * still; hip = Ground(Mix(-.045f, -.035f, still) + Math.Clamp(m.Thrust * .010f, -.05f, .05f) + off * .06f, Mix(0, -.085f, still)) + Vector3.UnitY * (Legs * (1 - deep) - sits * .10f + deck * k * Mix(1, .06f, still)); if(m.Up > 0) hip.Y = MathF.Max(hip.Y, where.Y + sole + deck * k + Legs * .62f);
            hip += Way(0, 1, 0) * (leanBy * .0050f * Legs);
            // (its bars come up or down on their stem to where the elbows are easy)
            var elbow = hip.Y + (rest[upper[0]].At.Y - Middle(rest).Y) - upperArm * .93f; var bars = On(r.Bars).Y; var goal = Math.Clamp((elbow - bars) / k, -.42f, .14f + sole / k); BarsUp = BarsUp == 0 ? goal : BarsUp + (goal - BarsUp) * (1 - MathF.Exp(-dt * 2)); var grip = r.Bars + r.HeadWay * BarsUp;
            var want = Reaches(hip, On(grip), On(grip with { Y = -grip.Y }), 1, 40, 0); bowed = Follow(MathF.Max(want, 3), dt) + m.Crouch * 16 + Math.Clamp(m.Thrust * 1.6f, -5, 8) * rides;
            turned = Quaternion.Normalize(Y(yaw - 7 * rides - 4 * still) * X(bowed * .40f) * Zed(-leanBy * .5f));
        }

        // (how far over so that both hands get there with some give left)
        float Reaches(Vector3 hip, Vector3 left, Vector3 right, float least, float most, float more) {
            var arm = (upperArm + lowerArm) * .915f; var m0 = Middle(rest); var shoulder = (rest[upper[0]].At + rest[upper[1]].At) / 2 - m0 + longer.Shoulders - longer.Hips; var wide = MathF.Abs(rest[upper[0]].At.X - rest[upper[1]].At.X) / 2; var goal = (left + right) / 2; var out_ = MathF.Max(0, Vector3.Distance(left, right) / 2 - wide); var flat = MathF.Sqrt(MathF.Max(arm * arm - out_ * out_, .001f)) + palm * .80f;
            var ahead = Vector3.Transform(goal - hip, Quaternion.Inverse(Y(yaw))); for(var b = least; b < most; b += 1.5f) { var s_ = Vector3.Transform(shoulder, X(b * .80f)); var d = ahead - s_; if(MathF.Sqrt(d.Y * d.Y + d.Z * d.Z) <= flat) return b + more; } return most;
        }
        float Follow(float want, float dt_) { lean = lean == 0 ? want : lean + (want - lean) * (1 - MathF.Exp(-dt_ * 9)); return lean; }
    }

    /// <summary>Where on the ride, in somebody's room (the hands').</summary>
    public Vector3 OnIt(Vector3 spot) => RideAt + Vector3.Transform(Of(spot) * Fits, RideTurn);
}

/// <summary>Which of somebody's bones a ride has to do with, and how long their limbs are.</summary>
internal sealed class RideBones {
    internal int Hara { get; } internal int Kosi { get; } internal int Waist { get; } internal int Spine { get; } internal int Chest { get; } internal int Neck { get; } internal int Head { get; }
    internal int[] Thigh { get; } = new int[2]; internal int[] Shin { get; } = new int[2]; internal int[] Foot { get; } = new int[2]; internal int[] Toes { get; } = new int[2];
    internal int[] Collar { get; } = new int[2]; internal int[] Upper { get; } = new int[2]; internal int[] Fore { get; } = new int[2]; internal int[] Hand { get; } = new int[2];
    internal int[,] Finger { get; } = new int[2, 12]; internal int[,] Thumb { get; } = new int[2, 2]; internal int[,] Half { get; } = new int[2, 4];
    internal float UpperLeg { get; } internal float LowerLeg { get; } internal float Ankle { get; } internal float Ball { get; } internal float UpperArm { get; } internal float LowerArm { get; } internal float Palm { get; } internal float Sits { get; }
    internal bool Good { get; }

    internal RideBones(string[] names, RaceBone[] rest) {
        var n = names.Length;
        var ix = new Dictionary<string, int>(); for(var i = 0; i < n; i++) ix.TryAdd(names[i], i); int I(string s) => ix.TryGetValue(s, out var i) ? i : -1;
        (Hara, Kosi, Waist, Spine, Chest, Neck, Head) = (I("n_hara"), I("j_kosi"), I("j_sebo_a"), I("j_sebo_b"), I("j_sebo_c"), I("j_kubi"), I("j_kao"));
        for(var s = 0; s < 2; s++) { var e = s == 0 ? "_l" : "_r"; (Thigh[s], Shin[s], Foot[s], Toes[s]) = (I("j_asi_a" + e), I("j_asi_b" + e), I("j_asi_d" + e), I("j_asi_e" + e)); (Collar[s], Upper[s], Fore[s], Hand[s]) = (I("j_sako" + e), I("j_ude_a" + e), I("j_ude_b" + e), I("j_te" + e));
            var f = 0; foreach(var one in new[] { "hito", "naka", "kusu", "ko" }) { Finger[s, f++] = I($"j_{one}_a{e}"); Finger[s, f++] = I($"j_{one}_b{e}"); Finger[s, f++] = I($"iv_{one}_c{e}"); } (Thumb[s, 0], Thumb[s, 1]) = (I("j_oya_a" + e), I("j_oya_b" + e)); (Half[s, 0], Half[s, 1], Half[s, 2], Half[s, 3]) = (I("n_hte" + e), I("n_hhiji" + e), I("n_hijisoubi" + e), I("n_hkata" + e)); }
        foreach(var must in new[] { Kosi, Waist, Spine, Chest, Neck, Head, Thigh[0], Thigh[1], Shin[0], Shin[1], Foot[0], Foot[1], Upper[0], Upper[1], Fore[0], Fore[1], Hand[0], Hand[1] }) if(must < 0) return;
        (UpperLeg, LowerLeg) = (Far(Thigh[0], Shin[0]), Far(Shin[0], Foot[0])); (UpperArm, LowerArm) = (Far(Upper[0], Fore[0]), Far(Fore[0], Hand[0])); Ankle = MathF.Max(rest[Foot[0]].At.Y, .02f); Ball = Toes[0] >= 0 ? MathF.Max(.02f, rest[Toes[0]].At.Z - rest[Foot[0]].At.Z) : Ankle * 1.4f;
        var mid = I("j_naka_a_l"); Palm = mid >= 0 ? Far(Hand[0], mid) : LowerArm * .42f; if(!(UpperLeg > .02f && LowerLeg > .02f && UpperArm > .02f && LowerArm > .02f)) return; Sits = UpperLeg * .21f;
        Good = true;
        float Far(int a, int b) => Vector3.Distance(rest[a].At, rest[b].At);
    }
}
