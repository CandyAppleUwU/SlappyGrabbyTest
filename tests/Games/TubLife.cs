using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

// What goes on in a hot tub: a lap, somebody to look at, a smoke, a drink, passing out, an emote.
internal static unsafe partial class Program {
    private static dynamic Inside(out string key, float big = 1) {
        _ = Party; stands = Stood; mySkeleton->Transform.Scale = Vector3.One; var tub = Up("rp_hottub", Stood + new Vector3(0, 0, 2.5f)); tub.P.Size = big; Frames(3); key = tub.Key; string at = key;
        Party.Seats.Click(tub); Till(9, () => (string)Party.Seats.Mine == at); Frames(80); return tub;
    }
    private static void Outside(dynamic tub) { Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(tub); stands = Stood; Quiet(); Frames(5); }
    private static Vector3 Ahead(string bone) { for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == bone) { var r = myPose->ModelPose[i].Rotation; var rest = RestTurnOf(i); return Vector3.Transform(Vector3.Transform(Vector3.UnitZ, new Quaternion(r.X, r.Y, r.Z, r.W) * Quaternion.Inverse(rest)), (Quaternion)mySkeleton->Transform.Rotation); } return default; }
    private static Vector3 Over(string bone) { for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == bone) { var r = myPose->ModelPose[i].Rotation; var rest = RestTurnOf(i); return Vector3.Transform(Vector3.Transform(Vector3.UnitY, new Quaternion(r.X, r.Y, r.Z, r.W) * Quaternion.Inverse(rest)), (Quaternion)mySkeleton->Transform.Rotation); } return default; }
    private static Vector3 Left(string bone) { for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == bone) { var r = myPose->ModelPose[i].Rotation; var rest = RestTurnOf(i); return Vector3.Transform(Vector3.Transform(Vector3.UnitX, new Quaternion(r.X, r.Y, r.Z, r.W) * Quaternion.Inverse(rest)), (Quaternion)mySkeleton->Transform.Rotation); } return default; }
    private static Quaternion RestTurnOf(int bone) { var t = Quaternion.Identity; for(var i = bone; i >= 0; i = myPose->Skeleton->ParentIndices[i]) { var r = myPose->Skeleton->ReferencePose[i].Rotation; t = new Quaternion(r.X, r.Y, r.Z, r.W) * t; } return Quaternion.Normalize(t); }

    /// <summary>What the game does about whoever they've picked, as far as it matters here: the way to them from where they really stand, worked out for one part of their gaze - what we have a say in -, then the neck and the head that way, no further than a head goes.</summary>
    private static Vector2 eased;
    private static void Vanilla(Vector3 at) {
        var controller = (nint)(&((FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)me)->LookAt.Controller); var part = controller + 0x20 + 0x1E0; *(nint*)(controller + 0x10) = me; *(nint*)(part + 0x190) = controller; *(uint*)(part + 0x18) = 1; var root = (Quaternion)mySkeleton->Transform.Rotation;
        *(Vector3*)(part + 0x180) = at - Stood_("j_kao"); ((object)Party.Seats.Gaze.It).GetType().GetMethod("Turned", Headless.Any)!.Invoke((object)Party.Seats.Gaze.It, new object[] { part });
        var way = Vector3.Normalize(Vector3.Transform(*(Vector3*)(part + 0x180), Quaternion.Inverse(root))); eased += (new Vector2(Math.Clamp(MathF.Atan2(way.X, way.Z), -1.25f, 1.25f), Math.Clamp(MathF.Asin(way.Y), -.7f, .7f)) - eased) * .075f; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, eased.X) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -eased.Y); var half = Quaternion.Slerp(Quaternion.Identity, turn, .45f); Swung("j_kubi", half); Swung("j_kao", Quaternion.Normalize(turn * Quaternion.Inverse(half)));
        Vector3 Stood_(string bone) { var q = myPose->ModelPose[Bone(bone)].Translation; return stands + Vector3.Transform(new(q.X, q.Y, q.Z), root); }
        void Swung(string name, Quaternion by) { var bone = Bone(name); var o = myPose->ModelPose[bone].Translation; Vector3 pivot = new(o.X, o.Y, o.Z); var under = new bool[myPose->ModelPose.Length]; for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var p = pivot + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - pivot, by); var q = Quaternion.Normalize(by * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (q.X, q.Y, q.Z, q.W); } }
    }
    private static void TubLife() {
        var tub = Inside(out var key); int seat = Said().GetProperty("seat")[1].GetInt32();
        Check((bool)props.Games.Of(tub).MineIs(tub), "it still lights up under the mouse for whoever's in it");
        // where things can be put down
        var tops = Headless.Kind("TableTops")!.GetMethod("Hit", Headless.Any)!; Vector3 mid = tub.P.Grip.At;
        bool Lands(Vector3 at, out Vector3 on) { object?[] with = [at + Vector3.UnitY * 2, -Vector3.UnitY, 5f, null]; var hit = (bool)tops.Invoke(null, with)!; on = hit ? (Vector3)with[3]! : default; return hit; }
        Check(!Lands(mid, out _), "a table that isn't there"); Check(Lands(mid + new Vector3(1.0f, 0, 0), out var rim) && MathF.Abs(rim.Y - mid.Y - .866f) < .01f, "nothing can be put on its rim", rim); scene.SetPose((long)me, tub.P.Id, 1); Frames(3); Check((int)tub.P.Pose == 1 && Lands(mid, out var top) && MathF.Abs(top.Y - mid.Y - .856f) < .01f, "nothing can be put on its table");
        // the menu under its button: up, drawn, shut again
        dynamic hud = Party.Hud, menu = hud.poses; bool Opens() => (bool)menu.open; for(var i = 0; i < 20; i++) Drawn_(); Check(!Opens(), "a menu nobody asked for"); menu.Toggle(); for(var i = 0; i < 5; i++) Drawn_(); Check(Opens(), "the menu for how you sit isn't up"); var io = ImGui.GetIO(); io.MousePos = new(3, 700); io.MouseDown[0] = true; Drawn_(); io.MouseDown[0] = false; Drawn_(); Drawn_(); io.MousePos = new(-9000); Check(!Opens(), "it doesn't shut");
        void Drawn_() => Frame();
        // somebody to look at, all round
        var worst = 0f; foreach(var round in new[] { -1.2f, -.6f, 0, .6f, 1.2f }) {
            var ahead = (Vector3)Headless.Kind("Seats")!.GetMethod("FacesAt", Headless.Any)!.Invoke(null, [((Open)tub.P).It, seat])!; var to = Drawn("j_kao") + Vector3.Transform(ahead, Quaternion.CreateFromAxisAngle(Vector3.UnitY, round)) * 3;
            sways = () => Vanilla(to); for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Looks = to; Frame(); }
            var face = Ahead("j_kao"); var off = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(to - Drawn("j_kao")), face), -1, 1)); if(looks) Console.WriteLine($"     looks {round * 57.3f:0} deg round: off by {off * 57.3f:0} deg"); worst = MathF.Max(worst, off);
        }
        sways = null; Check(worst < .07f, "the head isn't turned to whom they've picked", worst * 57.3f);
        // on a lap: a pair's there, you go over
        var host = (seat + 2) % 6; for(var i = 0; i < 60; i++) { Tells($",\"seat\":[\"{key}\",{host},0]"); Frame(); } Check((bool)Party.Seats.Laps.Any, "no lap to sit on"); Party.Seats.Laps.Next(); for(var i = 0; i < 90; i++) { Tells($",\"seat\":[\"{key}\",{host},0]"); Frame(); }
        dynamic my = Party.Seats.Sitting[me].Place, on = Party.Seats.Sitting[pal].Place; Check(((Vector3)my.Spot).Z > ((Vector3)on.Spot).Z + .08f && Vector3.Distance(my.Spot, on.Spot) < .45f, "not on their lap", $"{my.Spot} {on.Spot}"); Check(Told("seat", d => d[1].GetInt32() == host && d[3].GetInt32() == 2), "told of the lap", Said());
        Quiet(); Frames(40); Check(Finite() && ((string)Party.Seats.Mine).Length > 0, "whoever had you on their lap is gone"); Check((int)Party.Seats.Free(tub) == 5, "...and you're down on a place of your own", (int)Party.Seats.Free(tub));
        // nonsense from a pair: not sat anywhere it isn't
        foreach(var bad in new[] { "[]", "[1,2,3]", $"[\"{key}\",99,1]", $"[\"{key}\",1,1,7,\"x\"]", $"[\"{key}\",1,1,1,1e30,-1e30,1e30,1e30]", $"[\"{key}\",1,1,2]" }) { Tells(",\"seat\":" + bad); Frames(12); Check(Finite(), "a body that's nowhere, told " + bad); } Quiet(); Outside(tub);
    }

    private static void TubHands() {
        var tub = Inside(out _); var wet = (float)(float?)Party.Seats.Water(me)!; var use = Headless.Dll.GetType("SlappyProps.Use")!; var doings = Open.Of(h.Get("propDoings")!); var n = 0;
        dynamic Had(string type, int side) { var item = props.Equip(me, side, type, 1f); item.Key = $"ABCDEF02{n++:00}"; item.Shown = true; return item; }
        // the lowest that hand and what's in it get, how much a hand jumps from one frame to the next
        void Through(string what, dynamic item, int frames, params string[] hands) {
            var which = ""; var low = 9f; var jump = 0f; var had = hands.Select(b => Drawn(b)).ToArray(); var by = new Vector3[hands.Length];
            for(var i = 0; i < frames; i++) { Frame(); low = MathF.Min(low, ((Vector3)item.P.Grip.At).Y - wet); for(var k = 0; k < hands.Length; k++) { var at = Drawn(hands[k]); if(at.Y - wet < low) { low = at.Y - wet; which = hands[k] + " " + i; } var moved = at - had[k]; if(i > 1) jump = MathF.Max(jump, (moved - by[k]).Length()); (had[k], by[k]) = (at, moved); } }
            if(looks) Console.WriteLine($"     {what}: {low * 100:0.0} cm over the water at the lowest ({which}), a jerk of {jump * 1000:0.0} mm"); Check(low > 0, what + ": under water", $"{low * 100:0.0} cm"); Check(jump < .02f, what + ": it jerks", $"{jump * 1000:0.0} mm");
        }
        bool Does(dynamic item, string what, long target = 0) { doings.RpDo(item, Enum.Parse(use, what), target); Frames(2); return (bool)item.P.Busy; }
        var smoke = Had("rp_cigarette", 1); scene.SetLit((long)me, smoke.P.Id, true); Frames(120); Through("a cigarette in the hand", smoke, 120, "j_te_r"); var high = Drawn("j_te_r").Y - wet; Check(high < .30f, "held far too high over the water", high); Check(Does(smoke, "Puff"), "a puff", scene.Reason); Through("a puff", smoke, 420, "j_te_r"); Gone(smoke); Frames(40);
        var wine = Had("rp_wine", 1); Frames(120); Through("a glass in the hand", wine, 60, "j_te_r"); Check(Does(wine, "Sip"), "a sip", scene.Reason); Through("a sip", wine, 420, "j_te_r");
        var bottle = Had("rp_winebottle", 0); Frames(120); Headless.Set(((Open)wine.P).It!, "Fill", .2f); Check(Does(bottle, "Pour", (long)wine.P.Id), "pouring", scene.Reason); Through("pouring", bottle, 480, "j_te_l", "j_te_r"); Gone(bottle); Gone(wine); Frames(60);
        var pack = Had("rp_pack", 0); Frames(120); Check((bool)doings.RpTakeOne(me, 1), "taking one out", scene.Reason); Through("taking one out", pack, 420, "j_te_l", "j_te_r"); foreach(var left in ((IEnumerable)props.All).Cast<object>().Select(o => Open.Of(o)).ToArray()) if((long)((dynamic)left).P.Id != (long)tub.P.Id) Gone(left);
        Frames(60); var cigar = Had("rp_cigar", 1); var cutter = Had("rp_cutter", 0); Frames(120); if(Does(cigar, "Snip", (long)cutter.P.Id)) Through("cutting a cigar", cigar, 420, "j_te_l", "j_te_r"); else Check(false, "cutting a cigar", scene.Reason); Gone(cigar); Gone(cutter); Frames(30); Outside(tub);
    }

    /// <summary>An emote that swings a leg out and up, and the hips with it.</summary>
    private static void Kicks() {
        var t = (float)(Now % 1000); foreach(var (name, by) in new[] { ("j_kosi", Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .20f * MathF.Sin(t * 5))), ("j_asi_a_l", Quaternion.CreateFromYawPitchRoll(.2f, -.45f + .35f * MathF.Sin(t * 5), .25f)), ("j_asi_b_l", Quaternion.CreateFromAxisAngle(Vector3.UnitX, .5f + .4f * MathF.Sin(t * 5))) }) {
            var bone = Bone(name); var under = new bool[myPose->ModelPose.Length]; var at = myPose->ModelPose[bone].Translation; var pin = new Vector3(at.X, at.Y, at.Z);
            for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var p = pin + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - pin, by); var r = Quaternion.Normalize(by * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (r.X, r.Y, r.Z, r.W); }
        }
    }

    private static void TubSleep() {
        shoes = .1f; var tub = Inside(out _); var hips = Drawn("j_kosi"); var bare = InTub(tub, "j_kosi"); if(looks) Console.WriteLine($"     hips {bare}");
        // (high shoes don't sit anybody higher; what they move themselves by after that does)
        shoes = .25f; Frames(80); var up = Drawn("j_kosi").Y - hips.Y; Check(MathF.Abs(up - .15f) < .012f, "moved up by the heels plugin", up); Check(Told("seat", d => d.GetArrayLength() == 8 && d[5].GetInt32() == 15), "told of that", Said()); shoes = .1f; Frames(80); Check(Vector3.Distance(Drawn("j_kosi"), hips) < .01f, "and back down", Drawn("j_kosi") - hips);
        // an emote: the hips stay, the arms are free for it
        var hand = Drawn("j_te_l"); for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); } Check(Vector3.Distance(Drawn("j_kosi"), hips) < .02f, "an emote gets them off their seat", Drawn("j_kosi") - hips); Check(Vector3.Distance(Drawn("j_te_l"), hand) > .1f, "an emote with the arms on the rim"); Frames(90); Check(Vector3.Distance(Drawn("j_te_l"), hand) < .02f, "the arms don't come back", Drawn("j_te_l") - hand);
        // ...and with their legs free those go along with it, hips too, sat as they are; locked they don't
        Vector3 Foot() => Drawn("j_asi_d_l"); float Moves_(bool free) { Party.Seats.Legs = free; Frames(20); var at = Foot(); sways = Kicks; var far = 0f; var up = 0f; for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); far = MathF.Max(far, Vector3.Distance(at, Foot())); up = MathF.Max(up, Vector3.Distance(Drawn("j_kosi"), hips)); if(!free) Check(InTub(tub, "j_asi_d_l").Z > .1f, "a foot through its bottom"); } sways = null; Check(up < .14f, "an emote gets them off their seat", up); Frames(60); return far; }
        var locked = Moves_(false); var loose = Moves_(true); if(looks) Console.WriteLine($"     a foot in an emote: {locked * 100:0.0} cm locked, {loose * 100:0.0} cm free"); Check(locked < .02f, "locked legs move along", locked); Check(loose > .10f, "free legs don't", loose); Check(Told("seat", d => d.GetArrayLength() == 9 && d[8].GetInt32() == 1), "told of free legs", Said()); Check(Finite(), "a body that's nowhere");
        Party.Seats.Legs = false; Frames(60); Check(Vector3.Distance(Drawn("j_kosi"), hips) < .02f, "they don't sit still again", Drawn("j_kosi") - hips);
        // out cold: they stay in it, the head goes down
        var sleep = h.Get("passedOut")!; var sleepy = Headless.Field(sleep.GetType(), "sleepy")!.GetValue(sleep)!; h.Setting("RpPassOut", true); var chin = Ahead("j_kao").Y; sleepy.GetType().GetMethod("GoNow", Headless.Any)!.Invoke(sleepy, [60f]);
        for(var i = 0; i < 240; i++) { Frame(); h.Call("passedOut.Update"); h.Call("passedOut.Pose"); } Check((bool)Headless.Kind("PassedOut")!.GetMethod("Is", Headless.Any)!.Invoke(null, [me])!, "not out"); Check(((string)Party.Seats.Mine).Length > 0, "out: not in the tub any more"); Check(Vector3.Distance(Drawn("j_kosi"), hips) < .03f, "out: sunk through it", Drawn("j_kosi") - hips); Check(Ahead("j_kao").Y < chin - .15f, "out: the head stays up", $"{chin:0.00} {Ahead("j_kao").Y:0.00}"); Check(Drawn("j_kao").Y - ((Vector3)tub.P.Grip.At).Y > .80f, "out: the face in the water", InTub(tub, "j_kao")); Check(Finite(), "out: a body that's nowhere");
        h.Call("passedOut.Clear"); shoes = 0; Frames(20); Outside(tub);
    }

    /// <summary>The bar with "Get out" and the others: pulled away by one of its buttons without that doing anything, there still when it's next up, back again by its menu; a click does what the button says.</summary>
    private static void BarMoved() {
        var tub = Inside(out var key); var io = ImGui.GetIO(); if(Open.Of(h.Settings).RpGameViews is null) h.Setting("RpGameViews", new Dictionary<string, Vector3>()); var views = (Dictionary<string, Vector3>)((Open)Open.Of(h.Settings).RpGameViews).It!; views.Remove("around"); Frames(20);
        bool On(Vector2 at) { io.MousePos = at; Frame(); return (bool)games.Cards.Buttons.cardOver; }
        // (its first button: along the line it says it's on)
        Vector2? First() { var y = views.TryGetValue("around", out var v) && v.X >= 0 ? Math.Clamp(v.Y * io.DisplaySize.Y, 14, io.DisplaySize.Y - 14) : 55; for(var x = 4; x < io.DisplaySize.X; x += 24) if(On(new(x, y))) { while(On(new(x - 3, y))) x -= 3; return new(x + 15, y); } return null; }
        bool Sat() => (int)Party.Seats.Mine.Length > 0; var was = First();
        Check(was != null, "no bar at the top"); if(was is not { } from) return; if(looks) Console.WriteLine($"     its first button at {from}");
        void Press(Vector2 at, int button = 0) { On(at); io.MouseDown[button] = true; Frame(); } void Lets(int button = 0) { io.MouseDown[button] = false; Frame(); Frame(); }
        foreach(var by in new Vector2[] { new(180, 300), new(-60, 90), new(3000, 3000), new(-9000, -9000), new(260, 240) }) {
            var before = from; Press(from); for(var i = 1; i <= 12; i++) { io.MousePos = from + by * i / 12; Frame(); } Lets(); Check(Sat(), "pulled along, and out of the tub");
            var saved = views.TryGetValue("around", out var at) && at.X is >= 0 and <= 1 && at.Y is >= 0 and <= 1; Check(saved, "where it's been pulled to isn't kept", at);
            var now = First(); Check(now != null, "it's gone out of the screen", by); if(now is not { } there) return; from = there;
            if(MathF.Abs(by.X) < 1000) Check(Vector2.Distance(there - before, by) < 34, "it isn't where it was pulled to", (before, by, there)); if(looks) Console.WriteLine($"     pulled by {by}: at {there}");
        }
        // let go of beside the button: nothing. A click: out
        Press(from); io.MousePos = from + new Vector2(0, 4); Frame(); Check(Sat(), "it acts before it's let go of"); io.MousePos = from + new Vector2(0, 400); Frame(); Lets(); Check(Sat(), "let go of far off, and out of the tub");
        var again = First(); Check(again != null, "gone"); if(again is not { } last) return;
        Press(last, 1); Lets(1); Check((bool)ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel), "no menu to put it back"); io.MousePos = new(3, 3); Press(new(3, 3)); Lets(); Frames(3);
        views["around"] = new(-1, -1, 1); Frames(3); var home = First(); Check(home is { } h_ && Vector2.Distance(h_, was.Value) < 2, "put back, and somewhere else", home);
        Press(home ?? last); Lets(); Check(!Sat(), "a click on it does nothing"); io.MousePos = new(-9000); views.Remove("around"); Frames(5); Gone(tub); Frames(5);
    }

    /// <summary>From place to place in a sauna with both hands on yourself: off gently, and where the hands are bound for, which way they're turned, stays with the body in every frame.</summary>
    private static void HandsGoOver() {
        _ = Party; stands = Stood; mySkeleton->Transform.Scale = Vector3.One; var item = Up("rp_sauna", Stood + new Vector3(0, 0, 3.2f)); Frames(5); Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), "not sat down"); Frames(150);
        var took = Headless.Kind("HandSlots")!.GetMethod("Take", Headless.Any)!; object own = h.Get("holds")!.GetType().GetProperty("Own", Headless.Any)!.GetValue(h.Get("holds"))!; var holds = new dynamic[2];
        void Holds() { for(var side = 0; side < 2; side++) { var hold = Headless.New("HandHold", ("Side", side), ("Actor", me), ("Zone", 0), ("Weight", 1f), ("SurfaceWorld", Drawn("j_sebo_c") + new Vector3(side == 0 ? .1f : -.1f, 0, .08f)), ("OutwardWorld", Ahead("j_sebo_c")), ("SmoothFingers", Ahead("j_sebo_c")), ("SmoothFace", -Ahead("j_sebo_c"))); took.Invoke(own, [side, hold]); holds[side] = Open.Of(hold); } }
        float most = 0, first = 0, off = 0, turned = 0, over = 0; var frames = 0; var longest = 0;
        for(var go = 0; go < 7; go++) {
            Holds(); var chest = Drawn("j_sebo_c"); var began = chest; var speed = 0f; Vector3 way0 = Ahead("j_sebo_c"); var rel = new Vector3[2]; for(var i = 0; i < 2; i++) rel[i] = (Vector3)holds[i].Part.SurfaceWorld - chest;
            Party.Seats.MoveOver(); var till = 0;
            for(var i = 0; i < 110; i++) {
                Frame(); frames++; var now = Drawn("j_sebo_c"); var gone = Vector3.Distance(now, chest); if(i == 0) first = MathF.Max(first, gone); most = MathF.Max(most, gone); over = MathF.Max(over, gone - speed); speed = gone; if(gone > .002f) till = i; chest = now;
                var way = Ahead("j_sebo_c"); var round = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z) - MathF.Atan2(way0.X, way0.Z));
                for(var side = 0; side < 2; side++) {
                    off = MathF.Max(off, Vector3.Distance((Vector3)holds[side].Part.SurfaceWorld, now + Vector3.Transform(rel[side], round)));
                    foreach(var (kept, was) in new (Vector3, Vector3)[] { ((Vector3)holds[side].Part.OutwardWorld, way0), ((Vector3)holds[side].Arm.SmoothFingers, way0), ((Vector3)holds[side].Arm.SmoothFace, -way0) }) turned = MathF.Max(turned, Vector3.Distance(kept, Vector3.Transform(was, round)));
                }
            }
            longest = Math.Max(longest, till); if(looks) Console.WriteLine($"     over {go}: {Vector3.Distance(began, chest):0.00} m in {till} frames, first {first * 100:0.0} cm, most {most * 100:0.0} cm a frame, faster by {over * 100:0.0} at most; the hands' goals off {off * 100:0.00} cm, {turned:0.000}");
        }
        for(var side = 0; side < 2; side++) Headless.Kind("HandSlots")!.GetMethod("Drop", Headless.Any)!.Invoke(own, [side]);
        Check(first < .02f, "it sets off all at once", first); Check(over < .035f, "a jerk on the way over", over); Check(longest < 100, "it takes too long", longest);
        Check(off < .015f, "the hands go for where the body was", off); Check(turned < .03f, "the hands are turned as the body was", turned); Gone(item); Frames(5);
    }
}
