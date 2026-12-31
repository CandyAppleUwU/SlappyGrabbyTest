using System;
using System.Collections.Generic;
using System.Numerics;
using static GrabbySlappy.PlainMath;

namespace SlappyProps;

// Their own room: y up, z ahead, x left, metres as their skeleton's made. Whoever makes a pose says where the hips are and how the pelvis is turned, then the back, the head, where each ankle and wrist goes; the joints
// between are APE's (Bent). What isn't said goes with what it hangs on, so faces, hair and clothes stay the game's.
/// <summary>Somebody's whole body, put together from where its hips, feet and hands are to be.</summary>
public sealed class WholeStance {
    private readonly int[] parents; private readonly RaceBone[] rest; private readonly Quaternion[] turn; private readonly bool[] set; private readonly Vector3[] at;
    private readonly RideBones its; private readonly List<(int Bone, int Side, float Of)> skirts = new(); private readonly Vector3 middle; private Vector3 hips;
    public bool Good { get; }
    /// <summary>What it says anything of.</summary>
    public bool[] Own { get; }

    // ---- their measures
    public float LegLong => its.UpperLeg + its.LowerLeg;
    public float Thigh => its.UpperLeg;
    public float Shin => its.LowerLeg;
    public float ArmLong => its.UpperArm + its.LowerArm;
    public float UpperArm => its.UpperArm;
    public float LowerArm => its.LowerArm;
    public float Ankle => its.Ankle;
    /// <summary>How high the hips' joints are when they stand; how much further up the shoulders, the chin; how far to the side a shoulder is.</summary>
    public float HipsHigh => middle.Y;
    public float Shoulders { get; }
    public float Chin { get; }
    public float Broad { get; }
    /// <summary>How thick they are from the hips' joints to what they sit on; to what they lie on.</summary>
    public float Sits => its.Sits;
    public float Lies => its.Sits * .98f;

    public WholeStance(string[] names, int[] parents, RaceBone[] rest) {
        (this.parents, this.rest) = (parents, rest); var n = names.Length; (Own, set, turn, at) = (new bool[n], new bool[n], new Quaternion[n], new Vector3[n]);
        its = new(names, rest); if(!its.Good) return;
        middle = (rest[its.Thigh[0]].At + rest[its.Thigh[1]].At) / 2; Shoulders = rest[its.Upper[0]].At.Y - middle.Y; Chin = rest[its.Head].At.Y - middle.Y; Broad = MathF.Abs(rest[its.Upper[0]].At.X - rest[its.Upper[1]].At.X) / 2;
        foreach(var b in new[] { its.Hara, its.Kosi, its.Waist, its.Spine, its.Chest, its.Neck, its.Head }) if(b >= 0) Own[b] = true;
        foreach(var two in new[] { its.Thigh, its.Shin, its.Foot, its.Collar, its.Upper, its.Fore, its.Hand }) foreach(var b in two) if(b >= 0) Own[b] = true;
        for(var s = 0; s < 2; s++) { for(var i = 0; i < 12; i++) if(its.Finger[s, i] >= 0) Own[its.Finger[s, i]] = true; for(var i = 0; i < 2; i++) if(its.Thumb[s, i] >= 0) Own[its.Thumb[s, i]] = true; }
        // (the second half of a knee, the toes: the game bends those as well, and whatever it plays under this would go on in them, the shin one way and the foot another)
        for(var i = 0; i < n; i++) if(names[i].StartsWith("j_asi_c_", StringComparison.Ordinal) || names[i].StartsWith("j_asi_e_", StringComparison.Ordinal)) Own[i] = true;
        for(var i = 0; i < n; i++) if(names[i].StartsWith("j_sk_", StringComparison.Ordinal) && names[i].Length > 8 && names[i][7] == 'a' && names[i][5] is 'f' or 's') { skirts.Add((i, names[i].EndsWith("_l", StringComparison.Ordinal) ? 0 : 1, names[i][5] == 'f' ? .86f : .60f)); Own[i] = true; }
        Good = true;
    }

    public static Quaternion X(float degrees) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, degrees * MathF.PI / 180);
    public static Quaternion Y(float degrees) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * MathF.PI / 180);
    public static Quaternion Z(float degrees) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, degrees * MathF.PI / 180);
    private void Set(int bone, Quaternion to) { if(bone >= 0) (turn[bone], set[bone]) = (Quaternion.Normalize(to), true); }
    private void Run() {
        for(var i = 0; i < parents.Length; i++) {
            var p = parents[i]; if(!set[i]) turn[i] = p >= 0 ? turn[p] : Quaternion.Identity;
            at[i] = i == its.Hara || i == its.Kosi || i == its.Waist ? hips + Vector3.Transform(rest[i].At - middle, turn[i == its.Hara && its.Hara >= 0 ? i : its.Kosi]) : p >= 0 ? at[p] + Vector3.Transform(rest[i].At - rest[p].At, turn[p]) : rest[i].At;
        }
    }

    /// <summary>Begun: the hips' joints' middle there, the pelvis turned so (from standing straight, looking ahead).</summary>
    public WholeStance At(Vector3 hips, Quaternion pelvis) { this.hips = hips; Array.Clear(set); Fingers(0, 1).Fingers(1, 1); Set(its.Hara, pelvis); Set(its.Kosi, pelvis); Run(); return this; }
    /// <summary>The chest turned so, the back between it and the pelvis bent evenly; the head.</summary>
    public WholeStance Back(Quaternion chest, Quaternion head) {
        var from = turn[its.Kosi]; Set(its.Waist, Quaternion.Slerp(from, chest, .30f)); Set(its.Spine, Quaternion.Slerp(from, chest, .68f)); Set(its.Chest, chest); Set(its.Neck, Quaternion.Slerp(chest, head, .45f)); Set(its.Head, head);
        foreach(var c in its.Collar) if(c >= 0) Set(c, chest); Run(); return this;
    }
    /// <summary>Both shoulders drawn up by so much (degrees).</summary>
    public WholeStance Shrugs(Quaternion chest, float up) { for(var s = 0; s < 2; s++) if(its.Collar[s] >= 0) Set(its.Collar[s], chest * Z(Way(s) * up)); Run(); return this; }
    public Quaternion Pelvis => turn[its.Kosi];
    public Quaternion Chest => turn[its.Chest];
    public Vector3 Hip(int side) => at[its.Thigh[side]];
    public Vector3 Shoulder(int side) => at[its.Upper[side]];
    public Vector3 HeadAt => at[its.Head];
    /// <summary>1: to their left; -1.</summary>
    public static float Way(int side) => side == 0 ? 1 : -1;

    /// <summary>A leg: its ankle there, its knee out that way, the foot turned so.</summary>
    public void Leg(int side, Vector3 ankle, Vector3 knee, Quaternion foot) {
        int a = its.Thigh[side], b = its.Shin[side], c = its.Foot[side]; var hip = at[a]; var (joint, end) = Bent(hip, ankle, its.UpperLeg, its.LowerLeg, knee, .998f);
        var pelvis = turn[its.Kosi]; var up = Along(Vector3.Transform(rest[b].At - rest[a].At, pelvis), joint - hip, pelvis, knee); var low = Along(Vector3.Transform(rest[c].At - rest[b].At, up), end - joint, up, knee);
        Set(a, up); Set(b, low); Set(c, Within(low, foot)); foreach(var (bone, s, of) in skirts) if(s == side) Set(bone, Quaternion.Slerp(pelvis, up, of)); Run();
    }
    /// <summary>A foot no further up to the shin, nor down from it, than an ankle goes.</summary>
    private static Quaternion Within(Quaternion shin, Quaternion foot) {
        var rel = Quaternion.Normalize(Quaternion.Inverse(shin) * foot); if(rel.W < 0) rel = -rel; var bent = 2 * MathF.Atan2(rel.X, rel.W) * 180 / MathF.PI; var may = Math.Clamp(bent, AnkleUp, AnkleDown);
        return may == bent ? foot : Quaternion.Normalize(shin * X(may - bent) * rel);
    }
    private const float AnkleUp = -24, AnkleDown = 58;      // (degrees)
    /// <summary>The foot on from the shin as when they stand, pointed by so much (degrees).</summary>
    public Quaternion FootOn(int side, float points) => turn[its.Shin[side]] * X(points);
    public void Foot(int side, float points) { Set(its.Foot[side], FootOn(side, points)); Run(); }

    /// <summary>An arm: its wrist there, its elbow out that way; the hand's fingers along one way, its palm to another (none: on as the forearm goes).</summary>
    public void Arm(int side, Vector3 wrist, Vector3 elbow, Vector3 fingers = default, Vector3 palm = default) {
        int a = its.Upper[side], b = its.Fore[side], c = its.Hand[side], f = its.Finger[side, 3], first = its.Finger[side, 0], last = its.Finger[side, 9]; var from = at[a]; var (joint, end) = Bent(from, wrist, its.UpperArm, its.LowerArm, elbow, .992f);
        var had = turn[its.Chest]; var up = Quaternion.Normalize(FromTo(Vector3.Transform(rest[b].At - rest[a].At, had), joint - from) * had); var low = Quaternion.Normalize(FromTo(Vector3.Transform(rest[c].At - rest[b].At, up), end - joint) * up);
        Set(a, up); Set(b, low); Set(c, low);
        if(fingers != default && palm != default && f >= 0 && first >= 0 && last >= 0) {
            var along = rest[f].At - rest[c].At; var thumbs = rest[first].At - rest[last].At; var faces = Vector3.Cross(Vector3.Normalize(along), Vector3.Normalize(thumbs)) * Way(side); fingers = Vector3.Normalize(fingers); palm = Vector3.Normalize(palm - fingers * Vector3.Dot(palm, fingers));
            var hand = TurnFrame(Vector3.Normalize(along), Vector3.Normalize(faces), fingers, palm); Set(c, hand);
            // (the forearm goes round with it, half of the way)
            var axis = Vector3.Normalize(end - joint); var rel = hand * Quaternion.Inverse(low); var p = Vector3.Dot(new Vector3(rel.X, rel.Y, rel.Z), axis); var twist = Quaternion.Normalize(new Quaternion(axis * p, rel.W)); Set(b, Quaternion.Slerp(Quaternion.Identity, twist.W < 0 ? -twist : twist, .5f) * low);
        }
        Curls(side, turn[c]);
        Run();
    }

    /// <summary>(Before that arm's put anywhere) how far its fingers are bent: 1 as in a hand that's let hang, 0 straight; how far the thumb's in to them.</summary>
    public WholeStance Fingers(int side, float curl, float thumb = .5f) { (curls[side], thumbs[side]) = (curl, thumb); return this; }
    private readonly float[] curls = [1, 1], thumbs = [.5f, .5f];
    // (each joint on from the one before it, about the line across the palm; the outer fingers further than the first one)
    private void Curls(int side, Quaternion hand) {
        int c = its.Hand[side], mid = its.Finger[side, 3], first = its.Finger[side, 0], last = its.Finger[side, 9]; if(mid < 0 || first < 0 || last < 0) return;
        var along = Vector3.Normalize(rest[mid].At - rest[c].At); var over = Vector3.Normalize(rest[first].At - rest[last].At); var faces = Vector3.Normalize(Vector3.Cross(along, over) * Way(side)); var across = Vector3.Normalize(Vector3.Cross(along, faces));
        for(var f = 0; f < 4; f++) {
            Quaternion By(float degrees) => hand * Quaternion.CreateFromAxisAngle(across, degrees * curls[side] * MathF.PI / 180); float a = 13 + 4 * f, b = a + 20 + 3 * f, d = b + 13 + 2 * f;
            Set(its.Finger[side, f * 3], By(a)); Set(its.Finger[side, f * 3 + 1], By(b)); Set(its.Finger[side, f * 3 + 2], By(d));
        }
        int root = its.Thumb[side, 0], tip = its.Thumb[side, 1]; if(root < 0 || tip < 0) return;
        var in_ = FromTo(Vector3.Normalize(rest[tip].At - rest[root].At), Vector3.Normalize(along + faces * .45f + over * .25f)); Set(root, hand * Quaternion.Slerp(Quaternion.Identity, in_, thumbs[side] * .7f)); Set(tip, hand * Quaternion.Slerp(Quaternion.Identity, in_, MathF.Min(thumbs[side] * 1.3f, 1)));
    }

    /// <summary>All of it, as bones.</summary>
    public void To(RaceBone[] to) { for(var i = 0; i < parents.Length; i++) to[i] = new(at[i], Quaternion.Normalize(turn[i] * rest[i].Turn)); }

    private static Quaternion Along(Vector3 from, Vector3 to, Quaternion had, Vector3 front) {
        var q = Quaternion.Normalize(FromTo(from, to) * had); var axis = Vector3.Normalize(to); var is_ = Vector3.Transform(Vector3.UnitZ, q); is_ -= axis * Vector3.Dot(is_, axis); front -= axis * Vector3.Dot(front, axis); if(is_.LengthSquared() < .01f || front.LengthSquared() < .01f) return q;
        var a = MathF.Atan2(Vector3.Dot(Vector3.Cross(is_, front), axis), Vector3.Dot(is_, front)); return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis, Math.Clamp(a, -1.2f, 1.2f)) * q);
    }
}
