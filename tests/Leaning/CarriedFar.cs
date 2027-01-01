using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;

namespace GrabbySlappy.Tests;

// Two others, one carried by the other, looked at from further and further off.
internal static unsafe partial class Program {
    /// <summary>Carried for as long as either of them is on the screen, however far off: nobody drops out of the arms, or back into them, as you come nearer.</summary>
    private static void CarriedFar() {
        NoGame();
        const float Focal = 1700;
        bits ??= System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        Vector3 eye = default, way = default;
        var camera = (Camera*)NativeMemory.AllocZeroed((nuint)sizeof(Camera));
        var active = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Headless.Kind("CarryPoser+ActiveCarry")!))!;

        // (somebody else looks at the two of them from there)
        Two Looked(Vector3 from, Vector3 look, float apart) {
            (eye, way) = (Here + from, Vector3.Normalize(look));
            var two = new Two(1, 1, apart);
            Headless.Around(Headless.Someone("Selfa Probe", 4, eye + new Vector3(0, -1.5f, 0)), Me, Pal);
            var manager = (CameraManager*)NativeMemory.AllocZeroed(0x1000);
            var place = (nint*)NativeMemory.AllocZeroed((nuint)sizeof(nint)); *place = (nint)manager;
            manager->Cameras[0] = camera; ((FFXIVClientStructs.FFXIV.Client.Graphics.Scene.Object*)camera)->Position = eye;
            Headless.Asked(typeof(CameraManager), "Instance", (nint)place);
            h["viewSize"] = new Vector2(2560, 1440);
            Headless.Answer("IGameGui.WorldToScreen", with => {
                var v = (Vector3)with[0]! - eye; var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(right, way); var deep = Vector3.Dot(v, way); var on = deep < .05f ? default : new Vector2(1280 + Vector3.Dot(v, right) / deep * Focal, 720 - Vector3.Dot(v, up) / deep * Focal);
                for(var i = 1; i < with.Length; i++) with[i] = i == 1 ? on : deep >= .05f && on.X is > 0 and < 2560 && on.Y is > 0 and < 1440;
                return deep >= .05f;
            });
            return two;
        }

        bool Seen(Vector3 from, Vector3 look, float apart = .5f) {
            var two = Looked(from, look, apart);
            var one = Headless.New("CarryOne", ("Target", Pal.Address), ("Kind", 0), ("On", true));
            double now = 0; var carried = false;
            two.Go(40, t => {
                now += 1 / 60d; t.Theirs.Go(Here + new Vector3(0, 0, apart), 180);
                var hips = Position(new Span<FFXIVClientStructs.Havok.Common.Base.Math.QsTransform.hkQsTransformf>(t.Theirs.Pose->ModelPose.Data, 2)[1]);
                active.Clear(); active.Add(Activator.CreateInstance(active.GetType().GetGenericArguments()[0], Me.Address, Pal.Address, 0, Headless.Field(one.GetType(), "Fit")!.GetValue(one)));
                h.Call("carrying.UpdateCarryPoses", Me.Address, now, 1 / 60f, active);
                h.Call("carryFrame.Apply");
                carried = Position(new Span<FFXIVClientStructs.Havok.Common.Base.Math.QsTransform.hkQsTransformf>(t.Theirs.Pose->ModelPose.Data, 2)[1]) != hips;
            });
            return carried;
        }

        foreach(var far in new[] { 5f, 15, 17, 25, 39, 60, 95 }) Check($"looked at from {far:0} m: carried", Seen(new(0, 1.5f, -far), Vector3.UnitZ), "the carried one stands");
        Check("behind the camera: not posed", !Seen(new(0, 1.5f, -25), -Vector3.UnitZ), "posed");
        Check("well off to the side: not posed", !Seen(new(0, 1.5f, -25), new(1, 0, .3f)), "posed");
        Check("only one of them on the screen: carried", Seen(new(-25, 1.5f, 0), new(1, 0, -.839f), 3), "the carried one stands");

        // (and a kiss of theirs, said and agreed to)
        bool Kissed(Vector3 from, Vector3 look, float apart = .5f) {
            Looked(from, look, apart);
            string Ident(nint who) => (string)h.Get("pairs")!.GetType().GetMethod("IdentOf", Headless.Any)!.Invoke(h.Get("pairs"), [who])!;
            var (a, b) = (Headless.New("RemotePlayer", ("Uid", "TESTAPAL22"), ("Owner", Me.Address)), Headless.New("RemotePlayer", ("Uid", "TESTATWO33"), ("Owner", Pal.Address)));
            var remotes = (IDictionary)h.Get("remotes")!;
            (remotes["TESTAPAL22"], remotes["TESTATWO33"]) = (a, b);
            ((IDictionary)h.Get("byIdent")!)[Ident(Pal.Address)] = Pal.Address;
            h.Setting("Enabled", true);
            h.Call("kissControls.ReceiveKiss", a, System.Text.Json.JsonSerializer.SerializeToElement(new { ks = new object[] { Ident(Pal.Address), -2, 0, 0, 1 } }));
            h.Call("kissControls.ReceiveKiss", b, System.Text.Json.JsonSerializer.SerializeToElement(new { kyk = new[] { Ident(Me.Address) } }));
            h["renderFrame"] = (int)h.Get("renderFrame")! + 1;
            h.Call("kissControls.UpdateKiss", Array.CreateInstance(Headless.Kind("ActorOne")!, 0));
            return (int)h.Call("scene.Kisses.get_Count")! == 1;
        }
        foreach(var far in new[] { 5f, 15, 17, 25, 39, 60, 95 }) Check($"looked at from {far:0} m: their kiss is seen", Kissed(new(0, 1.5f, -far), Vector3.UnitZ), "it isn't");
        Check("behind the camera: it isn't posed", !Kissed(new(0, 1.5f, -25), -Vector3.UnitZ), "it is");
        Check("only one of them on the screen: it's seen", Kissed(new(-25, 1.5f, 0), new(1, 0, -.839f), 3), "it isn't");
        NoGame();
    }
}
