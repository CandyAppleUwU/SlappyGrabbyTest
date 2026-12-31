using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>A handle on the chain of the handcuffs you have on: the hands moved by it, up and down, nearer and further.</summary>
internal sealed class CuffHandle(GameParts parts, GameHub games) : Game(parts, games) {
    private bool dragged; private Vector2 from;
    /// <summary>(The UI, every frame) a handle on the chain of yours: dragged up and down, nearer and further.</summary>
    internal void Draw() {
        var cuffs = Games.Around.Cuffs;
        if(cuffs.Yours is not { } item || !GameGui.WorldToScreen(item.P.Grip.At - Vector3.UnitY * .05f, out var at) || !CameraPosition(out var camera)) { dragged = false; return; }
        var mouse = ImGui.GetMousePos(); var round = 13 * UiScale; var over = dragged || Vector2.Distance(mouse, at) < round * 1.6f && !ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow);
        if(!over && Vector2.Distance(mouse, at) > 130 * UiScale) return;
        var draw = ImGui.GetForegroundDrawList(); draw.AddCircleFilled(at, round * .55f, ImGui.GetColorU32(new Vector4(1, 1, 1, over ? .95f : .45f)), 24); draw.AddCircle(at, round, ImGui.GetColorU32(new Vector4(1, 1, 1, over ? .9f : .35f)), 32, 2 * UiScale);
        if(!over) return; ImGui.SetNextFrameWantCaptureMouse(true); if(!dragged) PluginTip.Show("Handcuffs", null, CuffDrags);
        if(!dragged && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) { its.Handles.OpenFor(item.P.Id); return; }
        if(!dragged && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) { (dragged, from) = (true, mouse); return; }
        if(!dragged) return; if(!ImGui.IsMouseDown(ImGuiMouseButton.Left)) { dragged = false; Save(); return; }
        // (as far in the world as the mouse goes over it there. With Shift up and down is away from you and back: seen from behind that's nowhere along the picture)
        var view = item.P.Grip.At - camera; var by = (mouse - from) * (view.Length() * .9f / MathF.Max(ImGui.GetMainViewport().Size.Y, 1)); from = mouse;
        var right = SafeNormal(Vector3.Cross(view, Vector3.UnitY), Vector3.UnitX); var up = SafeNormal(Vector3.Cross(right, view), Vector3.UnitY);
        cuffs.Drag(ImGui.GetIO().KeyShift ? cuffs.Away * -by.Y : right * by.X - up * by.Y);
    }
    private static readonly (string Label, string Key)[] CuffDrags = [("Move", "Drag"), ("Nearer or further", "Shift+Drag"), ("More", "RMB")];
}
