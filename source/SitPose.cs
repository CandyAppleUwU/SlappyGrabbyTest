using System;
using System.Collections.Generic;
using System.Numerics;
using static GrabbySlappy.PlainMath;

namespace SlappyProps;

/// <summary>Where a hand rests while somebody sits: under its palm; which way its fingers lie, which way is up there; its elbow over that (on a rim), not hanging down behind.</summary>
public readonly record struct SitHand(Vector3 At, Vector3 Fingers, Vector3 Up, bool Over = false);

// Somebody sat down by the game's own animation, put on a seat of ours: turned the way it faces, their hips where they'd be on it, their feet on what's under them, their arms along its arms if they've nothing in hand.
// How they sit, legs crossed, leaning, is the animation's; only what doesn't fit this seat is changed. Their own room: y up, z ahead, x left; metres as their skeleton's made.
/// <summary>Somebody on a seat: every bone of them.</summary>
public sealed class SitPose {
    private readonly int[] parents; private readonly RaceBone[] rest; private readonly bool[] with; private readonly int kosi, chest; private readonly int[] thigh = new int[2], shin = new int[2], foot = new int[2], collar = new int[2], upper = new int[2], fore = new int[2], hand = new int[2], first = new int[2], last = new int[2], mid = new int[2]; private readonly int root;
    private readonly float upperLeg, lowerLeg, ankle, upperArm, lowerArm, palm; private readonly List<int>[] fingers = [new(), new()]; private readonly HashSet<int> thumb = new();
    public bool Good { get; }
    /// <summary>All that's moved: everything that hangs on their hips.</summary>
    public bool[] Own { get; }
    /// <summary>How far their hips' joints are over what they sit on.</summary>
    public float Flesh => upperLeg * .205f;
    /// <summary>...and how tall they are to be sat: a small one's feet don't reach the ground.</summary>
    public float Legs => upperLeg + lowerLeg + ankle;

    /// <summary>How far out to the side a hand lies with the arm along a rim, nearly straight.</summary>
    public float Span => MathF.Abs(rest[upper[0]].At.X - rest[upper[1]].At.X) / 2 + (upperArm + lowerArm) * .93f;

    public SitPose(string[] names, int[] parents, RaceBone[] rest) {
        (this.parents, this.rest) = (parents, rest); var n = names.Length; (with, Own) = (new bool[n], new bool[n]); var ix = new Dictionary<string, int>(); for(var i = 0; i < n; i++) ix.TryAdd(names[i], i); int I(string s) => ix.TryGetValue(s, out var i) ? i : -1;
        root = I("n_hara"); if(root < 0) root = I("j_kosi"); (kosi, chest) = (I("j_kosi"), I("j_sebo_c")); if(root < 0 || kosi < 0 || chest < 0) return;
        for(var s = 0; s < 2; s++) {
            var e = s == 0 ? "_l" : "_r"; (thigh[s], shin[s], foot[s], collar[s], upper[s], fore[s], hand[s]) = (I("j_asi_a" + e), I("j_asi_b" + e), I("j_asi_d" + e), I("j_sako" + e), I("j_ude_a" + e), I("j_ude_b" + e), I("j_te" + e)); (first[s], mid[s], last[s]) = (I("j_hito_a" + e), I("j_naka_a" + e), I("j_ko_a" + e));
            foreach(var b in new[] { thigh[s], shin[s], foot[s], upper[s], fore[s], hand[s], first[s], mid[s], last[s] }) if(b < 0) return;
        }
        (upperLeg, lowerLeg, ankle) = (Far(thigh[0], shin[0]), Far(shin[0], foot[0]), MathF.Max(.02f, rest[foot[0]].At.Y)); (upperArm, lowerArm, palm) = (Far(upper[0], fore[0]), Far(fore[0], hand[0]), Far(hand[0], mid[0])); if(!(upperLeg > .02f && lowerLeg > .02f && upperArm > .02f && lowerArm > .02f)) return;
        for(var i = 0; i < n; i++) { Own[i] = i == root || parents[i] >= 0 && Own[parents[i]]; for(var s = 0; s < 2; s++) if(i != hand[s] && Under(i, hand[s])) { fingers[s].Add(i); if(names[i].Contains("oya", StringComparison.Ordinal)) thumb.Add(i); } } Good = true;
        float Far(int a, int b) => Vector3.Distance(rest[a].At, rest[b].At); bool Under(int i, int of) { for(; i >= 0; i = parents[i]) if(i == of) return true; return false; }
    }

    /// <summary>now: as the game has them. seat: the point on it that's under their hips; faces: which way it does (radians, left is more); floor: what's under their feet. left, right: what that hand lies on (nothing: as it is).</summary>
    public void Lay(RaceBone[] now, RaceBone[] to, Vector3 seat, float faces, float floor, in SitHand? left, in SitHand? right) {
        var n = rest.Length; Array.Copy(now, to, n); var hips = (to[thigh[0]].At + to[thigh[1]].At) / 2;
        // which way the pelvis looks as it is; round to the way the seat does, hips to where they go
        var is_ = Vector3.Transform(Vector3.UnitZ, now[kosi].Turn * Quaternion.Inverse(rest[kosi].Turn)); var yaw = MathF.Atan2(is_.X, is_.Z); if(MathF.Abs(yaw) > .9f) yaw = 0;
        Moves(to, root, hips, Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces - Math.Clamp(yaw, -.15f, .15f) * 0), seat + Vector3.UnitY * Flesh - hips);
        // the feet: the lower one on the ground, the other with it unless it's meant to be up (one leg over the other)
        float low = MathF.Min(to[foot[0]].At.Y, to[foot[1]].At.Y), stands = floor + ankle; var by = stands - low;
        for(var s = 0; s < 2; s++) {
            var over = to[foot[s]].At.Y - low; var goal = to[foot[s]].At + Vector3.UnitY * (over < .10f ? by - over * .0f : by * .55f); if(over < .10f) goal.Y = stands + over * .8f; var hip = to[thigh[s]].At; if((goal - hip).Length() > (upperLeg + lowerLeg) * .985f) { if(by < 0) continue; }
            // (a low seat: the feet out a little, not the knees up to their ears)
            var ahead = Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces)); if(by > .05f) goal += ahead * (by - .05f) * .8f;
            var knee = to[shin[s]].At; var pole = knee - Vector3.Lerp(hip, to[foot[s]].At, .5f); if(pole.LengthSquared() < 1e-4f) pole = ahead + Vector3.UnitY; Limb(to, thigh[s], shin[s], foot[s], goal, pole, true);
        }
        if(left is { } l) Rests(to, 0, l); if(right is { } r) Rests(to, 1, r);
    }

    /// <summary>A piece of them round something, and along.</summary>
    private void Moves(RaceBone[] to, int from, Vector3 pivot, Quaternion by, Vector3 along) {
        for(var i = 0; i < rest.Length; i++) { with[i] = i == from || i > from && parents[i] >= 0 && with[parents[i]]; if(with[i]) to[i] = new(pivot + Vector3.Transform(to[i].At - pivot, by) + along, Quaternion.Normalize(by * to[i].Turn)); }
    }
    /// <summary>A limb's end there: its two bones turned, whatever hangs on them along; the end keeps how it lies.</summary>
    private void Limb(RaceBone[] to, int a, int b, int c, Vector3 goal, Vector3 pole, bool keeps) {
        var (joint, end) = Bent(to[a].At, goal, Vector3.Distance(rest[a].At, rest[b].At), Vector3.Distance(rest[b].At, rest[c].At), pole, .998f); var had = to[c].Turn;
        Moves(to, a, to[a].At, FromTo(to[b].At - to[a].At, joint - to[a].At), default); Moves(to, b, to[b].At, FromTo(to[c].At - to[b].At, end - to[b].At), default); if(keeps) Moves(to, c, to[c].At, Quaternion.Normalize(had * Quaternion.Inverse(to[c].Turn)), default);
    }
    private void Rests(RaceBone[] to, int s, in SitHand on) {
        var side = s == 0 ? 1f : -1; var ribs = Quaternion.Normalize(to[chest].Turn * Quaternion.Inverse(rest[chest].Turn)); var ahead = Vector3.Normalize(on.Fingers); var up = Vector3.Normalize(on.Up - ahead * Vector3.Dot(on.Up, ahead)); var thumbs = Vector3.Normalize(Vector3.Cross(up, ahead)) * -side;
        // (the palm on it, the wrist a finger over it)
        var wrist = on.At - ahead * palm * .55f + up * palm * .30f; var from = to[upper[s]].At; var reach = (upperArm + lowerArm) * .985f; if(Vector3.Distance(from, wrist) > reach) wrist = from + Vector3.Normalize(wrist - from) * reach;
        var out_ = Vector3.Transform(on.Over ? new Vector3(side * .15f, 1f, -.10f) : new Vector3(side * .55f, -.60f, -.62f), ribs); Limb(to, upper[s], fore[s], hand[s], wrist, out_, false);
        var te = TurnFrame(Vector3.Normalize(rest[mid[s]].At - rest[hand[s]].At), Vector3.Normalize(rest[first[s]].At - rest[last[s]].At), ahead, thumbs); var straight = Quaternion.Normalize(to[hand[s]].Turn * Quaternion.Inverse(rest[hand[s]].Turn));
        // (the forearm goes half of the way round with it)
        var axis = Vector3.Normalize(to[hand[s]].At - to[fore[s]].At); var rel = te * Quaternion.Inverse(straight); var p = Vector3.Dot(new Vector3(rel.X, rel.Y, rel.Z), axis); var twist = Quaternion.Normalize(new Quaternion(axis * p, rel.W)); var half = Quaternion.Slerp(Quaternion.Identity, twist.W < 0 ? -twist : twist, .5f);
        Moves(to, fore[s], to[fore[s]].At, half, default); var at = to[hand[s]].At; to[hand[s]] = new(at, Quaternion.Normalize(te * rest[hand[s]].Turn));
        // the fingers laid down a little over its edge
        var curl = Vector3.Normalize(Vector3.Cross(ahead, -up)); foreach(var f in fingers[s]) { var deep = 0; for(var i = f; i != hand[s] && i >= 0; i = parents[i]) deep++; var bend = Quaternion.CreateFromAxisAngle(curl, (thumb.Contains(f) ? 3f * deep : deep == 1 ? 9f : deep == 2 ? 24f : 40f) * MathF.PI / 180); var up_ = parents[f]; to[f] = new(to[up_].At + Vector3.Transform(rest[f].At - rest[up_].At, Quaternion.Normalize(to[up_].Turn * Quaternion.Inverse(rest[up_].Turn))), Quaternion.Normalize(bend * te * rest[f].Turn)); }
    }
}
