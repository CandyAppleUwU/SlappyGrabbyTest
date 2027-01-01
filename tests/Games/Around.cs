using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace GrabbySlappy.Tests;

// What stands about and isn't a game: ridden, sat on, cooked at, typed at, worn, put on a tray. Each by you, told of, and the same by a pair; and let go of whatever becomes of it.
internal static unsafe partial class Program {
    private static dynamic Party { get { if(!follows) { follows = true; Headless.Asked(typeof(FFXIVClientStructs.FFXIV.Client.Game.Character.Character), "IsJumping", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint>)&Nothing); } return games.Around; } }
    /// <summary>What a pair's plugin says of it.</summary>
    private static void Tells(string more) { Heard(JsonDocument.Parse("{\"v\":1" + more + "}").RootElement); }
    private static void Quiet() { Tells(""); }
    private static bool Told(string name, Func<JsonElement, bool> right) => Said().TryGetProperty(name, out var one) && right(one);

    private static void Riding() { _ = Party;
        foreach(var type in new[] { "rp_bike", "rp_scooter", "rp_skateboard" }) {
            var item = Up(type, Stood + new Vector3(0, 0, 2.5f)); Frames(5); string key = item.Key;
            Party.Rides.Click(item); Check(Till(6, () => (string)Party.Rides.Mine == key), type + ": over to it and on"); Check(Till(3, () => (bool)Party.Rides.Rides_(me)), type + ": on it");
            Frames(60); Check(Finite(), type + ": a body that's nowhere"); Check(Told("ride", d => d[0].GetString() == key), type + ": told of", Said());
            for(var i = 0; i < 90; i++) { stands += new Vector3(.05f, 0, .02f); Frame(); } var off = (Vector3)item.P.Grip.At - stands; Check(new Vector2(off.X, off.Z).Length() < 1.2f, type + ": it comes along", off); Check(Finite(), type + ": a body that's nowhere, riding");
            Party.Rides.GetOff(); Check(Till(4, () => !(bool)Party.Rides.Any), type + ": off it"); Check(!Said().TryGetProperty("ride", out _), type + ": still told of");
            // (taken away under you)
            Frames(5); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); Gone(item); Check(Till(4, () => !(bool)Party.Rides.Any), type + ": gone under you"); stands = Stood; Frames(5);
            var a = Up(type, There + new Vector3(.5f, 0, 0), ours: false); Frames(3); key = a.Key; for(var i = 0; i < 60; i++) { Tells($",\"ride\":[\"{key}\",{i / 20}]"); Frame(); } Check((bool)Party.Rides.Rides_(pal), type + ": a pair's on theirs");
            Party.Rides.Click(a); Frames(5); Check(((string)Party.Rides.Mine).Length == 0, type + ": two on one"); Quiet(); Check(Till(4, () => !(bool)Party.Rides.Any), type + ": the pair's off"); Gone(a); Frames(3);
        }
    }

    // ---- as it's seen: a head on its neck, soles on what they stand on, hands on the bars
    private static Vector3 At(string bone) { for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == bone) { var t = myPose->ModelPose[i].Translation; return (Vector3)mySkeleton->Transform.Position + Vector3.Transform(new Vector3(t.X, t.Y, t.Z), (Quaternion)mySkeleton->Transform.Rotation); } return default; }
    private static float FaceOff() { Body.Pose = myPose; return Body.FaceOff(myPose, myFace, Stands("j_kao")); }
    private static FFXIVClientStructs.Havok.Common.Base.Math.QsTransform.hkQsTransformf Stands(string bone) { var had = new FFXIVClientStructs.Havok.Common.Base.Math.QsTransform.hkQsTransformf[myPose->ModelPose.Length]; for(var i = 0; i < had.Length; i++) had[i] = myPose->ModelPose[i]; Body.Stand(); var one = myPose->ModelPose[Body.HeadOf(myPose)]; for(var i = 0; i < had.Length; i++) myPose->ModelPose.Data[i] = had[i]; return one; }
    /// <summary>A spot of the world's, as that thing is made.</summary>
    private static Vector3 Made(dynamic item, Vector3 world) { float size = item.P.Size; Vector3 at = item.P.Grip.At, anchor = item.P.Rig.Anchor; Quaternion turn = item.P.Grip.Turn; return anchor + Vector3.Transform(world - at, Quaternion.Inverse(turn)) / size; }

    private static int Bone(string name) { for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == name) return i; throw new InvalidOperationException(name); }
    private static List<Matrix4x4> Bones() { var all = new List<Matrix4x4>(); for(var i = 0; i < myPose->ModelPose.Length; i++) { var b = myPose->ModelPose[i]; var m = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(new Quaternion(b.Rotation.X, b.Rotation.Y, b.Rotation.Z, b.Rotation.W))); m.Translation = new(b.Translation.X, b.Translation.Y, b.Translation.Z); all.Add(m); } return all; }
    private static Vector3 World(Vector3 model) => (Vector3)mySkeleton->Transform.Position + Vector3.Transform(model * (Vector3)mySkeleton->Transform.Scale, (Quaternion)mySkeleton->Transform.Rotation);

    /// <summary>Fast along a road: the arms sway, they don't twitch; and what an elbow was swung to in a tub isn't kept out of it.</summary>
    private static void CalmArms() { _ = Party;
        foreach(var type in new[] { "rp_skateboard", "rp_scooter", "rp_bike" }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 1)); Frames(3); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); Frames(30);
            Vector3 b = default, c = default; var worst = 0f; var sways = (Low: 9f, High: -9f);
            for(var i = 0; i < 240; i++) {
                stands += new Vector3(0, 0, .035f); Frame(); dynamic r = Party.Rides.Riders[me]; var a = At("j_te_l") - stands;
                if(i > 60 && (float)r.Motion.Push < 0) { worst = MathF.Max(worst, (a - 2 * b + c).Length()); sways = (MathF.Min(sways.Low, a.X), MathF.Max(sways.High, a.X)); }
                (b, c) = (a, b);
            }
            if(looks) Console.WriteLine($"     {type}: the hand jumps by {worst * 1000:0.0} mm a frame at most, sways {(sways.High - sways.Low) * 1000:0} mm");
            Check(worst < .012f, type + ": the arms twitch", $"{worst * 1000:0.0} mm"); Party.Rides.GetOff(); Till(4, () => !(bool)Party.Rides.Any); Gone(item); Frames(3);
        }
        stands = Stood; Frames(3); var swing = (float[])h.Get("grabbing.freeSwing")!; swing[0] = .3f; void Elbows() { h["inBoneUpdate"] = true; h.Call("grabbing.SwingFreeElbows", (nint)0, false, (bool)Party.HasYou); h["inBoneUpdate"] = false; }
        var tub = Up("rp_hottub", Stood + new Vector3(0, 0, 2.5f)); Frames(5); Party.Seats.Click(tub); Till(9, () => ((string)Party.Seats.Mine).Length > 0); for(var i = 0; i < 20; i++) { Frame(); Elbows(); }
        Check(swing[0] == 0, "in a tub: the elbow's as it was stood", swing[0]); swing[0] = 1.2f; swing[1] = -.8f; for(var i = 0; i < 20; i++) { Frame(); Elbows(); } Check(swing[0] == 1.2f, "swung in a tub: it stays there", swing[0]);
        Party.Seats.GetUp(); for(var i = 0; i < 20; i++) { Frame(); Elbows(); } Check(swing[0] == .3f && swing[1] == 0, "out of it: the elbows as before", $"{swing[0]} {swing[1]}"); swing[0] = 0; Elbows(); Till(4, () => !(bool)Party.Seats.Any); Gone(tub); stands = Stood; Frames(3);
    }

    /// <summary>Longer legs by Customize+, put on after the pose: the feet as they're drawn are on the pedals, and the knees come up no higher than short ones do.</summary>
    private static void LongLegs() { _ = Party;
        var heights = new List<(string What, float Knee, float Foot)>();
        foreach(var (upper, lower, high) in new[] { (1f, 1f, 0f), (1f, 1f, .11f), (1.18f, 1.18f, 0f), (1.30f, 1.22f, .11f) }) {
            shoes = high; stands = Stood; var item = Up("rp_bike", Stood + new Vector3(0, 0, 1)); Frames(3); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me));
            var legs = Headless.Field(h.Call("BodyFor", me)!.GetType(), "Legs")!.GetValue(h.Call("BodyFor", me))!; var up = new Vector3(0, (upper + lower - 2) * .42f, 0);
            Vector3[] seen = new Vector3[6]; string[] names = ["j_asi_a_l", "j_asi_b_l", "j_asi_d_l", "j_asi_a_r", "j_asi_b_r", "j_asi_d_r"]; float knee = -9, foot = 0, reach = 0, wheels = 0; var n = 0;
            for(var i = 0; i < 200; i++) {
                stands += new Vector3(0, 0, .05f); Frame();
                // (as it's left, and as it'd be drawn)
                var left = Bones().ToArray(); var drawn = left.Select(m => { m.Translation += up; return m; }).ToArray();
                for(var s = 0; s < 2; s++) {
                    int a = Bone(names[s * 3]), b = Bone(names[s * 3 + 1]), d = Bone(names[s * 3 + 2]); var hip = left[a].Translation + up; var kneeAt = hip + (left[b].Translation - left[a].Translation) * upper; var ankle = kneeAt + (left[d].Translation - left[b].Translation) * lower;
                    drawn[b].Translation = kneeAt; drawn[d].Translation = ankle; (seen[s * 3], seen[s * 3 + 1], seen[s * 3 + 2]) = (hip, kneeAt, ankle);
                }
                left.CopyTo((System.Numerics.Matrix4x4[])legs.GetType().GetMethod("Left", Headless.Any)!.Invoke(legs, [left.Length, (int)h.Get("renderFrame")!])!, 0); legs.GetType().GetMethod("Drawn", Headless.Any)!.Invoke(legs, [drawn]);
                if(i < 120) continue; n++;
                // (whatever their legs are and their shoes: its wheels on the ground, they come down to it)
                foreach(var one in new[] { 0, 1 }) { float[] w = item.P.Rig.Wheels[one]; var under = (Vector3)item.P.Grip.At + Vector3.Transform((new Vector3(w[0], w[1], w[2] - w[3]) - (Vector3)item.P.Rig.Anchor) * (float)item.P.Size, (Quaternion)item.P.Grip.Turn); wheels = MathF.Max(wheels, MathF.Abs(under.Y - stands.Y)); }
                // (how far over the hips the higher knee gets, by the thigh; how far the foot's joint is from its pedal, by what it is with legs as made)
                float thigh = Vector3.Distance(seen[0], seen[1]); knee = MathF.Max(knee, MathF.Max(seen[1].Y - seen[0].Y, seen[4].Y - seen[3].Y) / thigh);
                dynamic r = Party.Rides.Riders[me]; Vector3 barAt = r.Shape.Bars; reach = MathF.Max(reach, Vector3.Distance(Made(item, At("j_naka_a_l")), (Vector3)r.Shape.HeadFoot + Vector3.Transform(barAt - (Vector3)r.Shape.HeadFoot, Quaternion.CreateFromAxisAngle((Vector3)r.Shape.HeadWay, (float)r.Motion.Steer))) * (float)item.P.Size); float[] crank = item.P.Rig.Crank; float turns = r.Motion.Cranks; var (sn, cs) = MathF.SinCos(turns); float size = item.P.Size;
                for(var s = 0; s < 2; s++) { var way = s == 0 ? -1f : 1; var pedal = new Vector3(crank[0] + way * crank[3] * cs, s == 0 ? crank[4] : -crank[4], crank[2] - way * crank[3] * sn); var at = Made(item, World(seen[s * 3 + 2])); foot = MathF.Max(foot, MathF.Abs(Vector3.Distance(at, pedal) * size - high - .125f)); }
            }
            heights.Add(($"legs {upper:0.00} {lower:0.00}, shoes {high}", knee, foot)); if(looks) Console.WriteLine($"     {heights[^1].What}: knee {knee * 100:0} % of the thigh over the hip, foot off by {foot * 1000:0} mm, ride {(float)item.P.Size:0.00}, hands off the bars {(reach - up.Y) * 1000:0} mm, post {(float)((dynamic)Party.Rides.Riders[me]).Pose.Post:0.000}");
            if(looks) Console.WriteLine($"     its wheels {wheels * 1000:0} mm off the ground"); Check(wheels < .02f, $"bicycle, legs {upper:0.00} {lower:0.00}, shoes {high}: it's off the ground", wheels);
            Party.Rides.GetOff(); Till(4, () => !(bool)Party.Rides.Any); Gone(item); Frames(3);
        }
        foreach(var (what, knee, foot) in heights) { Check(knee < heights[0].Knee + .16f, "bicycle, " + what + ": the knees come up too high", $"{knee:0.00}, as made {heights[0].Knee:0.00}"); Check(foot < heights[0].Foot + .03f, "bicycle, " + what + ": the feet aren't on the pedals", $"{foot * 1000:0} mm, as made {heights[0].Foot * 1000:0}"); }
        shoes = 0; stands = Stood; Frames(3);
    }

    /// <summary>Whom they've picked: their head goes there while they ride, and back to the road after.</summary>
    private static void LooksRiding() {
        _ = Party; foreach(var type in new[] { "rp_bike", "rp_scooter", "rp_skateboard" }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 1)); Frames(3); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); Frames(40); var road = Ahead("j_kao"); var worst = 0f; var face = 0f; var jerk = 0f; var had = road;
            foreach(var round in new[] { -1f, -.5f, .5f, 1f }) {
                Vector3 to = default; for(var i = 0; i < 100; i++) { stands += new Vector3(0, 0, .04f); to = Drawn("j_kao") + Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, round)) * 4; Sights(to); Frame(); var now = Ahead("j_kao"); jerk = MathF.Max(jerk, MathF.Acos(Math.Clamp(Vector3.Dot(had, now), -1, 1))); had = now; face = MathF.Max(face, FaceOff()); }
                var off = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(to - Drawn("j_kao")), Ahead("j_kao")), -1, 1)); worst = MathF.Max(worst, off); if(looks) Console.WriteLine($"     {type}, {round * 57.3f:0} deg round: off by {off * 57.3f:0} deg");
            }
            Check(worst < .14f, type + ": the head isn't turned to whom they've picked", worst * 57.3f); Check(face < .003f, type + ": the face isn't on the head", face); Check(jerk < .12f, type + ": the head jerks round", jerk * 57.3f); Sights(null); for(var i = 0; i < 120; i++) { stands += new Vector3(0, 0, .04f); Frame(); } Check(Vector3.Dot(road, Ahead("j_kao")) > .95f, type + ": it doesn't look at the road again", Ahead("j_kao"));
            Party.Rides.GetOff(); Till(4, () => !(bool)Party.Rides.Any); Gone(item); Frames(3);
        }
        stands = Stood; Frames(3); void Sights(Vector3? at) { Party.Rides.Riders[me].Looks = at; if(at is { } on) sways = () => Vanilla(on); else { sways = null; eased = default; } }
    }

    private static void RidingSeen() {
        _ = Party;
        foreach(var high in new[] { 0f, .11f }) foreach(var type in new[] { "rp_bike", "rp_scooter", "rp_skateboard" }) foreach(var hill in new[] { 0f, .4f, -.4f }) {
            shoes = high; stands = Stood; var name = $"{type}, shoes {high}, hill {hill}"; var item = Up(type, Stood + new Vector3(0, 0, 1)); Frames(3); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); Frames(40);
            dynamic r = Party.Rides.Riders[me]; var motion = ((Open)r.Motion).It!; Part_[] was = []; float turned = 0, face = 0, deck = 0, bars = 0, over = 0, low = 9; var n = 0;
            for(var i = 0; i < 110; i++) {
                var slope = Headless.Field(motion.GetType(), "slope")!; slope.SetValue(motion, Activator.CreateInstance(slope.FieldType, hill)); stands += new Vector3(0, hill * .06f, .06f); Frame(); if(i < 60) continue; n++;
                face = MathF.Max(face, FaceOff()); float size = item.P.Size; var shape = r.Shape; Vector3 barAt = shape.Bars; float up = r.Pose.BarsUp; Vector3 way = shape.HeadWay, pivot = shape.HeadFoot; float steer = r.Motion.Steer;
                if(type != "rp_skateboard") foreach(var side in new[] { 1f, -1f }) { var grip = pivot + way * up + Vector3.Transform(barAt with { Y = side * barAt.Y } - pivot, Quaternion.CreateFromAxisAngle(way, steer)); bars = MathF.Max(bars, Vector3.Distance(Made(item, At(side > 0 ? "j_naka_a_l" : "j_naka_a_r")), grip) * size); }
                // (the front foot, that never leaves it: the joint of its toes as high over the deck as it's over a floor, and its shoe)
                if(i % 10 == 0 && type != "rp_bike") { var toe = Made(item, At("j_asi_e_l")); deck = MathF.Max(deck, MathF.Abs((toe.Z - (float)shape.Deck) * size - high - Rest("j_asi_e_l").Y)); } over = MathF.Max(over, MathF.Abs(MathF.Atan2(At("j_kao").Z - At("j_kosi").Z, At("j_kao").Y - At("j_kosi").Y)));
                object? made = item.DrinkParts is Open o_ ? o_.It : item.DrinkParts; if(made == null) continue; var bones = ((IEnumerable)made).Cast<object>().Select(o => (Quaternion)Headless.Field(o.GetType(), "Turn")!.GetValue(o)!).ToArray(); int wheel = (int)(float)item.P.Rig.Wheels[0][4]; if(was.Length > 0) turned += 1 - MathF.Abs(Quaternion.Dot(bones[wheel], was[wheel].Turn)); was = bones.Select(q => new Part_(q)).ToArray();
                foreach(var wheel_ in new[] { 0, 1 }) { float[] w = item.P.Rig.Wheels[wheel_]; var spot = (Vector3)item.P.Grip.At + Vector3.Transform((new Vector3(w[0], w[1], w[2] - w[3]) - (Vector3)item.P.Rig.Anchor) * size, (Quaternion)item.P.Grip.Turn); var ground = stands.Y + (spot.Z - stands.Z) * MathF.Tan(hill); low = MathF.Min(low, spot.Y - ground); over = MathF.Max(over, 0); if(MathF.Abs(spot.Y - ground) > .05f && wheel_ == 0 && i == 109) Check(false, name + ": its wheels aren't on the ground", spot.Y - ground); }
            }
            if(looks) Console.WriteLine($"     {name}: face {face * 1000:0.0} mm, foot off the deck {deck * 1000:0} mm, knuckles from the bar {bars * 1000:0} mm, back {over * 57.3f:0} deg, wheels {turned:0.00}, lowest {low * 1000:0} mm");
            Check(face < .003f, name + ": the face isn't on the head", face); Check(turned > .1f, name + ": its wheels don't turn", turned); Check(deck < .025f, name + ": the foot isn't on it", deck); Check(bars < .075f, name + ": the hands aren't on the bars", bars); Check(Finite(), name + ": a body that's nowhere");
            Party.Rides.GetOff(); Till(4, () => !(bool)Party.Rides.Any); Gone(item); Frames(3);
        }
        shoes = 0; stands = Stood; Frames(3);
        foreach(var type in new[] { "rp_hottub" }) { var item = Up(type, Stood + new Vector3(0, 0, 2.5f)); Frames(3); Party.Seats.Click(item); Till(9, () => ((string)Party.Seats.Mine).Length > 0); var worst = 0f; for(var i = 0; i < 120; i++) { Frame(); worst = MathF.Max(worst, FaceOff()); } Check(worst < .003f, type + ": the face isn't on the head", worst); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(3); }
    }
    private readonly record struct Part_(Quaternion Turn);
    private static bool looks = Environment.GetEnvironmentVariable("SEE") == "1";
    private static Vector3 Rest(string bone) { var had = new FFXIVClientStructs.Havok.Common.Base.Math.QsTransform.hkQsTransformf[myPose->ModelPose.Length]; for(var i = 0; i < had.Length; i++) had[i] = myPose->ModelPose[i]; Body.Pose = myPose; Body.Stand(); var at = At(bone) - (Vector3)mySkeleton->Transform.Position; for(var i = 0; i < had.Length; i++) myPose->ModelPose.Data[i] = had[i]; return at; }

    private static void Sitting() { _ = Party;
        foreach(var type in new[] { "rp_hottub" }) {
            var item = Up(type, Stood + new Vector3(0, 0, 2.5f)); Frames(5); string key = item.Key; int places = item.P.Rig.Sits.Length;
            Party.Seats.Click(item); Check(Till(9, () => (string)Party.Seats.Mine == key), type + ": over to it and down"); Check(Till(3, () => (bool)Party.Seats.Any && Told("seat", d => d[0].GetString() == key)), type + ": told of", Said());
            Frames(90); Check(Finite(), type + ": a body that's nowhere"); Check((int)Party.Seats.Free(item) == places - 1, type + ": one place less", (int)Party.Seats.Free(item));
            float? water = Party.Seats.Water(me); Check(water != null == (type == "rp_hottub"), type + ": how high the water is", water);
            // (a pair in a tub too: not in your place, but beside you)
            int mineAt = Said().GetProperty("seat")[1].GetInt32(); for(var i = 0; i < 60; i++) { Tells($",\"seat\":[\"{key}\",{mineAt},0]"); Frame(); } Check((int)Party.Seats.Free(item) == places - 1, type + ": two in one place");
            if(places > 1) { for(var i = 0; i < 60; i++) { Tells($",\"seat\":[\"{key}\",{(mineAt + 1) % places},1]"); Frame(); } Check((int)Party.Seats.Free(item) == places - 2, type + ": a pair beside you", (int)Party.Seats.Free(item)); }
            Quiet(); Party.Seats.GetUp(); Check(Till(4, () => !(bool)Party.Seats.Any), type + ": up again"); Party.Seats.Click(item); Till(9, () => ((string)Party.Seats.Mine).Length > 0); Gone(item); Check(Till(4, () => !(bool)Party.Seats.Any), type + ": gone under you"); stands = Stood; Frames(5);
        }
    }

    private static void Grilling() { _ = Party;
        var item = Up("rp_grill", Stood + new Vector3(0, 0, 1.1f)); Frames(3); long id = item.P.Id; string key = item.Key; var act = Headless.Kind("AroundSaid+Turning")!; object A(int n) => Enum.ToObject(act, n);
        dynamic On(int i) { return Party.Grills.Of(item).On[i]; } void I(int what, int spot) => Headless.Kind("Grills")!.GetMethod("I", Headless.Any)!.Invoke(((Open)Party.Grills).It, [((Open)item).It, A(what), spot]);
        scene.SetLit((long)me, id, true); I(1, 2); Check((bool)On(2).There, "a patty put on"); var since = Now; while(Now - since < 2) Frame(); float done = On(2).Down; Check(done is > .05f and < .3f, "it cooks on its lower side", done); I(0, 2); Check(Till(3, () => (bool)On(2).Over), "turned");
        Check(Told("gr", d => d[0].GetString() == key && d[1].GetInt32() == 2 && d[3].GetInt32() == 2), "told of", Said()); string says = Party.Grills.Says(item); Check(says.Length == 18 && says[6] == 'b' && says[0] == 'x', "what lies on it", says);
        // (somebody else at yours: theirs is done here, once each. Nonsense isn't)
        Tells($",\"gr\":[\"{key}\",5,1,0]"); Frames(5); Tells($",\"gr\":[\"{key}\",6,1,4]"); Frames(20); Check((bool)On(4).There, "a pair puts one on yours"); I(2, 4); Frames(20); Check(!(bool)On(4).There, "...once, not again and again");
        foreach(var bad in new[] { "7", "[]", "[1,2,3,4]", $"[\"{key}\",7,1,99]", $"[\"{key}\",8,1,-1]", $"[\"{key}\",9,77,1]" }) { Tells(",\"gr\":" + bad); Frames(3); } Quiet();
        // (and one of theirs, as they say it is)
        var theirs = Up("rp_grill", Stood + new Vector3(3, 0, 1), ours: false); Frames(3); Party.Grills.Hears(theirs, "a30x00b33x00x00x00"); dynamic there = Party.Grills.Of(theirs).On; Check((bool)there[0].There && !(bool)there[1].There && (bool)there[2].Over, "a pair's: as they say"); foreach(var bad in new[] { "", "a30", "zzzzzzzzzzzzzzzzzz", "a99b99a99b99a99b9é" }) Party.Grills.Hears(theirs, bad); Frames(5);
        Gone(theirs); Gone(item); Frames(5);
    }

    private static void Typing() { _ = Party;
        var item = Up("rp_laptop", Stood + new Vector3(0, .8f, .45f)); Frames(5); string key = item.Key; Party.Laptops.Click(item); Frames(60); Check((string)Party.Laptops.Mine == key && Told("lap", d => d.GetString() == key), "typed at, told of", Said());
        Check((bool)Party.Laptops.Holds(me, 0) && (bool)Party.Laptops.Holds(me, 1), "both hands on it"); Check(Finite(), "a body that's nowhere"); stands += new Vector3(0, 0, -1.2f); Check(Till(2, () => !(bool)Party.Laptops.Any), "walked off: no more of it");
        stands = Stood; Frames(3); for(var i = 0; i < 30; i++) { Tells($",\"lap\":\"{key}\""); Frame(); } Check((bool)Party.Laptops.Any, "a pair at it"); Gone(item); Frames(5); Check(!(bool)Party.Laptops.Any, "gone: nobody's at it"); Quiet(); Frames(2);
    }

    private static void Cuffed() { _ = Party;
        var item = props.Equip(me, 1, "rp_handcuffs", 1f); item.Key = "ABCDEF0199"; item.Shown = true; Frames(30); Party.Cuffs.PutOn(item, true); Frames(90); Check((bool)Party.Cuffs.Has(me), "on"); Check(Finite(), "a body that's nowhere"); Check(Told("cuff", d => d[0].GetString() == "ABCDEF0199" && d[1].GetInt32() == 1), "told of", Said());
        // (an arm that Customize+ turns once it's posed: the cuffs go round it where it's drawn, and the hands still come together)
        foreach(var behind in new[] { false, true }) {
            if((bool)Party.Cuffs.Behind != behind) Party.Cuffs.Turn(); Frames(120); var straight = Vector3.Distance(Seen("j_te_l", 0), Seen("j_te_r", 0)); for(var i = 0; i < 150; i++) { Frame(); Seen("j_te_l", 14); }
            Vector3 left = Seen("j_te_l", 14), right = Seen("j_te_r", 14); var apart = Vector3.Distance(left, right); if(looks) Console.WriteLine($"     cuffed, {(behind ? "behind" : "in front")}: the wrists {straight * 100:0.0} cm apart, with a turned arm {apart * 100:0.0}, posed {Vector3.Distance(At("j_te_l"), At("j_te_r")) * 100:0.0}");
            Check(straight > .10f, "the hands go through each other", straight); Check(MathF.Abs(apart - straight) < .03f, "a turned arm: the wrists aren't together", $"{apart} {straight}"); Vector3 ring = Ring(item, 0); Check(Vector3.Distance(ring, left) < .05f, "a turned arm: the cuff isn't round it", Vector3.Distance(ring, left)); Frames(3);
        }
        // moved by its handle
        h.Setting("RpCuffUp", 0f); Frames(60); var low = At("j_te_l").Y; h.Setting("RpCuffUp", 1f); Frames(90); Check(At("j_te_l").Y > low + .06f, "not higher", At("j_te_l").Y - low); h.Setting("RpCuffUp", 0f);
        // the chain: from eye to eye, each link in the next, however near or far the wrists are
        foreach(var far in new[] { 0f, .5f, 1f }) foreach(var behind in new[] { false, true }) { h.Setting("RpCuffApart", far); if((bool)Party.Cuffs.Behind != behind) Party.Cuffs.Turn(); Frames(100); float[] c = Chain(item); var off = Enumerable.Range(0, 4).Max(i => c[i]); if(looks) Console.WriteLine($"     chain, {far:0.0} apart{(behind ? " behind" : "")}: {string.Join(" ", c.Select(x => $"{x * 1000:0.0}"))} mm"); Check(off < .0155f * (float)item.P.Size * (c[4] > 1.01f ? c[4] : 1), "the chain's in pieces", off); }
        h.Setting("RpCuffApart", 0f);
        // bent over: dragged down in the world they go down, and in to their back; and all of it back again
        if(!(bool)Party.Cuffs.Behind) Party.Cuffs.Turn(); sways = () => Bent(1.45f); Frames(120); var high = At("j_te_l").Y; for(var i = 0; i < 40; i++) { Party.Cuffs.Drag(new Vector3(0, -.01f, 0)); Frame(); } Frames(60); var lower = At("j_te_l").Y; if(looks) Console.WriteLine($"     bent over: the hands {high:0.00} up, dragged down {lower:0.00}"); Check(lower < high - .08f, "bent over: not to be dragged down", $"{high} {lower}");
        Check((bool)Party.Cuffs.Moved, "moved"); Party.Cuffs.Reset(); Frames(90); Check(!(bool)Party.Cuffs.Moved && MathF.Abs(At("j_te_l").Y - high) < .02f, "put back", At("j_te_l").Y - high); sways = null; Frames(20);
        Party.Cuffs.TakeOff(); Frames(5); Check(!(bool)Party.Cuffs.Any && !Said().TryGetProperty("cuff", out _), "off again", $"mine {Party.Cuffs.Mine} any {Party.Cuffs.Any} me {Party.Cuffs.Has(me)} pal {Party.Cuffs.Has(pal)} said {Said()} errors {string.Join(";", h.Errors.TakeLast(2))}"); Check(!((IDictionary)h.Get("props.items")!).Contains((long)item.P.Id), "taken off: still about"); Frames(5);
        // (nobody puts them on somebody else: a pair who has yours on, has them on themselves, never you)
        var theirs = Up("rp_handcuffs", There, ours: false); Party.Cuffs.PutOn(theirs, false); Frames(5); Check(!(bool)Party.Cuffs.Has(me), "a pair's aren't put on you"); string key = theirs.Key; for(var i = 0; i < 20; i++) { Tells($",\"cuff\":[\"{key}\",0,0,0,0.5]"); Frame(); }
        Check((bool)Party.Cuffs.Has(pal) && !(bool)Party.Cuffs.Has(me), "theirs, on them alone"); Quiet(); Frames(5); Check(!(bool)Party.Cuffs.Has(pal), "a pair's: off again"); Gone(theirs); Frames(5);
    }

    /// <summary>Told as it's drawn with the left arm turned by so much, as Customize+ would: where that has a bone, the world's.</summary>
    private static Vector3 Seen(string bone, float degrees) {
        var body = Headless.Dll.GetTypes().Select(t => t.GetMethod("BodyFor", Headless.Any)).First(m => m != null)!.Invoke(null, [me])!; var legs = Headless.Field(body.GetType(), "Legs")?.GetValue(body) ?? body.GetType().GetProperty("Legs", Headless.Any)!.GetValue(body)!; var n = myPose->ModelPose.Length; var left = new Matrix4x4[n]; int arm = -1, at = -1;
        for(var i = 0; i < n; i++) { var name = myPose->Skeleton->Bones[i].Name.String; if(name == "j_ude_a_l") arm = i; if(name == bone) at = i; var t = myPose->ModelPose[i].Translation; left[i] = Matrix4x4.CreateTranslation(t.X, t.Y, t.Z); }
        var drawn = (Matrix4x4[])left.Clone(); var under = new bool[n]; var pin = left[arm].Translation; var by = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(1, .4f, .2f)), degrees * MathF.PI / 180);
        for(var i = 0; i < n; i++) { under[i] = i == arm || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(under[i]) drawn[i] = Matrix4x4.CreateTranslation(pin + Vector3.Transform(left[i].Translation - pin, by)); }
        left.CopyTo((System.Numerics.Matrix4x4[])legs.GetType().GetMethod("Left", Headless.Any)!.Invoke(legs, [left.Length, frame])!, 0); legs.GetType().GetMethod("Drawn", Headless.Any)!.Invoke(legs, [drawn]); return World(drawn[at].Translation);
    }
    /// <summary>All of them bent forward at the hips by so much.</summary>
    private static void Bent(float by) {
        int hips = -1; for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == "j_sebo_a") hips = i; if(hips < 0) return; var q = Quaternion.CreateFromAxisAngle(Vector3.UnitX, by); var pin = myPose->ModelPose[hips].Translation; var p0 = new Vector3(pin.X, pin.Y, pin.Z); var under = new bool[myPose->Skeleton->Bones.Length];
        for(var i = 0; i < under.Length; i++) { under[i] = i == hips || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var p = p0 + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - p0, q); var r = Quaternion.Normalize(q * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (r.X, r.Y, r.Z, r.W); }
    }
    /// <summary>How far the ends of the chain are off what they hang in - eye to link, link to link twice, link to eye (metres) - and how far it's drawn out.</summary>
    private static float[] Chain(dynamic item) {
        var parts = (Array)(item.DrinkParts is Open o ? o.It! : item.DrinkParts); T Of<T>(int i, string n) => (T)Headless.Field(parts.GetValue(i)!.GetType(), n)!.GetValue(parts.GetValue(i)!)!; var anchor = (Vector3)item.P.Rig.Anchor; float size = item.P.Size; Vector3 grip = item.P.Grip.At;
        Vector3 On(int i, Vector3 own) => grip + (Of<Vector3>(i, "Offset") + Vector3.Transform(own * Of<Vector3>(i, "Scale"), Of<Quaternion>(i, "Turn")) - anchor) * size; Vector3 End(int i, float s) => On(5 + i, new((i - 1) * .015f + s * .012f, 0, 0));
        return [Vector3.Distance(On(1, new(-.030f, 0, 0)), End(0, -1)), Vector3.Distance(End(0, 1), End(1, -1)), Vector3.Distance(End(1, 1), End(2, -1)), Vector3.Distance(End(2, 1), On(3, new(.030f, 0, 0))), Of<Vector3>(5, "Scale").X];
    }
    /// <summary>Where the middle of that one of a pair of cuffs is, the world's.</summary>
    private static Vector3 Ring(dynamic item, int side) { float[] hoop = item.P.Rig.Hoops[side]; object part = ((Array)(item.DrinkParts is Open o ? o.It! : item.DrinkParts)).GetValue(1 + 2 * side)!; Vector3 P(string n) => (Vector3)Headless.Field(part.GetType(), n)!.GetValue(part)!; var turn = (Quaternion)Headless.Field(part.GetType(), "Turn")!.GetValue(part)!; var own = P("Offset") + Vector3.Transform(new Vector3(hoop[0], hoop[1], hoop[2]) * P("Scale"), turn); return (Vector3)item.P.Grip.At + (own - (Vector3)item.P.Rig.Anchor) * (float)item.P.Size; }

    private static void OnTrays() { _ = Party;
        var tray = Up("rp_tray_wood", Stood + new Vector3(0, .8f, 1)); Frames(10); int seats = tray.P.Rig.Seats.Length; Vector3 at = Open.Kind("Trays").SeatAt(tray, 0);
        var glass = props.Equip(me, 0, "rp_woodmug", 1f); glass.Key = "ABCDEF0188"; glass.Shown = true; Frames(20); scene.Put(glass.P.Id, at, .3f); Frames(10); Check(Party.Trays.On(tray, 0) is not null, "put down on it: it's on it"); Check((int)Party.Trays.FreeSeat(tray) == 1, "one place less", (int)Party.Trays.FreeSeat(tray)); Check(Told("tray", d => d.GetArrayLength() == 1 && d[0][1].GetString() == (string)tray.Key), "told of", Said());
        scene.Put(tray.P.Id, Stood + new Vector3(1, .8f, 1), 0f); Frames(20); Vector3 now = Open.Kind("Trays").SeatAt(tray, 0), stood = glass.P.Grip.At; Check(Vector3.Distance(now with { Y = 0 }, stood with { Y = 0 }) < .03f, "it goes along with it", stood - now);
        var left = (Vector3)glass.P.Grip.At; var hop = 0f; Gone(tray); for(var i = 0; i < 40 && (bool)props.Has((long)glass.P.Id); i++) { Frame(); if((bool)props.Has((long)glass.P.Id)) hop = MathF.Max(hop, Vector3.Distance((Vector3)glass.P.Grip.At, left)); } Check(!(bool)props.Has((long)glass.P.Id) && !(bool)Party.Trays.Any, "its tray's gone, and it's still there"); Check(hop < .02f, "it hops off before it goes", hop); Frames(5);
    }

    /// <summary>Put down anywhere on a tray, on one that's held too: it goes where that goes. And what's got moving parts is drawn with them.</summary>
    private static void AnywhereOnTrays() {
        _ = Party;
        foreach(var type in new[] { "rp_tray_wood", "rp_tray_round" }) foreach(var off in new[] { new Vector3(.02f, 0, .07f), new Vector3(-.10f, 0, .02f), new Vector3(.12f, .01f, -.05f) }) {
            var tray = Up(type, Stood + new Vector3(0, .8f, .6f)); Frames(8); var glass = props.Equip(me, 0, "rp_woodmug", 1f); glass.Key = "ABCDEF0177"; glass.Shown = true; Frames(10); Vector3 top = tray.P.Grip.At; scene.Put(glass.P.Id, top + off + new Vector3(0, .009f, 0), 0f); Frames(6);
            Check((bool)Party.Trays.Any, $"{type}: put down {off} from its middle, it isn't on it"); scene.PickUp((long)me, tray.P.Id, SlappyRight); Frames(120); Check(tray.P.Side is not null, type + ": taken up"); Vector3 held = tray.At, on = glass.P.Grip.At; Check(Vector3.Distance(held, on) < .30f && on.Y - held.Y is > -.06f and < .14f, $"{type}: what's on it stayed behind", on - held); Gone(glass); Gone(tray); Frames(4);
        }
        // (on one in the hand)
        var carried = props.Equip(me, 1, "rp_tray_wood", 1f); carried.Key = "ABCDEF0166"; carried.Shown = true; Frames(90); var cup = props.Equip(me, 0, "rp_woodmug", 1f); cup.Key = "ABCDEF0155"; cup.Shown = true; Frames(60); Vector3 seat = Open.Kind("Trays").SeatAt(carried, 0);
        scene.Place((long)me, cup.P.Id, seat, 0f); Check(Till(5, () => (bool)Party.Trays.Any && cup.P.Placed), "put down on one that's held"); Frames(20); Check(Vector3.Distance((Vector3)cup.P.Grip.At, (Vector3)carried.At) < .3f, "...and there", (Vector3)cup.P.Grip.At - (Vector3)carried.At); Gone(cup); Gone(carried); Frames(5);
        // (the parts that move: a laptop's lid shut in the hand, open on a table; handcuffs round two wrists)
        var laptop = Up("rp_laptop", Stood + new Vector3(0, .8f, .5f)); Frames(150); Check(Lid(laptop) < .05f, "a laptop on a table: open", Lid(laptop)); Gone(laptop); Frames(3); laptop = props.Equip(me, 1, "rp_laptop", 1f); laptop.Shown = true; Frames(150); Check(Lid(laptop) > .5f, "a laptop in the hand: shut", Lid(laptop)); Gone(laptop); Frames(3);
        var cuffs = props.Equip(me, 1, "rp_handcuffs", 1f); cuffs.Key = "ABCDEF0144"; cuffs.Shown = true; Frames(30); Party.Cuffs.PutOn(cuffs, false); Frames(120); Quaternion[] hoops = Turns(cuffs); Check(hoops.Length == 16 && hoops.Take(5).Distinct().Count() > 1, "handcuffs on: round each wrist by itself"); Party.Cuffs.TakeOff(); Frames(3); Gone(cuffs); Frames(3);
    }
    private static object SlappyRight => Enum.Parse(Headless.Dll.GetType("SlappyProps.Hand")!, "Right");
    private static Quaternion[] Turns(dynamic item) { object? made = item.DrinkParts is Open o ? o.It : item.DrinkParts; return made == null ? [] : ((IEnumerable)made).Cast<object>().Select(p => (Quaternion)Headless.Field(p.GetType(), "Turn")!.GetValue(p)!).ToArray(); }
    /// <summary>How far shut its lid is: 0 open, 1 shut.</summary>
    private static float Lid(dynamic item) { var all = (Quaternion[])Turns(item); return all.Length < 3 ? -1 : MathF.Min(1, 2 * MathF.Acos(Math.Clamp(MathF.Abs(all[2].W), 0, 1)) / 1.95f); }

    /// <summary>Soup: a pot of it put down, a bowl ladled full. A tankard has drinks of its own; nuggets are eaten out of their box one after another.</summary>
    private static void Souped() {
        _ = Party; foreach(var left in new[] { "rp_bowl", "rp_pot", "rp_nuggets" }) { var one = props.Equip(me, 1, left, 1f); Check(one is not null, left + " can be had"); if(one is null) return; Gone(one); Frames(2); } scene = props.Scene; var doings = Open.Of(h.Get("propDoings")!); Check(doings.Drinks is not null, "drinks"); var recipe = Open.Kind("RpRecipes").Find("tomatobowl"); Check(recipe is not null, "the recipe"); if(recipe is null) return; Check((bool)recipe.Fits("rp_pot") && !(bool)recipe.Fits("rp_wine"), "a pot holds soup, a wine glass doesn't"); Check((bool)Open.Kind("RpRecipes").Find("lager").Fits("rp_tankard"), "beer out of a tankard");
        var bowl = props.Equip(me, 1, "rp_bowl", 0f); bowl.Key = "ABCDEF0133"; bowl.Shown = true; Frames(40); doings.Drinks.RpMakeIn(bowl, recipe, false); Frames(3); var pot = Held("rp_pot"); Check(pot is not null, "a pot of it, to be put down"); if(pot is null) return;
        Check(((string)doings.Drinks.RpMakingSays).Contains("pot"), "said so", (string)doings.Drinks.RpMakingSays); Frames(40); scene.Put(pot!.P.Id, stands + new Vector3(-.12f, .75f, .52f), 0f); pot.Shown = true;
        Check(Till(40, () => !(bool)doings.Drinks.RpMakingDrink), "ladled"); Check((float)bowl.P.Fill > .8f, "the bowl's full", (float)bowl.P.Fill); Check((float)pot.P.Fill < 1, "out of the pot", (float)pot.P.Fill); Gone(bowl); Gone(pot); Frames(60);
        foreach(var left in Mine("cutlery")) Gone(left); Frames(5);
        var box = props.Equip(me, 1, "rp_nuggets", 1f); box.Key = "ABCDEF0122"; box.Shown = true; Frames(50); int had = box.P.Count; doings.RpUseIt(box, Enum.Parse(Headless.Dll.GetType("SlappyProps.Use")!, "Eat"), 1); Check(Till(30, () => (int)box.P.Count <= had - 2), "two of them eaten without another click", $"{box.P.Count} of {had}"); Gone(box); Frames(3); foreach(var left in Mine("food")) Gone(left); Frames(5);
    }
    /// <summary>A cup of noodles eaten: what's lifted out of it never hangs through its bottom, and it lasts a while.</summary>
    private static void Noodled() {
        _ = Party; scene = props.Scene; var doings = Open.Of(h.Get("propDoings")!); var cup = props.Equip(me, 1, "rp_noodles", 1f); cup.Key = "ABCDEF0155"; cup.Shown = true; Frames(60); var rig = cup.P.Rig; float[] lifts = rig.Lifts; float bottom = ((float[])rig.Heap)[2], lowest = 9, step = 0; var hung = 0; var anchor = (Vector3)rig.Anchor;
        doings.RpUseIt(cup, Enum.Parse(Headless.Dll.GetType("SlappyProps.Use")!, "Dine"), 1); var was = new float[(int)lifts[1]];
        for(var i = 0; i < 60 * 14; i++) {
            Frame(); var parts = (Array)cup.P.Parts; if((float)cup.P.Works.BiteShown < .5f) { Array.Clear(was); continue; }
            for(var n = 0; n < (int)lifts[1]; n++) {
                var part = parts.GetValue((int)lifts[0] + n)!; T Of<T>(string name) => (T)Headless.Field(part.GetType(), name)!.GetValue(part)!; var at = Of<Vector3>("Offset") + Vector3.Transform(new Vector3(0, 0, -n * lifts[2]) * Of<Vector3>("Scale"), Of<Quaternion>("Turn")); if(!float.IsFinite(at.Z)) { Check(false, "a strand that's nowhere"); return; }
                if(was[n] != 0) step = MathF.Max(step, MathF.Abs(at.Z - was[n])); was[n] = at.Z; if(new Vector2(at.X, at.Y).Length() < .045f) { hung++; lowest = MathF.Min(lowest, at.Z); }
            }
        }
        if(looks) Console.WriteLine($"     noodles: lowest {lowest * 1000:0} mm, the bottom's at {bottom * 1000:0}; at most {step * 1000:0} mm a frame; {(1 - (float)cup.P.Fill) * 100:0} % eaten in 14 s; {hung} looks");
        Check(hung > 60, "nothing lifted out", hung); Check(lowest > bottom - .003f, "through the bottom", lowest); Check((float)cup.P.Fill is < .95f and > .75f, "eaten too fast, or not at all", (float)cup.P.Fill); Gone(cup); Frames(5); foreach(var left in Mine("cutlery")) Gone(left); Frames(5);
    }
    private static dynamic? Held(string type) { foreach(var one in ((IDictionary)h.Get("props.items")!).Values) { var item = Open.Of(one!); if((string)item.P.Type == type) return item; } return null; }

    /// <summary>Whatever comes over the wire: nothing falls over, nobody's anywhere they shouldn't be.</summary>
    private static void Garbled() { _ = Party;
        var ride = Up("rp_bike", Stood + new Vector3(2, 0, 2)); var tub = Up("rp_hottub", Stood + new Vector3(-3, 0, 3)); Frames(3); string bike = ride.Key;
        foreach(var name in new[] { "ride", "seat", "sitp", "tray", "gr", "lap", "cuff" }) foreach(var value in new[] { "null", "true", "7", "-1", "1e30", "\"\"", "\"x\"", "[]", "{}", "[[]]", "[null,null,null,null,null]", $"[\"{bike}\",1e30,1e30,1e30,1e30]", $"[\"{bike}\",-5,-5,-5,-5]", "[\"" + new string('a', 60) + "\",0,0,0,0]", $"[[1,\"{bike}\",99,1e39]]" }) { try { Tells($",\"{name}\":{value}"); Frames(1); } catch(Exception ex) { Check(false, name + " " + value, Short(ex)); } }
        Check(Finite(), "a body that's nowhere"); Quiet(); Check(Till(4, () => !(bool)Party.Rides.Any && !(bool)Party.Seats.Any && !(bool)Party.Trays.Any && !(bool)Party.Laptops.Any && !(bool)Party.Cuffs.Any), "something's still on"); Gone(ride); Gone(tub); Frames(5);
        // (turned off in the middle of it)
        var chair = Up("rp_hottub", Stood + new Vector3(0, 0, 2)); Party.Seats.Click(chair); Till(9, () => ((string)Party.Seats.Mine).Length > 0); Frames(30); h.Call("games.Off"); Check(!(bool)Party.On, "turned off: nobody's at anything"); Frames(5); Gone(chair); stands = Stood; Frames(5);
    }

    /// <summary>Everything to drink out of, in either hand, held each way it can be: it's there, in that hand, with a shape for the hand, gone on from the one way to the other.</summary>
    private static void HeldByTheTop() {
        _ = Party; stands = Stood; var held = Open.Of(h.Get("propHands")!); var of = Headless.Dll.GetType("SlappyProps.TopHold", true)!.GetMethod("Of", Headless.Any)!; var doings = Open.Of(h.Get("propDoings")!); var seen = 0; var worst = 0f;
        foreach(string type in ((IDictionary)((Open)Open.Of(h.Get("propPack")!).Rigs).It!).Keys) {
            var rig = ((IDictionary)((Open)Open.Of(h.Get("propPack")!).Rigs).It!)[type]!; if((string)Open.Of(rig).Kind != "drink" || of.Invoke(null, [type, rig]) is null) continue; seen++;
            foreach(var side in seen % 2 == 0 ? new[] { 0 } : new[] { 1 }) {
                var one = props.Equip(me, side, type, 1f); if(one is null) { Check(false, type + ": not to be had"); continue; } Frames(18);
                foreach(var pose in new[] { 0, 1, 2, 0 }) {
                    doings.RpPoseSet(((Open)one.P).It, pose); Frames(12); var at = held.RpAtHand(((Open)one).It); var hand = Drawn(side == 0 ? "j_te_l" : "j_te_r"); var off = Vector3.Distance((Vector3)one.At, hand); worst = MathF.Max(worst, off);
                    Check((bool)at && (bool)one.Shown && off < .3f && float.IsFinite(off), $"{type}, {(side == 0 ? "left" : "right")} hand, way {pose}: not there", (at, one.Shown, one.There, off, one.P.Grasp));
                }
                // (drunk from as it's held by its top: there all the way up and back)
                if(seen is 2 or 9) { doings.RpPoseSet(((Open)one.P).It, 1); Frames(24); doings.RpUseIt(one, Enum.Parse(Headless.Dll.GetType("SlappyProps.Use", true)!, "Sip"), side); var gone = 0; for(var i = 0; i < 200; i++) { Frame(); if(!(bool)held.RpAtHand(((Open)one).It)) gone++; } Check(gone == 0, type + ": gone while it's drunk from", gone); }
                Gone(one); Frames(3);
            }
        }
        Check(seen > 10, "nothing tried", seen); if(looks) Console.WriteLine($"     {seen} kinds, the furthest {worst * 100:0} cm from its hand");
    }
}
