using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

// What somebody in a carry makes of their own hands and feet there, and where their head goes.
internal static unsafe partial class Program {
    private static readonly string[] Watched = ["j_te_l", "j_te_r", "j_asi_d_l", "j_asi_d_r", "j_kosi", "j_sebo_c", "j_ude_b_l", "j_ude_b_r", "j_asi_b_l", "j_asi_b_r"];

    /// <summary>That way of carrying, with the limbs as they've been moved ("role:part"), gone on with till it's settled: where every bone watched is, on the one it's about.</summary>
    private static Dictionary<string, Vector3> Carried(int kind, bool carrier, Dictionary<string, float[]>? moved, Action<Two>? before = null) {
        NoGame();
        var two = new Two(1, 1, .6f);
        if(moved != null) h.Setting("CarryLimbs", moved);
        // (whose the limbs are to move: the one this screen's player is)
        Headless.Around(carrier ? [Me, Pal] : [Pal, Me]);
        two.Go(70, t => {
            before?.Invoke(t);
            h.Going("Carries", "no such field", (object)new object?[] { Me.Address, Pal.Address, kind, 1f, .4f, 1f, false, Vector3.Zero, Quaternion.Identity, null });
            h.Call("carryFrame.Apply");
            foreach(System.Collections.DictionaryEntry body in (System.Collections.IDictionary)Headless.Field(Headless.Kind("Skeletons")!, "handBodies")!.GetValue(null)!) body.Value!.GetType().GetMethod("PrepareArmsAsked", Headless.Any)!.Invoke(body.Value, null);
        });
        var its = carrier ? two.Mine : two.Theirs;
        var at = Watched.ToDictionary(bone => bone, its.At);
        h.Going("Carries", "no such field");
        h.Call("scene.BeginCarryPose");
        return at;
    }

    private static float[] Edit(Vector3 move, float swing = 0) => [move.X, move.Y, move.Z, 0, 0, 0, 1, 0, 0, 0, swing];

    private static void CarryMoves() {
        // (somebody's own hand, foot, elbow, knee: that goes, nothing else of them does)
        foreach(var (kind, carrier) in new[] { (0, false), (1, false), (2, false), (7, false), (0, true), (1, true) }) {
            var was = Carried(kind, carrier, null);
            for(var part = 0; part < (carrier ? 2 : 4); part++) {
                var (end, joint) = part < 2 ? ("j_te_", "j_ude_b_") : ("j_asi_d_", "j_asi_b_");
                var s = (part & 1) == 0 ? "l" : "r";
                var key = $"{kind}:{(carrier ? 4 : 0) + part}";
                var what = $"way {kind}, {(carrier ? "carrying" : "carried")}, {end}{s}";
                // (toward the body's own middle: never out of reach)
                var now = Carried(kind, carrier, new() { [key] = Edit(new(0, .08f, part < 2 ? -.10f : -.08f)) });
                var went = Vector3.Distance(now[end + s], was[end + s]);
                var others = Watched.Where(b => b != end + s && b != joint + s).Max(b => Vector3.Distance(now[b], was[b]));
                Check($"{what}: it goes where it's put", went is > .03f and < .14f, $"{went * 100:0.0} cm");
                Check($"{what}: nothing else does", others < .002f, $"{others * 1000:0.0} mm");
                var swung = Carried(kind, carrier, new() { [key] = Edit(default, .5f) });
                var stays = Vector3.Distance(swung[end + s], was[end + s]);
                var round = Vector3.Distance(swung[joint + s], was[joint + s]);
                Check($"{what}: swung round, its end stays", stays < .012f, $"{stays * 1000:0.0} mm");
                if(Bent(was, part) > .05f) Check($"{what}: ...and its middle goes", round > .01f, $"{round * 1000:0.0} mm");
            }
        }

        // (the game has their head turned to somebody: it is, however they hang)
        foreach(var kind in new[] { 3, 4, 5, 6, 8, 14, 0 }) {
            float Round(bool looks) {
                NoGame();
                var two = new Two(1, 1, .6f);
                Headless.Around(Pal, Me);
                float off = 0;
                Quaternion still = default;
                two.Go(90, t => {
                    // (half the run looked nowhere, the other half at something to their left: as the game turns neck and head)
                    if(looks) { t.Theirs.Turn("j_kubi", Quaternion.CreateFromAxisAngle(Vector3.UnitY, .35f)); t.Theirs.Turn("j_kao", Quaternion.CreateFromAxisAngle(Vector3.UnitY, .45f)); }
                    h.Going("Carries", "no such field", (object)new object?[] { Me.Address, Pal.Address, kind, 1f, .4f, 1f, false, Vector3.Zero, Quaternion.Identity, null });
                    if(looks) Look(Here + new Vector3(3, 1.4f, 2));
                    h.Call("carryFrame.Apply");
                    still = t.Theirs.Lies("j_kao");
                });
                lookedLast = (still, lookedLast.Item1);
                off = 2 * MathF.Acos(Math.Clamp(MathF.Abs(Quaternion.Dot(lookedLast.Item1, lookedLast.Item2)), 0, 1)) * 180 / MathF.PI;
                h.Going("Carries", "no such field");
                h.Call("scene.BeginCarryPose");
                return off;
            }
            Round(false);
            var turned = Round(true);
            Check($"way {kind}: the head turns to whom they've picked", turned is > 20 and < 60, $"{turned:0} degrees");
        }

        // (run with: the lower legs swing, and nothing stops them dead)
        foreach(var kind in new[] { 0, 1, 2, 3, 4, 8, 9, 10, 12, 13 }) foreach(var side in new[] { "l", "r" }) {
            var (swing, held, jerk) = Running(kind, side);
            Check($"way {kind}, run with: the {(side == "l" ? "left" : "right")} leg swings smoothly", jerk < .85f && swing > 1 && (kind != 0 || held <= 3 && jerk < .5f), $"{swing:0.0} degrees, held {held} frames, jerk {jerk:0.00}");
        }

        // (what they've set to dangle: let go of, and it hangs. Nothing else of them goes along with that)
        for(var kind = 0; kind < 15; kind++) foreach(var carrier in new[] { false, true }) {
            var dragged = kind == 6;
            (Dictionary<string, Vector3> At, float Shakes) Hung(int parts, bool posed) {
                NoGame();
                var two = new Two(1, 1, .6f);
                Headless.Around(carrier ? [Me, Pal] : [Pal, Me]);
                h.Setting("Enabled", true);
                h.Setting("DangleParts", parts);
                h.Setting("DangleStyle", 1);
                var its = carrier ? two.Mine : two.Theirs;
                float shakes = 0;
                var was = Vector3.Zero;
                void Frame(Two t) {
                    h.Going("Carries", "no such field", (object)new object?[] { Me.Address, Pal.Address, kind, 1f, .4f, 1f, dragged, Here + new Vector3(0, .15f, -.9f), Quaternion.CreateFromYawPitchRoll(0, -1.4f, 0), null });
                    h.Call("dangles.ApplyDangle", true, h.Settings, h.Get("balloons"));
                    h.Call("carryFrame.Apply");
                    h.Call("dangles.ApplyDangle", false, h.Settings, h.Get("balloons"));
                    var hand = its.At("j_te_l");
                    if(t.Frame > 420) shakes = MathF.Max(shakes, was == default ? 0 : Vector3.Distance(hand, was));
                    was = hand;
                }
                two.Go(420, Frame);
                // (a frame the game doesn't pose them in: no further off for it)
                was = default;
                if(!posed) two.Go(90, Frame, posed: false);
                var at = Watched.Concat(["j_ude_a_l", "j_ude_a_r", "j_asi_a_l", "j_asi_a_r"]).ToDictionary(bone => bone, its.At);
                h.Setting("DangleParts", 0);
                h.Going("Carries", "no such field");
                h.Call("scene.BeginCarryPose");
                return (at, shakes);
            }
            var held = Hung(0, true).At;
            var (arms, shake) = Hung(1, false);
            var who = $"way {kind}, {(carrier ? "who carries" : "who's carried")}";
            static float Down(Dictionary<string, Vector3> at, string s) => Vector3.Dot(Vector3.Normalize(at["j_te_" + s] - at["j_ude_a_" + s]), -Vector3.UnitY);
            if(!carrier && dragged) Check($"{who}: on the floor, the arms stay as they are", Watched.Max(b => Vector3.Distance(arms[b], held[b])) < .002f, "they moved");
            else Check($"{who}: the arms hang", MathF.Min(Down(arms, "l"), Down(arms, "r")) > .9f, $"{Down(arms, "l"):0.00} {Down(arms, "r"):0.00}, held {Down(held, "l"):0.00} {Down(held, "r"):0.00}");
            Check($"{who}: nothing else goes", new[] { "j_kosi", "j_asi_d_l", "j_asi_d_r", "j_asi_b_l", "j_sebo_c" }.Max(b => Vector3.Distance(arms[b], held[b])) < .02f, $"{new[] { "j_kosi", "j_asi_d_l", "j_asi_d_r", "j_asi_b_l", "j_sebo_c" }.Max(b => Vector3.Distance(arms[b], held[b])) * 100:0.0} cm");
            Check($"{who}: still while nothing moves", shake < .004f, $"{shake * 1000:0.0} mm a frame");
            // (everything loose: whoever carries keeps back and hips)
            var all = Hung(2047, true).At;
            Check($"{who}: all of it loose, and it's a body still", all.Values.All(v => float.IsFinite(v.LengthSquared()) && Vector3.Distance(v, held["j_kosi"]) < 2) && (!carrier || Vector3.Distance(all["j_sebo_c"], held["j_sebo_c"]) < .005f), "it isn't");
        }

        static float Bent(Dictionary<string, Vector3> at, int part) {
            var (end, joint) = part < 2 ? ("j_te_", "j_ude_b_") : ("j_asi_d_", "j_asi_b_");
            var s = (part & 1) == 0 ? "l" : "r";
            return part < 2 ? 1 : Vector3.Distance(at[end + s], at["j_kosi"]) < .55f ? 1 : 0;
        }
        static void Look(Vector3 at) {
            var heads = h.Get("carryFrame.heads")!;
            var all = (System.Collections.IDictionary)Headless.Field(heads.GetType(), "heads")!.GetValue(heads)!;
            if(all.Count == 0) { var one = Activator.CreateInstance(Headless.Dll.GetType("GrabbySlappy.CarryHeads+One")!, true)!; all[Pal.Address] = one; }
            var it = all[Pal.Address]!;
            Headless.Field(it.GetType(), "On")!.SetValue(it, (Vector3?)at);
        }
    }
    /// <summary>Somebody runs with the other one in their arms: how the lower legs swing. Held: the most frames one's all but still far out, as if stopped there. Jerk: the
    /// most its swing changes from one frame to the next (degrees).</summary>
    private static (float Swing, int Held, float Jerk) Running(int kind, string side) {
        NoGame();
        var two = new Two(1, 1, .6f);
        Headless.Around(Pal, Me);
        var angles = new List<float>();
        two.Go(480, t => {
            // (a run: 1.35 strides a second, up and down twice in each, swaying and rolling once)
            float at = t.Time, stride = at * MathF.Tau * 1.35f, up = .035f * MathF.Sin(2 * stride) + .010f * MathF.Sin(4 * stride + .6f);
            t.Mine.Go(Here + new Vector3(.02f * MathF.Sin(stride), up, 6 * at), 0);
            t.Mine.Stand();
            t.Mine.Turn("j_sebo_a", Quaternion.CreateFromAxisAngle(Vector3.UnitY, .10f * MathF.Sin(stride)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .05f * MathF.Sin(stride + .4f)));
            t.Theirs.Go(Here + new Vector3(0, 0, 6 * at + .6f), 0);
            t.Theirs.Stand();
            h.Going("Carries", "no such field", (object)new object?[] { Me.Address, Pal.Address, kind, 1f, .4f, 1f, false, Vector3.Zero, Quaternion.Identity, null });
            h.Call("carryFrame.Apply");
            // (the shin, seen from the thigh: one way out and the other)
            Vector3 hip = t.Theirs.At("j_asi_a_" + side), knee = t.Theirs.At("j_asi_b_" + side), foot = t.Theirs.At("j_asi_d_" + side), across = Vector3.Normalize(t.Theirs.At("j_asi_a_l") - t.Theirs.At("j_asi_a_r"));
            Vector3 thigh = Vector3.Normalize(knee - hip), shin = Vector3.Normalize(foot - knee);
            angles.Add(MathF.Atan2(Vector3.Dot(Vector3.Cross(thigh, shin), across), Vector3.Dot(thigh, shin)) * 180 / MathF.PI);
        });
        h.Going("Carries", "no such field");
        h.Call("scene.BeginCarryPose");
        var run = angles.Skip(180).ToArray();
        float low = run.Min(), high = run.Max(), jerk = 0;
        int held = 0, now = 0;
        for(var i = 2; i < run.Length; i++) {
            jerk = MathF.Max(jerk, MathF.Abs(run[i] - 2 * run[i - 1] + run[i - 2]));
            var far = MathF.Min(run[i] - low, high - run[i]) < .12f * (high - low);
            now = far && MathF.Abs(run[i] - run[i - 1]) < .02f * (high - low) ? now + 1 : 0;
            held = Math.Max(held, now);
        }
        return (high - low, held, jerk);
    }

    private static (Quaternion, Quaternion) lookedLast = (Quaternion.Identity, Quaternion.Identity);
}
