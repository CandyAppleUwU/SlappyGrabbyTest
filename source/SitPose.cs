using System;
using System.Collections.Generic;
using System.Numerics;
using Ape.Posing;
using static GrabbySlappy.PlainMath;

namespace SlappyProps;

/// <summary>Where a hand rests while somebody sits: under its palm; which way its fingers lie, which way is up there; its elbow over that (on a rim), not hanging down behind; or right there.</summary>
public readonly record struct SitHand(Vector3 At, Vector3 Fingers, Vector3 Up, bool Over = false, Vector3? Elbow = null);

// Somebody sat down by the game's own animation, put on a seat of ours: turned the way it faces, their hips where they'd be on it, their feet on what's under them, their arms along its arms if they've nothing in hand.
// How they sit, legs crossed, leaning, is the animation's; only what doesn't fit this seat is changed. Their own room: y up, z ahead, x left; metres as their skeleton's made.
/// <summary>Somebody on a seat: every bone of them.</summary>
public sealed class SitPose {
    private readonly int[] parents; private readonly RaceBone[] rest; private readonly bool[] with; private readonly int kosi, chest, spine, neck, head; private readonly int[] thigh = new int[2], shin = new int[2], foot = new int[2], collar = new int[2], upper = new int[2], fore = new int[2], hand = new int[2], first = new int[2], last = new int[2], mid = new int[2]; private readonly int root;
    private readonly float upperLeg, lowerLeg, ankle, upperArm, lowerArm, palm; private readonly List<int>[] fingers = [new(), new()]; private readonly HashSet<int> thumb = new();
    public bool Good { get; }
    /// <summary>All that's moved: everything that hangs on their hips.</summary>
    public bool[] Own { get; }
    /// <summary>How far their hips' joints are over what they sit on.</summary>
    public float Flesh => upperLeg * .205f;
    /// <summary>...and how tall they are to be sat: a small one's feet don't reach the ground.</summary>
    public float Legs => upperLeg + lowerLeg + ankle;

    /// <summary>How high their shoulders are over what they sit on; how high the top of their legs is.</summary>
    public float Torso => rest[upper[0]].At.Y - rest[thigh[0]].At.Y + Flesh;
    public float Thigh => Flesh * 2;
    public float Shin => lowerLeg + ankle;
    public float ThighBone => upperLeg;
    public float UpperArm => upperArm;
    public float LowerArm => lowerArm;
    public float Palm => palm;

    /// <summary>How far out to the side a hand lies with the arm along a rim, nearly straight.</summary>
    public float Span => MathF.Abs(rest[upper[0]].At.X - rest[upper[1]].At.X) / 2 + (upperArm + lowerArm) * .93f;

    public SitPose(string[] names, int[] parents, RaceBone[] rest) {
        (this.parents, this.rest) = (parents, rest); var n = names.Length; (with, Own) = (new bool[n], new bool[n]); var ix = new Dictionary<string, int>(); for(var i = 0; i < n; i++) ix.TryAdd(names[i], i); int I(string s) => ix.TryGetValue(s, out var i) ? i : -1;
        root = I("n_hara"); if(root < 0) root = I("j_kosi"); (kosi, chest) = (I("j_kosi"), I("j_sebo_c")); (spine, neck, head) = (I("j_sebo_a"), I("j_kubi"), I("j_kao")); if(root < 0 || kosi < 0 || chest < 0) return;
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
    /// <summary>...as they sit on the ground, up on it: all of them as they are, the hips where they go. Neither foot's asked for the floor.</summary>
    public void Grounds(RaceBone[] now, RaceBone[] to, Vector3 seat, float faces) {
        var hips = Hips(now); var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces);
        // (as high as that has them over the ground: on their way to it from standing it'd be far too high)
        var at = seat + Vector3.UnitY * Math.Clamp(hips.Y, Flesh, Flesh + upperLeg * .22f);
        for(var i = 0; i < rest.Length; i++) to[i] = Own[i] ? new(at + Vector3.Transform(now[i].At - hips, round), Quaternion.Normalize(round * now[i].Turn)) : now[i];
    }
    /// <summary>One arm of somebody laid already.</summary>
    public void Arm(RaceBone[] to, int side, in SitHand on) => Rests(to, side, on);
    public Vector3 Shoulder(RaceBone[] to, int side) => to[upper[side]].At;

    /// <summary>Leant back from the hips by so much (radians), with something behind them. The head stays up.</summary>
    public void LeansBack(RaceBone[] to, float faces, float by) {
        if(spine < 0 || by == 0) return; var side = Vector3.Transform(-Vector3.UnitX, Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces));
        Moves(to, spine, to[spine].At, Quaternion.CreateFromAxisAngle(side, by), default); if(neck >= 0) Moves(to, neck, to[neck].At, Quaternion.CreateFromAxisAngle(side, -by * .7f), default);
    }

    /// <summary>Asleep where they sit: bent over their knees (radians, all of the back together), a little to one side (left is more).</summary>
    public void Slumps(RaceBone[] to, float faces, float over_, float aside) {
        if(spine < 0) return; var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces); var by = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.Transform(Vector3.UnitZ, round), -aside / 3) * Quaternion.CreateFromAxisAngle(Vector3.Transform(Vector3.UnitX, round), over_ / 3));
        Moves(to, spine, to[spine].At, by, default); var middle = parents[chest]; if(middle != spine) Moves(to, middle, to[middle].At, by, default); Moves(to, chest, to[chest].At, by, default);
    }
    /// <summary>...and where a hand of theirs hangs then: straight down beside their knee, on the ground if it gets there.</summary>
    public SitHand Hangs(RaceBone[] to, int side, float faces, float floor) {
        var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces); var out_ = Vector3.Transform(side == 0 ? Vector3.UnitX : -Vector3.UnitX, round); var at = to[upper[side]].At + out_ * (palm * .8f) - Vector3.UnitY * ((upperArm + lowerArm) * .95f + palm * .5f);
        return new(at with { Y = MathF.Max(at.Y, floor + palm * .4f) }, Vector3.Normalize(-Vector3.UnitY + Vector3.Transform(Vector3.UnitZ, round) * .12f), out_);
    }

    /// <summary>What does an emote (stands) from the hips up, on whoever sits: so much of it.</summary>
    public void Over(RaceBone[] sits, RaceBone[] stands, RaceBone[] into, float much) => From(spine < 0 ? -1 : parents[spine], spine, sits, stands, into, much);
    /// <summary>...with the arms and the head only, on whoever lies: their back stays on what it's on.</summary>
    public void OverChest(RaceBone[] lies, RaceBone[] stands, RaceBone[] into, float much) => From(chest, -1, lies, stands, into, much);
    /// <summary>first: all that hangs on that one; -1: on from itself.</summary>
    private void From(int from, int first, RaceBone[] sits, RaceBone[] stands, RaceBone[] into, float much) {
        var by = from < 0 ? Quaternion.Identity : Quaternion.Normalize(sits[from].Turn * Quaternion.Inverse(stands[from].Turn));
        for(var i = 0; i < rest.Length; i++) {
            with[i] = from >= 0 && ((first < 0 ? parents[i] == from : i == first) || parents[i] >= 0 && with[parents[i]]); if(!with[i]) { into[i] = sits[i]; continue; }
            var at = sits[from].At + Vector3.Transform(stands[i].At - stands[from].At, by);
            into[i] = new(Vector3.Lerp(sits[i].At, at, much), Quaternion.Slerp(sits[i].Turn, Quaternion.Normalize(by * stands[i].Turn), much));
        }
    }

    /// <summary>Where the middle of their hips' joints is, of what they're on in that; how high it is of how high it'd be stood straight.</summary>
    public Vector3 Hips(RaceBone[] of) => (of[thigh[0]].At + of[thigh[1]].At) / 2;
    public float High(RaceBone[] of) => Hips(of).Y / MathF.Max((rest[thigh[0]].At.Y + rest[thigh[1]].At.Y) / 2, .01f);
    /// <summary>An animation as it is, all of it, only put somewhere: what's at that spot in it (pin) goes over the seat, turned the way it faces.</summary>
    public void Put(RaceBone[] plays, RaceBone[] to, bool[] own, Vector3 pin, Vector3 seat, float faces) {
        var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces); var at = seat + Vector3.UnitY * Flesh;
        for(var i = 0; i < rest.Length; i++) to[i] = own[i] ? new(at + Vector3.Transform(plays[i].At - pin, round), Quaternion.Normalize(round * plays[i].Turn)) : plays[i];
    }

    // ---- their head: the game's own turning of it, only aimed from where they are
    private Quaternion Of(RaceBone[] of, int bone) => Quaternion.Normalize(of[bone].Turn * Quaternion.Inverse(rest[bone].Turn));
    /// <summary>Which way the game's to have them look, as they stand for it (raw), so that they look at that spot once they're put so (to): whatever's been done to the head on the way, undone.</summary>
    public Vector3 Aim(RaceBone[] raw, RaceBone[] to, Vector3 at) => head < 0 ? Vector3.UnitZ : Vector3.Transform(at - to[head].At, Quaternion.Normalize(raw[head].Turn * Quaternion.Inverse(to[head].Turn)));
    /// <summary>The same for a pose that has nothing of the game's in it, somebody lying: the game's neck and head on top of how those lie, by so much.</summary>
    public Vector3 Glance(RaceBone[] raw, RaceBone[] to, Vector3 at, float much) {
        if(neck < 0 || head < 0) return Vector3.UnitZ; Quaternion lies = Of(to, head), bends = Of(to, neck); var way = Vector3.Transform(at - to[head].At, Quaternion.Inverse(lies));
        // (the neck's part in the head's own axes, the head's after it: both together are the head's way to lie and the game's turn)
        var over = Quaternion.Normalize(Quaternion.Inverse(bends) * lies); var first = Quaternion.Slerp(Quaternion.Identity, Of(raw, neck), much); var all = Quaternion.Slerp(Quaternion.Identity, Of(raw, head), much);
        Moves(to, neck, to[neck].At, Quaternion.Normalize(lies * first * Quaternion.Inverse(over) * Quaternion.Inverse(bends)), default); Moves(to, head, to[head].At, Quaternion.Normalize(lies * all * Quaternion.Inverse(Of(to, head))), default); return way;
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
        var out_ = Vector3.Transform(on.Over ? new Vector3(side * .15f, 1f, -.10f) : new Vector3(side * .55f, -.60f, -.62f), ribs); if(on.Elbow is { } joint) out_ = joint - (from + wrist) / 2; Limb(to, upper[s], fore[s], hand[s], wrist, out_, false);
        var te = TurnFrame(Vector3.Normalize(rest[mid[s]].At - rest[hand[s]].At), Vector3.Normalize(rest[first[s]].At - rest[last[s]].At), ahead, thumbs); var straight = Quaternion.Normalize(to[hand[s]].Turn * Quaternion.Inverse(rest[hand[s]].Turn));
        // (the forearm goes half of the way round with it)
        var axis = Vector3.Normalize(to[hand[s]].At - to[fore[s]].At); var rel = te * Quaternion.Inverse(straight); var p = Vector3.Dot(new Vector3(rel.X, rel.Y, rel.Z), axis); var twist = Quaternion.Normalize(new Quaternion(axis * p, rel.W)); var half = Quaternion.Slerp(Quaternion.Identity, twist.W < 0 ? -twist : twist, .5f);
        Moves(to, fore[s], to[fore[s]].At, half, default); var at = to[hand[s]].At; to[hand[s]] = new(at, Quaternion.Normalize(te * rest[hand[s]].Turn));
        // the fingers laid down a little over its edge
        var curl = Vector3.Normalize(Vector3.Cross(ahead, -up)); foreach(var f in fingers[s]) { var deep = 0; for(var i = f; i != hand[s] && i >= 0; i = parents[i]) deep++; var bend = Quaternion.CreateFromAxisAngle(curl, (thumb.Contains(f) ? 3f * deep : deep == 1 ? 9f : deep == 2 ? 24f : 40f) * MathF.PI / 180); var up_ = parents[f]; to[f] = new(to[up_].At + Vector3.Transform(rest[f].At - rest[up_].At, Quaternion.Normalize(to[up_].Turn * Quaternion.Inverse(rest[up_].Turn))), Quaternion.Normalize(bend * te * rest[f].Turn)); }
    }
}
