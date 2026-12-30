using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy.Tests;

internal static partial class Program {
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
