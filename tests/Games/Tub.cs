using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;

namespace GrabbySlappy.Tests;

// A hot tub: in it, on its rim, on a lap; small ones and big ones, in small ones and big ones. SEE=1 writes where everybody's joints are (TUB=<file>), to be drawn.
internal static unsafe partial class Program {
    private static readonly string[] Joints = ["j_kosi", "j_sebo_a", "j_sebo_c", "j_kubi", "j_kao", "j_ude_a_l", "j_ude_b_l", "j_te_l", "j_naka_a_l", "j_ude_a_r", "j_ude_b_r", "j_te_r", "j_naka_a_r", "j_asi_a_l", "j_asi_b_l", "j_asi_d_l", "j_asi_a_r", "j_asi_b_r", "j_asi_d_r"];
    private static readonly StringBuilder drawn = new();
    private static Vector3 Drawn(string bone) { for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == bone) { var t = myPose->ModelPose[i].Translation; return World(new(t.X, t.Y, t.Z)); } throw new Exception(bone); }
    /// <summary>A joint in the tub's own metres.</summary>
    private static Vector3 InTub(dynamic tub, string bone) => Vector3.Transform(Drawn(bone) - (Vector3)tub.P.Grip.At, Quaternion.Inverse((Quaternion)tub.P.Grip.Turn)) / (float)tub.P.Size;
    private static void Draws(dynamic tub, string name) {
        if(!looks) return; drawn.Append(CultureInfo.InvariantCulture, $"{name}|{(float)tub.P.Size}|{(int)tub.P.Pose}");
        foreach(var j in Joints) { var at = InTub(tub, j); drawn.Append(CultureInfo.InvariantCulture, $"|{at.X:0.000},{at.Y:0.000},{at.Z:0.000}"); } drawn.Append('\n');
        if(Environment.GetEnvironmentVariable("TUB") is { Length: > 0 } to) System.IO.File.WriteAllText(to, drawn.ToString());
    }

    private static void InATub() { _ = Party; const float Water = .745f, Rim = .866f;
        foreach(var (tall, big) in new[] { (1f, 1f), (.8f, 1f), (.55f, 1f), (1.2f, 1f), (1f, 1.5f), (1f, 2f), (.6f, 2f) }) {
            stands = Stood; mySkeleton->Transform.Scale = new Vector3(tall); var tub = Up("rp_hottub", Stood + new Vector3(0, 0, 2.5f * big)); tub.P.Size = big; Frames(3); var name = $"{tall:0.00} tall in {big:0.0}"; string key = tub.Key;
            Party.Seats.Click(tub); Check(Till(9, () => (string)Party.Seats.Mine == key), name + ": in"); Frames(90); Check(Finite(), name + ": a body that's nowhere");
            Vector3 shoulder = InTub(tub, "j_ude_a_l"), hips = InTub(tub, "j_kosi"); Check(shoulder.Z > Water + .05f * tall / big, name + ": their shoulders are under water", shoulder); Check(hips.Z < Rim + .2f * tall / big, name + ": not sat in it", hips);
            Vector3 knee = InTub(tub, "j_asi_b_l"), sole = InTub(tub, "j_asi_d_l"); Check(new Vector2(knee.X - hips.X, knee.Y - hips.Y).Length() * big > .22f * tall, name + ": they stand in it", knee); Check(new Vector2(sole.X, sole.Y).Length() < .85f, name + ": their feet are in its wall", sole);
            foreach(var side in new[] { "l", "r" }) {
                Vector3 hand = InTub(tub, "j_te_" + side), elbow = InTub(tub, "j_ude_b_" + side); float Out(Vector3 v) => new Vector2(v.X, v.Y).Length(); var off = MathF.Max(MathF.Max(MathF.Abs(Out(hand) - .945f) - .045f, 0), MathF.Abs(hand.Z - Rim)) * big;
                if(looks) Console.WriteLine($"     {name}: {side} hand {Out(hand):0.00} out {hand.Z:0.00} up, elbow {Out(elbow):0.00} {elbow.Z:0.00}, shoulder {Out(InTub(tub, "j_ude_a_" + side)):0.00} {InTub(tub, "j_ude_a_" + side).Z:0.00}");
                Check(off < .10f, name + ": the hand isn't on the rim", hand); Check(MathF.Abs(elbow.Z - Rim) * big < .14f * tall, name + ": the elbow stands off the rim", elbow);
            }
            Draws(tub, name + ", in it");
            // (the arms off it, the hands where they were for whoever has some other use for them)
            var laid = Drawn("j_te_l"); Party.Seats.Arms = false; Frames(60); Check(Vector3.Distance(laid, Drawn("j_te_l")) > .08f * tall, name + ": the arms stay on the rim"); Check(Told("seat", d => d[2].GetInt32() == 0), name + ": told so", Said()); Party.Seats.Arms = true;
            // up on it, the legs in the water
            Party.Seats.Rim(); Frames(90); hips = InTub(tub, "j_kosi"); var foot = InTub(tub, "j_asi_d_l"); Check(hips.Z > Rim, name + ": not up on the rim", hips); Check(foot.Z < Water + .03f, name + ": the feet aren't in the water", foot); Check(new Vector2(foot.X, foot.Y).Length() < .9f, name + ": the feet are outside", foot);
            Check(Told("seat", d => d.GetArrayLength() == 8 && d[3].GetInt32() == 1), name + ": told it's the rim", Said()); Draws(tub, name + ", on the rim"); Party.Seats.Rim(); Frames(60);
            // (moved up a hand: all of them)
            var was = Drawn("j_kosi"); var feet = Drawn("j_asi_d_l"); Party.Seats.Nudge = Nudged(.1f, .2f, 0, 0); Frames(60); Check(MathF.Abs(Drawn("j_kosi").Y - was.Y - .2f) < .01f && MathF.Abs(Drawn("j_asi_d_l").Y - feet.Y - .2f) < .05f, name + ": not all of them moved up", Drawn("j_kosi") - was);
            Party.Seats.Nudge = Nudged(0, 0, 0, 0); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(tub); Frames(3);
        }
        mySkeleton->Transform.Scale = Vector3.One; stands = Stood; Frames(5);
    }
    /// <summary>Deeper into the water and up out of it, by the slider: all of them, the cushion under them along, never through the tub's floor, and nothing that jumps on the way.</summary>
    private static void Heights() { _ = Party;
        foreach(var (type, tall, big) in new[] { ("rp_hottub", 1f, 1f), ("rp_hottub", .55f, 1f), ("rp_hottub", 1f, 2f), ("rp_jacuzzi", .8f, 1f), ("rp_jacuzzi", .6f, 2f) }) {
            stands = Stood; mySkeleton->Transform.Scale = new Vector3(tall); var tub = Up(type, Stood + new Vector3(0, 0, 2.5f * big)); tub.P.Size = big; Frames(3); var name = $"{type}, {tall:0.00} tall in {big:0.0}";
            Party.Seats.Click(tub); Check(Till(9, () => (string)Party.Seats.Mine == (string)tub.Key), name + ": in"); Frames(90); float deep = (float)tub.P.Rig.Deep; var sat = InTub(tub, "j_kosi"); float Boost() => (float)Party.Seats.Sitting[me].Place.Boost; var under = Boost();
            foreach(var to in new[] { -1.2f, 0f, .3f, 0f }) {
                var from = (float)Party.Seats.Nudge.Up; float leap = 0, torn = 0; var was = new[] { Drawn("j_kosi"), Drawn("j_te_l"), Drawn("j_te_r"), Drawn("j_asi_b_l"), Drawn("j_asi_d_l"), Drawn("j_kao") };
                for(var i = 1; i <= 150; i++) { Party.Seats.Nudge = Nudged(0, from + (to - from) * Math.Min(i / 90f, 1), 0, 0); Frame(); var now = new[] { Drawn("j_kosi"), Drawn("j_te_l"), Drawn("j_te_r"), Drawn("j_asi_b_l"), Drawn("j_asi_d_l"), Drawn("j_kao") }; for(var j = 0; j < now.Length; j++) leap = MathF.Max(leap, Vector3.Distance(now[j], was[j])); was = now; torn = MathF.Max(torn, Torn()); }
                var hips = InTub(tub, "j_kosi"); var foot = InTub(tub, "j_asi_d_l"); if(looks) Console.WriteLine($"     {name}: to {to:0.0} m, hips {(hips.Z - sat.Z) * big * 100:0} cm from where they sat, {(hips.Z - deep) * big * 100:0} over its floor, a foot {(foot.Z - deep) * big * 100:0}, cushion {Boost() * big * 100:0} cm (was {under * big * 100:0}), at most {leap * 100:0.0} cm a frame, limbs {torn * 1000:0} mm off");
                Check(Finite(), name + ": a body that's nowhere"); Check(hips.Z > deep, name + ": through its floor", hips); Check(foot.Z > deep - .03f / big, name + ": the feet through its floor", foot); Check(leap < .06f, name + ": it jumps on the way", leap); Check(torn < .02f, name + ": a limb that grows or shrinks", torn);
                if(to < 0) { Check((sat.Z - hips.Z) * big > .10f, name + ": no deeper", hips); Check(Boost() < .001f, name + ": the cushion's still up there", Boost()); } if(to == 0) Check(Vector3.Distance(hips, sat) * big < .03f, name + ": not back where they sat", hips); if(to > 0) Check((hips.Z - sat.Z) * big > .27f, name + ": no higher", hips);
            }
            Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(tub); Frames(3);
        }
        mySkeleton->Transform.Scale = Vector3.One; stands = Stood; Frames(5);
    }
    private static object Nudged(float left, float up, float ahead, float turn) => Activator.CreateInstance(Headless.Kind("SeatNudge")!, left, up, ahead, turn)!;
}
