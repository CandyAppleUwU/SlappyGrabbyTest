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
    private readonly int[] parents; private readonly RaceBone[] rest; private readonly bool[] with; private readonly int kosi, chest, spine, neck, head; private readonly bool[] over; private readonly int[] thigh = new int[2], shin = new int[2], foot = new int[2], collar = new int[2], upper = new int[2], fore = new int[2], hand = new int[2], first = new int[2], last = new int[2], mid = new int[2]; private readonly int root;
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
        (this.parents, this.rest) = (parents, rest); var n = names.Length; (with, Own, over) = (new bool[n], new bool[n], new bool[n]); var ix = new Dictionary<string, int>(); for(var i = 0; i < n; i++) ix.TryAdd(names[i], i); int I(string s) => ix.TryGetValue(s, out var i) ? i : -1;
        root = I("n_hara"); if(root < 0) root = I("j_kosi"); (kosi, chest) = (I("j_kosi"), I("j_sebo_c")); (spine, neck, head) = (I("j_sebo_a"), I("j_kubi"), I("j_kao")); if(root < 0 || kosi < 0 || chest < 0) return;
        for(var s = 0; s < 2; s++) {
            var e = s == 0 ? "_l" : "_r"; (thigh[s], shin[s], foot[s], collar[s], upper[s], fore[s], hand[s]) = (I("j_asi_a" + e), I("j_asi_b" + e), I("j_asi_d" + e), I("j_sako" + e), I("j_ude_a" + e), I("j_ude_b" + e), I("j_te" + e)); (first[s], mid[s], last[s]) = (I("j_hito_a" + e), I("j_naka_a" + e), I("j_ko_a" + e));
            foreach(var b in new[] { thigh[s], shin[s], foot[s], upper[s], fore[s], hand[s], first[s], mid[s], last[s] }) if(b < 0) return;
        }
        (upperLeg, lowerLeg, ankle) = (Far(thigh[0], shin[0]), Far(shin[0], foot[0]), MathF.Max(.02f, rest[foot[0]].At.Y)); (upperArm, lowerArm, palm) = (Far(upper[0], fore[0]), Far(fore[0], hand[0]), Far(hand[0], mid[0])); if(!(upperLeg > .02f && lowerLeg > .02f && upperArm > .02f && lowerArm > .02f)) return;
        for(var i = 0; i < n; i++) { Own[i] = i == root || parents[i] >= 0 && Own[parents[i]]; over[i] = i == spine || parents[i] >= 0 && over[parents[i]]; for(var s = 0; s < 2; s++) if(i != hand[s] && Under(i, hand[s])) { fingers[s].Add(i); if(names[i].Contains("oya", StringComparison.Ordinal)) thumb.Add(i); } } Good = true;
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
    /// <summary>One arm of somebody laid already.</summary>
    public void Arm(RaceBone[] to, int side, in SitHand on) => Rests(to, side, on);
    public Vector3 Shoulder(RaceBone[] to, int side) => to[upper[side]].At;

    /// <summary>Leant back from the hips by so much (radians), with something behind them. The head stays up.</summary>
    public void LeansBack(RaceBone[] to, float faces, float by) {
        if(spine < 0 || by == 0) return; var side = Vector3.Transform(-Vector3.UnitX, Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces));
        Moves(to, spine, to[spine].At, Quaternion.CreateFromAxisAngle(side, by), default); if(neck >= 0) Moves(to, neck, to[neck].At, Quaternion.CreateFromAxisAngle(side, -by * .7f), default);
    }

    /// <summary>What does an emote (stands) from the hips up, on whoever sits: so much of it.</summary>
    public void Over(RaceBone[] sits, RaceBone[] stands, RaceBone[] into, float much) {
        var from = spine < 0 ? -1 : parents[spine]; var by = from < 0 ? Quaternion.Identity : Quaternion.Normalize(sits[from].Turn * Quaternion.Inverse(stands[from].Turn));
        for(var i = 0; i < rest.Length; i++) {
            if(from < 0 || !over[i]) { into[i] = sits[i]; continue; }
            var at = sits[from].At + Vector3.Transform(stands[i].At - stands[from].At, by);
            into[i] = new(Vector3.Lerp(sits[i].At, at, much), Quaternion.Slerp(sits[i].Turn, Quaternion.Normalize(by * stands[i].Turn), much));
        }
    }

    /// <summary>What an emote does with their hips, legs and feet (stands: as the game has it, on their feet), on somebody who's sat: each as far from the way it is there as it's from standing straight. So much of it.</summary>
    public void Loose(RaceBone[] to, RaceBone[] stands, float faces, float much, float floor) {
        // (the hips as they go in it: tipped, turned, to a side, up off the seat. Never down through that)
        var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces); var tips = Within(Quaternion.Normalize(stands[kosi].Turn * Quaternion.Inverse(rest[kosi].Turn)), much); var hips = (to[thigh[0]].At + to[thigh[1]].At) / 2;
        var sway = ((stands[thigh[0]].At + stands[thigh[1]].At) - (rest[thigh[0]].At + rest[thigh[1]].At)) / 2; sway.Y = MathF.Max(0, sway.Y);
        Moves(to, root, hips, Quaternion.Normalize(round * tips * Quaternion.Inverse(round)), Vector3.Transform(sway, round) * (much * upperLeg / .42f));
        for(var s = 0; s < 2; s++) {
            Joint(thigh[s]); Joint(shin[s]); Joint(foot[s]);
            // (not through what's under them)
            if(to[foot[s]].At.Y < floor + ankle) { var knee = to[shin[s]].At - Vector3.Lerp(to[thigh[s]].At, to[foot[s]].At, .5f); if(knee.LengthSquared() < 1e-4f) knee = Vector3.Transform(Vector3.UnitZ, round); Limb(to, thigh[s], shin[s], foot[s], to[foot[s]].At with { Y = floor + ankle }, knee, true); }
        }
        void Joint(int i) {
            var up = parents[i]; if(up < 0) return; var made = Quaternion.Inverse(rest[up].Turn) * rest[i].Turn; var does = Quaternion.Inverse(stands[up].Turn) * stands[i].Turn;
            var by = Within(Quaternion.Normalize(Quaternion.Inverse(made) * does), much); Moves(to, i, to[i].At, Quaternion.Normalize(to[i].Turn * by * Quaternion.Inverse(to[i].Turn)), default);
        }
    }
    /// <summary>So much of a turn.</summary>
    private static Quaternion Within(Quaternion by, float much) => much >= 1 ? by : Quaternion.Slerp(Quaternion.Identity, by, much);

    /// <summary>Where the middle of their hips' joints is, of what they're on in that; how high it is of how high it'd be stood straight.</summary>
    public Vector3 Hips(RaceBone[] of) => (of[thigh[0]].At + of[thigh[1]].At) / 2;
    public float High(RaceBone[] of) => Hips(of).Y / MathF.Max((rest[thigh[0]].At.Y + rest[thigh[1]].At.Y) / 2, .01f);
    /// <summary>An animation as it is, all of it, only put somewhere: what's at that spot in it (pin) goes over the seat, turned the way it faces.</summary>
    public void Put(RaceBone[] plays, RaceBone[] to, Vector3 pin, Vector3 seat, float faces) {
        var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, faces); var at = seat + Vector3.UnitY * Flesh;
        for(var i = 0; i < rest.Length; i++) to[i] = Own[i] ? new(at + Vector3.Transform(plays[i].At - pin, round), Quaternion.Normalize(round * plays[i].Turn)) : plays[i];
    }

    private const float LookShare = .72f, LookMost = 1.15f, NeckShare = .45f;   // (the eyes do the rest; as far round as a head goes)
    private static readonly Vector2 Behind = new(1.5f, 2.2f);                   // (right behind them: not looked at)
    /// <summary>The head to a spot: first square on the shoulders, off where the game has it, from there on APE's (HeadSolver).</summary>
    public void Looks(RaceBone[] to, Vector3 at, float much) {
        if(neck < 0 || head < 0) return; var ribs = Quaternion.Normalize(to[chest].Turn * Quaternion.Inverse(rest[chest].Turn));
        Turned(to, HeadSolver.Keep(Frame(), Quaternion.Normalize(ribs * rest[head].Turn), much, MathF.PI)); Turned(to, HeadSolver.Follow(Frame(), at, much, LookShare, LookMost, Behind, default, NeckShare));
        GazeFrame Frame() => new(to[neck].At, to[head].At, default, ribs, to[neck].Turn, to[head].Turn, rest[neck].Turn, rest[head].Turn);
    }
    private void Turned(RaceBone[] to, in GazeResult by) { if(!by.Found) return; Moves(to, neck, to[neck].At, by.NeckDelta, default); Moves(to, head, to[head].At, by.HeadDelta, default); }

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
