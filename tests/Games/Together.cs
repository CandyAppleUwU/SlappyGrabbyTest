using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy.Tests;

internal static partial class Program {
    /// <summary>The windows of what two do together - a carry, either end of it, hands held, a leash: drawn with all there is in them, folded up, and gone when it's over.</summary>
    private static void GameGuiAt(Vector3 at, out Vector2 on) { var d = at - Stood; on = new(800 + d.X * 80, 700 - d.Z * 60 - d.Y * 80); }
    private static unsafe void Together() {
        var hears = (Action<string>)(json => { var d = JsonDocument.Parse(json).RootElement; h.Call("carrying.ReceiveCarry", remote, d); h.Call("carryFrame.swap.Receive", remote, d); });
        string mineIs = Headless.MyIdent(), theirsIs = Open.Of(h.Get("pairs")!).IdentOf(pal);
        ((IDictionary)h.Get("byIdent")!)[theirsIs] = pal;
        var window = Open.Of(h.Get("carrying.carryWindow")!);
        void Ui(int many, Action? more = null) { for(var i = 0; i < many; i++) { ImGui.GetIO().DeltaTime = 1 / 60f; ImGui.NewFrame(); try { h.Call("carryFrame.swap.Step"); h.Call("carrying.UpdateCarry"); h.Call("carryFrame.Step"); more?.Invoke(); } finally { ImGui.EndFrame(); } } }
        // ---- you carry them
        h.Setting("CarryLimbs", new Dictionary<string, float[]> { ["0:4"] = [0, .1f, 0, 0, 0, 0, 1, 0, 0, 0, 0], ["0:0"] = [0, .1f, 0, 0, 0, 0, 1, 0, 0, 0, 0] });
        h.Call("carrying.CarryStart", pal, theirsIs, 0); hears($$"""{"cyk":["{{mineIs}}"]}"""); Ui(40);
        Check((bool)h.Call("carrying.get_CarryingNow")!, "picked up, and they aren't carried");
        Folding("the carry window, carrying", window);
        // (the mouse on your own left hand: taken hold of, dragged, let go)
        h.Setting("CarryLimbs", null); h.Setting("UseHands", true); window.IsOpen = false; var io = ImGui.GetIO();
        void Posed() {
            (h["renderFrame"], h["lastDt"]) = (++frame, 1 / 60f); Body.Pose = palPose; Body.Stand(); Body.Pose = myPose; Body.Stand();
            ((IDictionary)h.Get("handsPosedNow")!).Clear(); h.Call("mouseOwner.ResetHover"); h["inBoneUpdate"] = true; h.Call("carryFrame.Apply"); h["inBoneUpdate"] = false;
            Ui(1, () => { h.Call("armsAhead.PreparePlacedArms"); h.Call("carryFrame.DrawHandles"); });
        }
        for(var i = 0; i < 5; i++) Posed();
        object? limb = h.Call("carryFrame.limbs.Of", me, true, 0); Check(limb != null, "your hand isn't there to take hold of"); if(limb == null) return;
        Vector2 Hand() { var on = (Vector3)limb.GetType().GetProperty("At", Headless.Any)!.GetValue(limb)! + Stood; GameGuiAt(on, out var at); return at; }
        io.MousePos = Hand(); for(var i = 0; i < 8; i++) Posed();
        Check((bool)h.Call("mouseOwner.get_BlocksGrab")!, "the mouse on your hand, and a click is the game's");
        var was = Hand(); io.AddMouseButtonEvent(0, true); Posed(); Posed(); for(var i = 0; i < 10; i++) { io.MousePos += new Vector2(0, -2); Posed(); } for(var i = 0; i < 20; i++) Posed(); var now = Hand(); io.AddMouseButtonEvent(0, false); Posed(); Posed();
        Check(Vector2.Distance(now - was, new(0, -20)) < 4, "dragged 20 up, the hand isn't there", $"{now - was}"); Check(h.Settings.GetType().GetField("CarryLimbs")!.GetValue(h.Settings) is IDictionary { Count: 1 }, "dragged, and nothing's kept"); io.MousePos = new(-9000); h.Setting("CarryLimbs", null);
        window.IsOpen = true; h.Call("carrying.CarryStop", ""); Ui(3); Check(!(bool)window.IsOpen, "nobody carried, and the window stays");
        // ---- they carry you
        hears($$"""{"cys":[["{{mineIs}}",0,0]]}"""); h.Call("AgreeToCarry", "TESTAPAL22"); Ui(40);
        Check((nint)h.Get("carrying.carriedByOwner")! == pal, "carried, and it isn't so"); Check((bool)window.IsOpen, "carried, and no window");
        Folding("the carry window, carried", window);
        hears("{}"); Ui(3); h.Setting("CarryLimbs", null);
        // ---- hands held
        var hold = Headless.New("HandHold", ("Side", 0), ("Actor", pal), ("Zone", (int)Headless.Kind("ZoneDef")!.GetMethod("HandZone", Headless.Any)!.Invoke(null, [1])!), ("Weight", 1f));
        ((Array)h.Get(Headless.OwnHands)!).SetValue(hold, 0); Ui(2, () => h.Call("holdHandsWindow.Tick"));
        var hands = Open.Of(h.Get("holdHandsWindow")!); Check((bool)hands.IsOpen, "a hand held, and no window"); Folding("the hand holding window", hands);
        Array.Clear((Array)h.Get(Headless.OwnHands)!); Ui(2, () => h.Call("holdHandsWindow.Tick")); Check(!(bool)hands.IsOpen, "no hand held, and the window stays");
        // ---- a leash
        h.Put("leashes.leashLines", Headless.New("LeashLine", ("Actor", pal), ("Side", 1), ("Slot", 0))); h.Setting("LeashHands", new Dictionary<string, float[]> { ["r"] = [0, .1f, 0, 0, 0, 0, 1, 0, 0, 0, 0] });
        Folding("the leash window", Open.Of(h.Get("leashCommands.leashWindow")!)); ((IList)h.Get("leashes.leashLines")!).Clear(); h.Setting("LeashHands", null);
    }
}
