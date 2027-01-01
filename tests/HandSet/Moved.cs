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
            var (who, kind, facing) = ((nint, int, bool))h.Call("holdPoses.Held", side)!;
            var name = side == 0 ? "left" : "right";
            Check($"your {name} hand in theirs", who == pal && !facing, (who == pal, kind, facing));
            var was = Go(60);
            void Is(string what, (Vector3 Mine, Vector3 Theirs) now, Vector3 by, float off = .02f) =>
                Check($"the {name} one, {what}", Vector3.Distance(now.Mine, was.Mine + by) < off && Vector3.Distance(now.Theirs, was.Theirs + by) < off,
                    $"yours {(now.Mine - was.Mine) * 100:0.0} cm, theirs {(now.Theirs - was.Theirs) * 100:0.0}, asked {by * 100:0.0}");
            void Drag(Vector3 by) { var joined = h.Call("holdPoses.moves.Seen", me, side)!; h.Call("holdPoses.moves.Set", kind, facing, side, joined.GetType().GetMethod("Dragged", Headless.Any)!.Invoke(joined, [me, side, by])!); }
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
            Array.Clear((Array)h.Get(Headless.OwnHands)!);
        }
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
