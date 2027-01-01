using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace GrabbySlappy;

/// <summary>A small window to move yourself about on what you sit on.</summary>
internal sealed class SeatPanel {
    private bool open;
    internal void Toggle() => open = !open;
    internal void Close() => open = false;

    internal void Draw(Seats seats) {
        if(!open) return;
        ImGui.SetNextWindowSize(new System.Numerics.Vector2(300, 0) * UiScale, ImGuiCond.FirstUseEver);
        if(ImGui.Begin("Your seat###slappyseat", ref open, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoFocusOnAppearing)) {
            Look.PanelHeading("Move yourself", FontAwesomeIcon.ArrowsAlt, 270 * UiScale);
            var by = seats.Nudge; var (up, ahead, left, turn) = (by.Up * 100, by.Ahead * 100, by.Left * 100, by.Turn * 180 / MathF.PI);
            var moved = Slide("Up", ref up, seats.Lowest * 100, SeatNudge.High * 100, "%.0f cm") | Slide("Forward", ref ahead, -SeatNudge.Side * 100, SeatNudge.Side * 100, "%.0f cm")
                | Slide("Left", ref left, -SeatNudge.Side * 100, SeatNudge.Side * 100, "%.0f cm") | Slide("Turn", ref turn, -180, 180, "%.0f°");
            if(moved) seats.Nudge = new(left / 100, up / 100, ahead / 100, turn * MathF.PI / 180);
            ImGui.BeginDisabled(!by.Any);
            if(Look.ToolButton("Back in place", FontAwesomeIcon.Undo, 270 * UiScale, Look.PanelAccent, hint: "As you first sat down.")) seats.Nudge = default;
            Look.PanelOutline(false);
            ImGui.EndDisabled();
        }
        ImGui.End();
    }
    /// <summary>One of them. (The Pose menu has the height too)</summary>
    internal static bool Slide(string name, ref float value, float least, float most, string says, float wide = 190) {
        ImGui.SetNextItemWidth(wide * UiScale); var moved = ImGui.SliderFloat(name, ref value, least, most, says, ImGuiSliderFlags.AlwaysClamp);
        if(ImGui.IsItemClicked(ImGuiMouseButton.Right)) { value = 0; moved = true; }
        if(ImGui.IsItemHovered() && !ImGui.IsItemActive()) PluginTip.Text("Right-click puts it back.");
        return moved;
    }
}
