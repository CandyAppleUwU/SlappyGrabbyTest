using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;

namespace GrabbySlappy.Tests;

// A phone at the ear, one looked at: the arm stays as it is while they breathe and nod.
internal static unsafe partial class Program {
    /// <summary>All that hangs on a bone turned about it, all of the body along a little: as somebody does who stands and talks.</summary>
    private static void Nods() {
        var t = (float)(Now % 1000); int neck = -1; for(var i = 0; i < myPose->Skeleton->Bones.Length; i++) if(myPose->Skeleton->Bones[i].Name.String == "j_kubi") neck = i; if(neck < 0) return;
        var by = Quaternion.CreateFromYawPitchRoll(.10f * MathF.Sin(t * .9f), .07f * MathF.Sin(t * 2.3f), .06f * MathF.Sin(t * .6f)); var at = myPose->ModelPose[neck].Translation; var pin = new Vector3(at.X, at.Y, at.Z); var under = new bool[myPose->ModelPose.Length];
        for(var i = 0; i < under.Length; i++) {
            under[i] = i == neck || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; var b = myPose->ModelPose.Data + i; var p = new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z);
            if(under[i]) { p = pin + Vector3.Transform(p - pin, by); var r = Quaternion.Normalize(by * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (r.X, r.Y, r.Z, r.W); }
            if(i > 0) p += new Vector3(.006f * MathF.Sin(t * .8f), .003f * MathF.Sin(t * 1.7f), .004f * MathF.Sin(t * .5f)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z);
        }
    }

    private static void Calls() {
        _ = Party; stands = Stood; sways = Nods; var use = Headless.Dll.GetType("SlappyProps.Use")!; var doings = Open.Of(h.Get("propDoings")!); var n = 0;
        foreach(var type in new[] { "rp_flipphone", "rp_phone" }) foreach(var side in new[] { 1, 0 }) foreach(var what in new[] { "Call", "Scroll" }) {
            dynamic? got = null; for(var i = 0; i < 400 && (got = props.Equip(me, side, type, 1f)) is null; i++) Frame(); if(got is null) { Check(false, type + " is not there"); return; } dynamic item = got!; scene = props.Scene; item.Key = $"ABCDEF03{n++:00}"; item.Shown = true; Frames(60); var e = side == 0 ? "_l" : "_r"; doings.RpUseIt(item, Enum.Parse(use, what), side); Frames(100); Check((bool)item.P.Busy, $"{type} {what}", scene.Reason);
            Vector3 lo = new(9e3f), hi = new(-9e3f), had = At("j_ude_b" + e), by = default; var jump = 0f; var log = new StringBuilder();
            for(var i = 0; i < 420; i++) { Frame(); var at = At("j_ude_b" + e); var moved = at - had; if(i > 1) jump = MathF.Max(jump, (moved - by).Length()); (had, by) = (at, moved); lo = Vector3.Min(lo, at); hi = Vector3.Max(hi, at); if(i % 30 == 0) log.Append(CultureInfo.InvariantCulture, $" {at.Y - Stood.Y:0.00}"); }
            if(looks) Console.WriteLine($"     {type} {what} {e}: the elbow goes {(hi - lo).Length() * 100:0.0} cm about, jerks {jump * 1000:0.0} mm;{log}");
            Check((hi - lo).Length() < .06f, $"{type} {what} {e}: the elbow swings about", $"{(hi - lo).Length() * 100:0.0} cm"); Check(jump < .006f, $"{type} {what} {e}: it jerks", $"{jump * 1000:0.0} mm"); Gone(item); Frames(50);
        }
        sways = null; Frames(5);
    }

    /// <summary>The phone that folds: shut, its cover lies on the keys, just off them and not through them; open, it's as it was made; shut again after.</summary>
    private static void FlipShut() {
        _ = Party; stands = Stood; var use = Headless.Dll.GetType("SlappyProps.Use")!; var doings = Open.Of(h.Get("propDoings")!); dynamic? got = null; for(var i = 0; i < 400 && (got = props.Equip(me, 1, "rp_flipphone", 1f)) is null; i++) Frame();
        if(got is null) { Check(false, "rp_flipphone is not there"); return; } dynamic item = got!; scene = props.Scene; item.Key = "ABCDEF0500"; item.Shown = true; Frames(60);
        // (on the cover's own face, near its far end and near the hinge, as they're made; the tops of the keys are at y -.00665)
        Vector3[] made = [new(0, -.0288f, .0760f), new(0, -.0087f, .0142f)]; Vector3 Lid(int i) => (Vector3)item.P.Parts[2].Offset + Vector3.Transform(made[i], (Quaternion)item.P.Parts[2].Turn);
        void Shut(string when) { for(var i = 0; i < 2; i++) { var at = Lid(i); if(looks) Console.WriteLine($"     {when}: {at * 1000:0.0} mm"); Check(at.Y is < -.0068f and > -.0100f, $"{when}: the cover isn't on the keys", at); Check(at.Z is < -.008f and > -.090f, $"{when}: the cover isn't over its lower half", at); } }
        if(looks) foreach(var b in new[] { "j_oya_a_r", "j_oya_b_r", "j_hito_b_r", "j_naka_b_r", "j_kusu_b_r", "j_ko_b_r" }) Console.WriteLine($"     {b}: {((Vector3)item.P.Rig.Anchor + Vector3.Transform(At(b) - (Vector3)item.P.Grip.At, Quaternion.Inverse((Quaternion)item.P.Grip.Turn)) / (float)item.P.Size) * 1000:0} mm");
        Shut("shut"); doings.RpUseIt(item, Enum.Parse(use, "Scroll"), 1); Frames(110); for(var i = 0; i < 2; i++) Check(Vector3.Distance(Lid(i), made[i]) < .0002f, "open, it isn't as it was made", Lid(i));
        doings.RpStopIt(item); for(var i = 0; i < 300 && (bool)item.P.Busy; i++) Frame(); Check(!(bool)item.P.Busy, "it's never put down"); Frames(30); Shut("shut again"); Gone(item); Frames(40);
    }

    /// <summary>A line typed, the page flicked on: by the hand that has the phone, its thumb over the glass on its own side; the other hand stays out of it. (How near it gets, on hands as they're drawn: tests/Grips)</summary>
    private static void Thumbs() {
        _ = Party; stands = Stood; var use = Headless.Dll.GetType("SlappyProps.Use")!; var doings = Open.Of(h.Get("propDoings")!); var n = 0;
        foreach(var type in new[] { "rp_flipphone", "rp_phone" }) foreach(var side in new[] { 1, 0 }) {
            dynamic? got = null; for(var i = 0; i < 400 && (got = props.Equip(me, side, type, 1f)) is null; i++) Frame(); if(got is null) { Check(false, type + " is not there"); return; } dynamic item = got!; scene = props.Scene; item.Key = $"ABCDEF04{n++:00}"; item.Shown = true; Frames(60); var e = side == 1 ? "_r" : "_l"; var o = side == 1 ? "_l" : "_r"; var free = At("j_te" + o);
            Vector3 Own(Vector3 w) => (Vector3)item.P.Rig.Anchor + Vector3.Transform(w - (Vector3)item.P.Grip.At, Quaternion.Inverse((Quaternion)item.P.Grip.Turn)) / (float)item.P.Size;
            doings.RpUseIt(item, Enum.Parse(use, "Scroll"), 1); Frames(110); float jerk = 0, over = 9, sides = 0; var taps = 0; var had = Own(At("j_oya_b" + e)); var by = Vector3.Zero; var down = false; Vector3 lo = new(9), hi = new(-9);
            for(var i = 0; i < 60 * 6; i++) {
                Frame(); var to = (Vector3)item.P.Works.ThumbAt; var on = to.Y > -.0085f; if(on && !down) taps++; down = on; var knee = Own(At("j_oya_b" + e)); if(MathF.Abs(knee.X) < (float)item.P.Rig.Box[3] - .002f) over = MathF.Min(over, -knee.Y); lo = Vector3.Min(lo, knee); hi = Vector3.Max(hi, knee); sides += MathF.Sign(Own(At("j_oya_a" + e)).X * (side == 1 ? 1 : -1)); var moved = knee - had; if(i > 0) jerk = MathF.Max(jerk, (moved - by).Length()); (had, by) = (knee, moved);
            }
            if(looks) { Vector3 R(string b) => Own(At(b + e)) * 1000; Console.WriteLine($"     {type} {e}: in the phone's own mm (y under 0: before the glass) thumb {R("j_oya_a"):0} {R("j_oya_b"):0} palm {R("j_te"):0} index {R("j_hito_a"):0} little {R("j_ko_a"):0} tipped {(float)item.P.Works.Tipped:0.00}"); }
            if(looks) Console.WriteLine($"     {type} {e}: {taps} times down, its joint {(over < 9 ? $"{over * 1000:0.0} mm over the glass at the lowest" : "beside it")}, about {(hi - lo) * 1000:0.0} mm, jerks {jerk * 1000:0.0} mm, on its own side {sides / 3.6f:0} %");
            Check(taps > 1, $"{type} {e}: hardly anything typed", taps); Check(sides > 300, $"{type} {e}: it types on the far side", sides); Check((hi - lo).Length() > .003f, $"{type} {e}: the thumb stays where it is", hi - lo); Check(jerk < .005f, $"{type} {e}: it jerks", jerk); Check(Vector3.Distance(At("j_te" + o), free) < .12f, $"{type} {e}: the other hand comes too");
            // (moved by its handle meanwhile: there, and told of; where it's only held stays as it is)
            string name = (string)Headless.Kind("PhoneInUse")!.GetMethod("NameOf", Headless.Any)!.Invoke(null, [((Open)item.P).It, ((Open)(object)scene).It])!; Check(name == type + ".use", $"{type}: moved as one that's only held", name); var stood = (Vector3)item.P.Grip.At; var turned = (Quaternion)item.P.Grip.Turn;
            if(h.Settings.GetType().GetField("RpEdits")!.GetValue(h.Settings) is not Dictionary<string, float[]> kept) h.Setting("RpEdits", kept = []); var over_ = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .3f); kept[$"{name}:{side}"] = [0, .20f, 0, over_.X, over_.Y, over_.Z, over_.W, 0, 0, 0]; Frames(60);
            var went = (Vector3)item.P.Grip.At - stood; var round = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(turned, (Quaternion)item.P.Grip.Turn)))); if(looks) Console.WriteLine($"     {type} {e}: moved by {went * 100:0.0} cm, {round * 57.3f:0} deg"); Check(went.Y is > .06f and < .16f, $"{type} {e}: it can't be moved while it's used", went); Check(round is > .2f and < .45f, $"{type} {e}: it can't be turned while it's used", round * 57.3f);
            kept.Clear(); Gone(item); Frames(40);
        }
    }

    /// <summary>When an emote's over for somebody who's sat: a wave as it would begin again, a dance once they've stopped it.</summary>
    private static void Emoted() {
        dynamic Run(bool goes) => Open.Of(Headless.New("EmoteRun", [("does", Headless.New("EmoteLoop", [("Plays", (ushort)706), ("GoesOn", goes)])), ("since", 0d)]));
        var wave = Run(false); var over = -1d; for(var t = 0d; t < 6 && over < 0; t += 1 / 60d) { var at = t < .1 ? 50 : t < 2.5 ? t * 30 : (t - 2.5) * 30; if(!(bool)wave.GoesOn(t, (float)at, false)) over = t; } Check(Math.Abs(over - 2.5) < .05, "a wave is over when it's over", over);
        var still = Run(false); over = -1; for(var t = 0d; t < 6 && over < 0; t += 1 / 60d) if(!(bool)still.GoesOn(t, (float)(Math.Min(t, 2.5) * 30), false)) over = t; Check(over is > 2.5 and < 2.9, "...one that stands still at its end too", over);
        var dumb = Run(false); over = -1; for(var t = 0d; t < 9 && over < 0; t += 1 / 60d) if(!(bool)dumb.GoesOn(t, 0f, false)) over = t; Check(over is > 4 and < 8, "...one that says nothing of itself after a while", over);
        var dance = Run(true); over = -1; for(var t = 0d; t < 30 && over < 0; t += 1 / 60d) if(!(bool)dance.GoesOn(t, (float)(t * 30 % 100), t is > .5 and < 20)) over = t; Check(Math.Abs(over - 20) < .05, "a dance goes on till it's stopped", over);
        var not = Run(true); over = -1; for(var t = 0d; t < 30 && over < 0; t += 1 / 60d) if(!(bool)not.GoesOn(t, 0f, false)) over = t; Check(over is > 2.5 and < 3.5, "one the game never took up doesn't go on for ever", over);
    }
}
