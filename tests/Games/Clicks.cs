using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using GameControl = FFXIVClientStructs.FFXIV.Client.Game.Control.Control;

namespace GrabbySlappy.Tests;

internal static partial class Program {
    /// <summary>Somebody in a pool, the mouse on them: the click's for them, by the game's own way if it found them there. Beside them it's the pool's, and with Shift all the same;
    /// a glass that's nearer than they are is what's meant, one behind them isn't.</summary>
    private static unsafe void PeopleComeFirst() {
        // (a camera that sees as the game's does: its matrix, and where that has each place on the screen)
        var eye = Stood + new Vector3(0, 2.2f, -3.5f); var size = new Vector2(1600, 900); var io = ImGui.GetIO(); io.DisplaySize = size;
        var control = (GameControl*)System.Runtime.InteropServices.NativeMemory.AllocZeroed((nuint)sizeof(GameControl)); Headless.Asked(typeof(GameControl), "Instance", (nint)control);
        Matrix4x4 seen = Matrix4x4.CreateLookAt(eye, There + new Vector3(0, .9f, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.78f, size.X / size.Y, .1f, 200); control->ViewProjectionMatrix = seen;
        Vector2 On(Vector3 at) { var p = Vector4.Transform(new Vector4(at, 1), seen); return new Vector2(p.X / p.W * .5f + .5f, .5f - p.Y / p.W * .5f) * size; }
        Headless.Answer("IGameGui.WorldToScreen", with => { for(var i = 1; i < with.Length; i++) with[i] = i == 1 ? On((Vector3)with[0]!) : true; return true; });
        object? over = null; Headless.Answer("ITargetManager.MouseOverTarget", _ => over); Headless.Answer("IGameObject.IsTargetable", _ => true);
        // (they stand in it, you beside it)
        dynamic pool = null!; foreach(var by in new Vector3[] { new(2.2f, 0, 0), new(1, 0, 0), new(1, 0, 1.4f), new(1.2f, 0, -1.4f) }) { pool = Up("rp_pool_oval", There + by); Frames(20); if(Party.Pools.At(There, 0f) != null && Party.Pools.At(Stood, .1f) == null) break; Gone(pool); Frames(5); pool = null!; }
        Check(pool != null, "nowhere to put the pool"); if(pool == null) return; var owner = h.Get("mouseOwner")!; var chest = There + new Vector3(0, 1.05f, 0); var water = (Vector3)pool.P.Grip.At + new Vector3(.6f, .9f, .3f);
        // (its model there: drawn by nobody here)
        var loose = (System.Collections.IDictionary)Headless.Field(h.Get("looseModels")!.GetType(), "loose")!.GetValue(h.Get("looseModels")!)!; nint made = 0x1000; var shown = (nint)System.Runtime.InteropServices.NativeMemory.AllocZeroed(0x2000); ((FFXIVClientStructs.FFXIV.Client.Graphics.Scene.DrawObject*)shown)->IsVisible = true;
        bool Ours(dynamic on, Vector2 mouse, bool shift = false) {
            var key = Activator.CreateInstance(typeof(ValueTuple<nint, nint>), (nint)on.P.Owner, (nint)on.Slot)!; var had = loose[key]; loose[key] = Headless.New("LooseModels+Loose", ("Look", (string)on.P.Type), ("Now", Headless.New("LooseModels+LooseModel", ("Model", made), ("Look", (string)on.P.Type))), ("Before", null));
            owner.GetType().GetMethod("ResetHover", Headless.Any)!.Invoke(owner, null); io.MousePos = mouse; io.KeyShift = shift; ImGui.NewFrame(); try { h.Call("propHandles.RpPlacedHover"); } finally { ImGui.EndFrame(); io.KeyShift = false; if(had == null) loose.Remove(key); else loose[key] = had; }
            return (bool)owner.GetType().GetProperty("KeepsClicks", Headless.Any)!.GetValue(owner)!;
        }
        Check(Ours(pool, On(water)), "the pool can't be clicked beside them"); Check(!Ours(pool, On(chest)), "a click on somebody in a pool is the pool's"); Check(Ours(pool, On(chest), true), "with Shift it isn't the pool's");
        over = theirs; Check(!Ours(pool, On(water)), "the game has the mouse on somebody, and the click's the pool's"); over = null;
        // a key for props: nothing's theirs till it's held, then they are, whoever's in the way. (Dalamud's keys, made up)
        var holds = false; Headless.Answer("IKeyState.IsVirtualKeyValid", _ => true); Headless.Answer("IKeyState.Item", _ => holds); h.Setting("PropKey", 0x46);
        Check(!Ours(pool, On(water)), "a key's set for props, isn't held, and the pool takes the click"); holds = true; Check(Ours(pool, On(water)), "...held, and it can't be clicked"); Check(Ours(pool, On(chest)), "...held on somebody in it, and it can't be clicked"); holds = false; h.Setting("PropKey", 0);
        Check(Ours(pool, On(water)), "no key set again, and it can't be clicked");
        // the camera in its water: under water, if there's a pool to be seen - not by its place alone, with its model not here yet
        var view = Party.View.It; var look = view.GetType().GetMethod("Look", Headless.Any)!; bool Wet(bool model) { var key = Activator.CreateInstance(typeof(ValueTuple<nint, nint>), (nint)pool.P.Owner, (nint)pool.Slot)!; loose.Remove(key); if(model) loose[key] = Headless.New("LooseModels+Loose", ("Look", (string)pool.P.Type), ("Now", Headless.New("LooseModels+LooseModel", ("Model", shown), ("Look", (string)pool.P.Type))), ("Before", null)); object?[] with = [(Vector3)pool.P.Grip.At + new Vector3(0, .5f, 0), .016f, null]; var is_ = (bool)look.Invoke(view, with)!; loose.Remove(key); return is_; }
        Check(!Wet(false), "under water in a pool that isn't there to be seen"); Check(Wet(true), "the camera in a pool, and not under water");   // (in this order: coming out of it leaves drops on the glass)
        // a glass on the ground: before them it's what's meant, behind them they are
        var way = Vector3.Normalize(chest - eye); Gone(pool); Frames(5); var near = Up("rp_mug", chest - way * .9f); Frames(20); Check(Ours(near, On((Vector3)near.P.Grip.At)), "a mug before somebody can't be clicked"); Gone(near); Frames(5);
        var far = Up("rp_mug", chest + way * .9f); Frames(20); Check(!Ours(far, On((Vector3)far.P.Grip.At)), "a click on somebody is the mug's behind them"); Gone(far); Frames(5);
        // clicked where the game doesn't find them: your target all the same - not for a press that began elsewhere, nor for one that's dragged
        var held = false; var picks = 0; object? target = null; Headless.Answer("ITargetManager.Target", with => { if(with.Length == 0) return null; target = with[0]; picks++; return null; });
        var people = Headless.New("PeopleFirst"); Headless.Set(people, "<holds>P", (Func<bool>)(() => held)); var at = 100; void Mouse(bool down, float x = 500) { held = down; people.GetType().GetMethod("Clicks", Headless.Any)!.Invoke(people, [pal, new Vector2(x, 300), ++at]); }
        Mouse(false); Mouse(true); Mouse(true); Mouse(false); Check(picks == 1 && ReferenceEquals(target, theirs), "clicked, and not your target", picks);
        at += 50; Mouse(true); Mouse(false); Check(picks == 1, "a press from elsewhere makes them your target", picks); Mouse(true); Mouse(true, 540); Mouse(false, 560); Check(picks == 1, "the camera turned by the mouse makes them your target", picks);
        over = theirs; Mouse(true); Mouse(false); Check(picks == 1, "clicked twice: by the game and by us", picks); over = null; io.MousePos = new(-9000); Frames(3);
    }

    /// <summary>The mouse over a prop: a click is ours and gets there, the wheel stays the game's. With Dalamud in between as it is (Win32InputHandler, looked at in its code on
    /// 2026-12-30): it tells ImGui of a press only while ImGui has the mouse, of a release only if it told of the press, and takes every button for up, each frame, while it hasn't.</summary>
    private static class Clicks {
        private const uint LeftDown = 0x201, LeftUp = 0x202, RightDown = 0x204, RightUp = 0x205, Wheel = 0x20A;
        private static object mouse = null!;
        private static bool over, keeps;
        private static int told;                                             // (Dalamud's: which presses it told ImGui of)
        private static readonly bool[] finger = new bool[2];                // (what the mouse itself says: down)
        private static readonly List<uint> game = new();
        private static readonly int[] clicked = new int[2], down = new int[2], up = new int[2];
        private static float wheel;

        private static object? Call(string what, params object?[] with) => mouse.GetType().GetMethod(what, Headless.Any)!.Invoke(mouse, with);

        private static void Message(uint what) {
            var io = ImGui.GetIO();
            var button = what is LeftDown or LeftUp ? 0 : 1;
            if(what != Wheel) finger[button] = what is LeftDown or RightDown;
            if(io.WantCaptureMouse) {
                if(what is LeftDown or RightDown) { told |= 1 << button; io.AddMouseButtonEvent(button, true); return; }
                if(what is LeftUp or RightUp && (told & 1 << button) != 0) { told &= ~(1 << button); io.AddMouseButtonEvent(button, false); return; }
                if(what == Wheel) { io.AddMouseWheelEvent(0, 1); return; }
            }
            if(!(bool)Call("Keeps", what, what == Wheel ? (nint)(120 << 16) : 0)!) game.Add(what);
        }

        private static void Frame(params uint[] messages) {
            foreach(var message in messages) Message(message);
            Call("ClicksForUs", keeps);
            Call("HandOver");
            var io = ImGui.GetIO();
            if(!io.WantCaptureMouse) for(var i = 0; i < 5; i++) io.MouseDown[i] = false;
            ImGui.NewFrame();
            keeps = false;
            // (as PropHandles has it)
            if(over) { if(!ImGui.IsAnyMouseDown()) keeps = true; else ImGui.SetNextFrameWantCaptureMouse(true); }
            for(var i = 0; i < 2; i++) {
                if(ImGui.IsMouseClicked((ImGuiMouseButton)i)) clicked[i]++;
                if(ImGui.IsMouseDown((ImGuiMouseButton)i)) down[i]++;
                if(ImGui.IsMouseReleased((ImGuiMouseButton)i)) up[i]++;
            }
            wheel += io.MouseWheel;
            ImGui.EndFrame();
        }

        private static void Rest(int frames) { for(var i = 0; i < frames; i++) Frame(); }
        private static void Anew() { game.Clear(); Array.Clear(clicked); Array.Clear(down); Array.Clear(up); wheel = 0; }

        internal static void Run() {
            mouse = Headless.New("PhoneMouse");
            Headless.Set(mouse, "held", (Func<ImGuiMouseButton, bool>)(button => finger[(int)button]));
            ImGui.GetIO().MousePos = new Vector2(700, 400);
            foreach(var (name, press, release, i) in new[] { ("left", LeftDown, LeftUp, 0), ("right", RightDown, RightUp, 1) }) {
                // (let go of where the window doesn't hear of it: the game has its mouse again)
                over = true; Rest(5); Anew(); Frame(press); Rest(3); over = false; finger[i] = false; Rest(6);
                Check(!ImGui.GetIO().WantCaptureMouse && up[i] == 1, $"a {name} press let go of outside the window", $"captured {ImGui.GetIO().WantCaptureMouse}, {up[i]} releases");
                Anew(); Frame(press); Frame(release); Rest(4); Check(game.Count == 2, $"...the next {name} click is the game's", string.Join(" ", game));
                over = true; Rest(5); Anew(); Frame(press); Rest(2); finger[i] = false; Frame(); Frame(release); Rest(5); Check(game.Count == 0 && clicked[i] == 1 && up[i] == 1, $"a {name} release that's told late", $"{game.Count} to the game, {up[i]} releases");
                over = true; Rest(5); Anew();
                Frame(press); Rest(12); Frame(release); Rest(6);
                Check(clicked[i] == 1 && up[i] == 1, $"a {name} click on a prop", $"{clicked[i]} clicks, {up[i]} releases");
                Check(down[i] is >= 11 and <= 15, $"a {name} press on a prop isn't held as long as it is", $"{down[i]} frames of 13");
                Check(game.Count == 0, $"the game got a {name} click on a prop", string.Join(" ", game));
                Anew(); Frame(press, release); Rest(8);
                Check(clicked[i] == 1 && up[i] == 1 && game.Count == 0, $"a {name} tap, down and up within a frame", $"{clicked[i]} clicks, {up[i]} releases, {game.Count} to the game");
                Anew(); Frame(press); Frame(release); Frame(press); Frame(release); Rest(8);
                Check(clicked[i] == 2 && up[i] == 2 && game.Count == 0, $"two {name} clicks right after each other", $"{clicked[i]} clicks, {up[i]} releases, {game.Count} to the game");
                Anew(); Frame(press); Rest(3); over = false; Rest(5); Frame(release); Rest(6);
                Check(clicked[i] == 1 && up[i] == 1 && game.Count == 0, $"a {name} press dragged off the prop", $"{clicked[i]} clicks, {up[i]} releases, {game.Count} to the game");
                Rest(5); Anew(); Frame(press); Rest(4); Frame(release); Rest(5);
                Check(game.Count == 2 && clicked[i] == 0, $"a {name} click beside a prop isn't the game's", $"{game.Count} to the game, {clicked[i]} clicks");
                Anew(); Frame(press); over = true; Rest(4); Frame(release); Rest(6);
                Check(game.Count == 2 && clicked[i] == 0, $"a {name} press of the game's, let go of over a prop", $"{game.Count} to the game, {clicked[i]} clicks");
            }
            over = true; Rest(5); Anew();
            for(var i = 0; i < 4; i++) { Frame(Wheel); Frame(); }
            Check(game.Count == 4 && wheel == 0, "the wheel over a prop isn't the camera's", $"{game.Count} of 4 to the game, {wheel} to ImGui");
            Frame(LeftDown); Frame(LeftUp); Rest(6); Anew(); Frame(Wheel); Rest(3);
            Check(game.Count == 1, "...nor after a click on it", $"{game.Count} to the game");
            over = keeps = false; ImGui.GetIO().MousePos = new(-50, -50); Rest(3);
        }
    }
}
