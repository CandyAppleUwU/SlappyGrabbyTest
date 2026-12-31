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
}
