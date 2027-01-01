using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace GrabbySlappy.Tests;

// Hands moved off where something has them: two that are joined (source/HoldMoves.cs), and the one a leash is in (source/LeashHands.cs).
internal static unsafe partial class Program {
    private static Vector3 Bone_(int who, string bone) {
        var p = model[who][Array.FindIndex(rig, b => b.Name == bone)].Translation;
        return (who == 0 ? MyPlace : World(new(0, 0, .5f))) + Vector3.Transform(new(p.X, p.Y, p.Z), who == 0 ? MyTurn : MyTurn * Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI));
    }

    private static void NewFrame() {
        Rest();
        Headless.Kind("Presence")!.GetMethod("Begin", Headless.Any)!.Invoke(null, ["test"]);
        h.Call("BoneUpdate");
        h["lastDt"] = h["lastDtReal"] = 1 / 60f;
    }

    private static object Paired() {
        var remote = Headless.New("RemotePlayer", ("Uid", "TESTAPAL22"), ("Owner", people[1].Address), ("Ident", "0123456789ABCDEF01234567"));
        ((IDictionary)h.Get("remotes")!)["TESTAPAL22"] = remote;
        return remote;
    }

    private static void HeldHandsMoved() {
        object? kept = null; var went = Vector3.Zero;   // (what the left hand was moved by: for the right one)
        foreach(var side in new[] { 0, 1 }) {
            Around(fingers: true);
            Begin(false);
            var remote = Paired();
            var (me, pal) = (people[0].Address, people[1].Address);
            var theirSide = 1 - side;
            int HandOf(int s) => (int)Headless.Kind("ZoneDef")!.GetMethod("HandZone", Headless.Any)!.Invoke(null, [s])!;
            Array Set(int s, nint on, int zone) { var set = Array.CreateInstance(Headless.Kind("HandHold")!, 2); set.SetValue(Hold(s, "Hand", ("Actor", on), ("Zone", zone)), s); return set; }
            var (mine, theirs) = (Set(side, pal, HandOf(theirSide)), Set(theirSide, me, HandOf(side)));
            ((Array)h.Get(Headless.OwnHands)!).SetValue(mine.GetValue(side), side);
            var (wristMine, wristTheirs) = ($"j_te_{"lr"[side]}", $"j_te_{"lr"[theirSide]}");
            (Vector3 Mine, Vector3 Theirs) Go(int frames) {
                for(var i = 0; i < frames; i++) {
                    NewFrame();
                    h["inBoneUpdate"] = true;
                    h.Call("handPoser.ApplyHandSet", me, mine, true, new List<nint>(), false, false, false);
                    h.Call("handPoser.ApplyHandSet", pal, theirs, false, new List<nint>(), false, false, false);
                    h["inBoneUpdate"] = false;
                }
                return (Bone_(0, wristMine), Bone_(1, wristTheirs));
            }
            var (who, way, alone) = ((nint, string, bool))h.Call("holdPoses.Held", side)!;
            var name = side == 0 ? "left" : "right";
            Check($"your {name} hand in theirs", who == pal && !alone, (who == pal, way, alone));
            var was = Go(60);
            void Is(string what, (Vector3 Mine, Vector3 Theirs) now, Vector3 by, float off = .02f) =>
                Check($"the {name} one, {what}", Vector3.Distance(now.Mine, was.Mine + by) < off && Vector3.Distance(now.Theirs, was.Theirs + by) < off,
                    $"yours {(now.Mine - was.Mine) * 100:0.0} cm, theirs {(now.Theirs - was.Theirs) * 100:0.0}, asked {by * 100:0.0}");
            void Drag(Vector3 by) { var joined = h.Call("holdPoses.moves.Seen", me, side)!; h.Call("holdPoses.moves.Set", way, joined.GetType().GetMethod("Dragged", Headless.Any)!.Invoke(joined, [me, side, by])!); }
            foreach(var by in new[] { new Vector3(0, .09f, 0), new(.05f, .03f, 0), new(0, .04f, .05f), new(-.04f, .05f, -.03f) }) {
                Drag(by);
                Is("dragged, both hands go where the mouse has yours", Go(30), by);
                h.Call("holdPoses.HandsBack", false);
                Is("...put back, both are where they were", Go(90), default, .003f);
            }
            Drag(new(0, .09f, 0));
            var up = Go(30);
            void Told(double at, float y) => h.Call("holdPoses.moves.Receive", remote, JsonSerializer.SerializeToElement(new { hnm = new[] { new object[] { theirSide, 0, y, 0, at } } }));
            Told(1000, -.3f);
            var before = Go(60);
            Check($"the {name} one: what they did before you doesn't count", Vector3.Distance(before.Mine, up.Mine) < .003f);
            System.Threading.Thread.Sleep(5);
            Told(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0, .36f);
            var after = Go(90);
            Check($"the {name} one: moved by them since, both go by theirs", after.Mine.Y > up.Mine.Y + .03f && after.Theirs.Y > up.Theirs.Y + .03f && MathF.Abs(after.Mine.Y - was.Mine.Y - (after.Theirs.Y - was.Theirs.Y)) < .02f,
                $"yours {(after.Mine.Y - was.Mine.Y) * 100:0.0} cm, theirs {(after.Theirs.Y - was.Theirs.Y) * 100:0.0}");
            h.Call("holdPoses.HandsBack", false);
            Go(60);
            Drag(new(.04f, .05f, .03f));
            Go(60);
            var text = new System.Text.StringBuilder(); h.Call("holdPoses.State", text);
            Check($"the {name} one: told", text.ToString().Contains($"\"hnm\":[[{side},"), text);
            // (the other hand, the same way of holding: the mirror of it)
            var mineNow = Vector3.Transform(Bone_(0, wristMine) - was.Mine, Quaternion.Inverse(MyTurn));
            if(side == 0) (kept, went) = (new Dictionary<string, float[]>((Dictionary<string, float[]>)Headless.Field(h.Settings.GetType(), "HandMoves")!.GetValue(h.Settings)!), mineNow);
            else {
                h.Call("holdPoses.HandsBack", false); Go(90);
                h.Setting("HandMoves", kept);
                Go(90);
                var by = Vector3.Transform(Bone_(0, wristMine) - was.Mine, Quaternion.Inverse(MyTurn));
                Check("moved with the left hand, the right one's moved the mirrored way", went.Length() > .05f && Vector3.Distance(by, went with { X = -went.X }) < .01f, $"{went * 100:0.0} and {by * 100:0.0} cm");
            }
            h.Call("holdPoses.HandsBack", false); Go(90);
            // (down as far as it goes: one of the two arms straight, neither longer than it is)
            for(var i = 0; i < 60; i++) { Drag(new(0, -.01f, 0)); Go(1); }
            Go(30);
            float Straight(int of, int s) { string n = s == 0 ? "l" : "r"; Vector3 a = Bone_(of, "j_ude_a_" + n), b = Bone_(of, "j_ude_b_" + n), c = Bone_(of, "j_te_" + n); return Vector3.Distance(a, c) / (Vector3.Distance(a, b) + Vector3.Distance(b, c)); }
            var (one, two) = (Straight(0, side), Straight(1, theirSide));
            Check($"the {name} one, pulled down: the arm's straight", MathF.Max(one, two) is > .965f and < 1.001f, $"{one * 100:0} and {two * 100:0} %, {(Bone_(0, wristMine).Y - was.Mine.Y) * 100:0.0} cm lower");
            h.Call("holdPoses.HandsBack", false); Go(60);
            // (a hand on the other one's body: that one alone, whoever moves it)
            var kinds = (Array)Headless.Field(Headless.Kind("HoldPoseData")!, "HoldKinds")!.GetValue(null)!;
            var sides = (int[])Headless.Field(Headless.Kind("HoldPoseData")!, "SideKinds")!.GetValue(null)!;
            for(var index = 0; index < sides.Length; index++) {
                if(sides[index] < 0 || !(bool)Headless.Field(kinds.GetType().GetElementType()!, "OnBody")!.GetValue(kinds.GetValue(sides[index]))!) continue;
                if((bool)Headless.Field(kinds.GetType().GetElementType()!, "BFree")!.GetValue(kinds.GetValue(sides[index]))!) continue;
                h.Call("holdPoses.Pick", pal, index, false);
                was = Go(240);
                (who, way, alone) = ((nint, string, bool))h.Call("holdPoses.Held", side)!;
                Check($"the {name} one, way {sides[index]}: on the body, each by itself", alone, way);
                var back = Vector3.Normalize(Bone_(0, "j_ude_a_" + "lr"[side]) - was.Mine) * .06f;
                Drag(back);
                var mineOnly = Go(60);
                Check("...yours moved, and only yours", Vector3.Distance(mineOnly.Mine, was.Mine + back) < .03f && Vector3.Distance(mineOnly.Theirs, was.Theirs) < .004f, $"yours {(mineOnly.Mine - was.Mine) * 100:0.0} cm of {back * 100:0.0}, theirs {Vector3.Distance(mineOnly.Theirs, was.Theirs) * 100:0.0}");
                Told(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 + 1, .15f);
                var theirsToo = Go(90);
                Check("...theirs moved, and only theirs", Vector3.Distance(theirsToo.Mine, mineOnly.Mine) < .004f && Vector3.Distance(theirsToo.Theirs, was.Theirs) > .03f, $"yours {Vector3.Distance(theirsToo.Mine, mineOnly.Mine) * 100:0.0} cm, theirs {(theirsToo.Theirs - was.Theirs) * 100:0.0}");
                h.Call("holdPoses.HandsBack", false); h.Call("holdPoses.moves.Receive", remote, JsonSerializer.SerializeToElement(new { })); Go(90);
            }
            Array.Clear((Array)h.Get(Headless.OwnHands)!);
        }
    }

    /// <summary>Both hands held, face to face: one of them dragged, the other goes the mirrored way, and theirs with them.</summary>
    private static void BothHandsMoved() {
        Around(fingers: true);
        Begin(false);
        Paired();
        var (me, pal) = (people[0].Address, people[1].Address);
        int HandOf(int s) => (int)Headless.Kind("ZoneDef")!.GetMethod("HandZone", Headless.Any)!.Invoke(null, [s])!;
        Array Set(nint on) { var set = Array.CreateInstance(Headless.Kind("HandHold")!, 2); for(var s = 0; s < 2; s++) set.SetValue(Hold(s, "Hand", ("Actor", on), ("Zone", HandOf(1 - s))), s); return set; }
        var (mine, theirs) = (Set(pal), Set(me));
        for(var s = 0; s < 2; s++) ((Array)h.Get(Headless.OwnHands)!).SetValue(mine.GetValue(s), s);
        Vector3[] Go(int frames) {
            for(var i = 0; i < frames; i++) {
                NewFrame();
                h["inBoneUpdate"] = true;
                h.Call("handPoser.ApplyHandSet", me, mine, true, new List<nint>(), false, false, false);
                h.Call("handPoser.ApplyHandSet", pal, theirs, false, new List<nint>(), false, false, false);
                h["inBoneUpdate"] = false;
            }
            return [.. new[] { Bone_(0, "j_te_l"), Bone_(0, "j_te_r"), Bone_(1, "j_te_r"), Bone_(1, "j_te_l") }.Select(at => Vector3.Transform(at - MyPlace, Quaternion.Inverse(MyTurn)))];
        }
        var was = Go(120);
        var (who, way, alone) = ((nint, string, bool))h.Call("holdPoses.Held", 0)!;
        var joined = h.Call("holdPoses.moves.Seen", me, 0)!;
        h.Call("holdPoses.moves.Set", way, joined.GetType().GetMethod("Dragged", Headless.Any)!.Invoke(joined, [me, 0, Way(new(.03f, .05f, 0)) * .058f])!);
        var by = Go(120).Zip(was, (a, b) => a - b).ToArray();
        Check("both hands held: one's dragged, the other goes the mirrored way, theirs go along", !alone && by[0].Y > .03f && Vector3.Distance(by[1], by[0] with { X = -by[0].X }) < .01f && Vector3.Distance(by[2], by[0]) < .02f && Vector3.Distance(by[3], by[1]) < .02f,
            string.Join(" ", by.Select(v => $"{v * 100:0.0}")) + " " + way);
        Array.Clear((Array)h.Get(Headless.OwnHands)!);
    }

    private static void LeashHandMoved() {
        foreach(var side in new[] { 0, 1 }) {
            Around(fingers: true);
            Begin(false);
            h.Setting("LeashHands", null);
            ((IList)h.Get("leashes.leashLines")!).Clear();
            h.Put("leashes.leashLines", Headless.New("LeashLine", ("Actor", people[1].Address), ("Side", side)));
            var fists = new List<(nint Who, bool Left, bool Right)> { (people[0].Address, side == 0, side == 1) };
            var s = "lr"[side];
            (Vector3 Wrist, Vector3 Elbow) Go(int frames, List<(nint, bool, bool)>? held = null) {
                for(var i = 0; i < frames; i++) { NewFrame(); h["inBoneUpdate"] = true; h.Call("leashArms.PoseLeashFists", held ?? fists, h.Get("leashYanks")); h["inBoneUpdate"] = false; }
                return (Bone_(0, $"j_te_{s}"), Bone_(0, $"j_ude_b_{s}"));
            }
            var was = Go(30);
            var limb = h.Call("leashArms.moved.Mine", people[0].Address, side);
            Check($"a leash in your {(side == 0 ? "left" : "right")} hand: it can be taken hold of", limb != null);
            var done = Activator.CreateInstance(Headless.Kind("MovedLimb+Done")!, new Vector3(0, .12f, 0) + Way(new(0, 0, 1)) * .1f, Quaternion.Identity, false)!;
            var edit = h.Call("leashArms.moved.Kept", side)!;
            h.Call("leashArms.moved.Set", side, limb!.GetType().GetMethod("Dragged", Headless.Any)!.Invoke(limb, [edit, done, MyTurn, Vector3.One])!);
            var now = Go(60);
            var off = Vector3.Distance(now.Wrist, was.Wrist + new Vector3(0, .12f, 0) + Way(new(0, 0, 1)) * .1f);
            Check("...dragged, it's where the mouse has it", off < .015f, $"{off * 100:0.0} cm off, {(now.Wrist - was.Wrist) * 100:0.0}");
            var swung = h.Call("leashArms.moved.Kept", side)!;
            Headless.Set(swung, "Swing", .6f);
            h.Call("leashArms.moved.Set", side, swung);
            var round = Go(60);
            Check("...its elbow swung, the hand stays", Vector3.Distance(round.Wrist, now.Wrist) < .01f && Vector3.Distance(round.Elbow, now.Elbow) > .02f, $"{Vector3.Distance(round.Wrist, now.Wrist) * 1000:0} mm, the elbow {Vector3.Distance(round.Elbow, now.Elbow) * 100:0.0} cm");
            Check("...told", ((string)h.Call("leashArms.moved.State")!).StartsWith($",\"lhe\":[[{side},"), h.Call("leashArms.moved.State"));
            h.Call("leashArms.moved.Reset");
            Check("...put back", Vector3.Distance(Go(120).Wrist, was.Wrist) < .003f);
        }
    }
}
