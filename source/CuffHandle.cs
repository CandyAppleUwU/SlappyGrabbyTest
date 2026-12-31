using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>A handle on the chain of the handcuffs you have on: the hands moved by it, up and down, nearer and further.</summary>
internal sealed class CuffHandle(GameParts parts, GameHub games) : Game(parts, games) {
    private bool dragged; private Vector2 from;
    /// <summary>(The UI, every frame) a handle on the chain of yours: dragged up and down, nearer and further.</summary>
    internal void Draw() {
        if(Games.Around.Cuffs.Yours is not { } item || SelfActor() is not { } me || !Root(me.Address, out _, out var turn, out var size) || !GameGui.WorldToScreen(item.P.Grip.At - Vector3.UnitY * .05f, out var at) || !CameraPosition(out var camera)) { dragged = false; return; }
        var back = Games.Around.Cuffs.Behind; var mouse = ImGui.GetMousePos(); var round = 13 * UiScale; var over = dragged || Vector2.Distance(mouse, at) < round * 1.6f && !ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow);
        if(!over && Vector2.Distance(mouse, at) > 130 * UiScale) return;
        var draw = ImGui.GetForegroundDrawList(); draw.AddCircleFilled(at, round * .55f, ImGui.GetColorU32(new Vector4(1, 1, 1, over ? .95f : .45f)), 24); draw.AddCircle(at, round, ImGui.GetColorU32(new Vector4(1, 1, 1, over ? .9f : .35f)), 32, 2 * UiScale);
        if(!over) return; ImGui.SetNextFrameWantCaptureMouse(true); if(!dragged) PluginTip.Show("Handcuffs", null, CuffDrags);
        if(!dragged && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) { its.Handles.OpenFor(item.P.Id); return; }
        if(!dragged && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) { (dragged, from) = (true, mouse); return; }
        if(!dragged) return; if(!ImGui.IsMouseDown(ImGuiMouseButton.Left)) { dragged = false; Save(); return; }
        // (as far in the world as the mouse goes over it there: along the picture, and up)
        var view = item.P.Grip.At - camera; var far = view.Length(); var by = (mouse - from) * (far * .9f / MathF.Max(ImGui.GetMainViewport().Size.Y, 1)); from = mouse; var right = SafeNormal(Vector3.Cross(view, Vector3.UnitY), Vector3.UnitX); var k = MathF.Max(size.Y, .05f);
        // (seen from behind there's no going away from you along the picture: with Shift up and down is that)
        var ahead = ImGui.GetIO().KeyShift ? -by.Y : Vector3.Dot(right * by.X, Vector3.Transform(Vector3.UnitZ, turn)) * (back ? -1 : 1); if(!ImGui.GetIO().KeyShift) config.RpCuffUp = Math.Clamp(config.RpCuffUp - by.Y / ((back ? .16f : .22f) * k), -1, 1); config.RpCuffOut = Math.Clamp(config.RpCuffOut + ahead / ((back ? .10f : .14f) * k), -1, 1);
    }
    private static readonly (string Label, string Key)[] CuffDrags = [("Move", "Drag"), ("Nearer or further", "Shift+Drag"), ("More", "RMB")];
}
