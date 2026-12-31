using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static GrabbySlappy.Look;

namespace GrabbySlappy;

/// <summary>How you sit, all of it in one menu under its button: which way, in the water or up on the rim, where your arms go, whether an emote has your legs too.</summary>
internal sealed class SeatPoseMenu {
    private const string Id = "##slappyseatpose";
    private bool wanted, open;
    private Vector2 at;

    /// <summary>(Its button) up, or shut if it was: a click beside a menu has shut that by then.</summary>
    internal void Toggle() => wanted = !open;
    internal void Under(Vector2 spot) => at = spot;

    /// <summary>(In the window its button's in)</summary>
    internal void Draw(Seats seats, SitPoses poses) {
        if(wanted) { ImGui.OpenPopup(Id); wanted = false; }
        ImGui.SetNextWindowPos(at, ImGuiCond.Appearing);
        open = PluginTip.BeginPopup(Id); if(!open) return;
        try {
            var wide = 250 * UiScale; var gap = ImGui.GetStyle().ItemSpacing.X; var half = (wide - gap) / 2; var many = poses.Many;
            if(many > 1) {
                PanelHeading("Way to sit", FontAwesomeIcon.Chair, wide);
                var row = Math.Min(many, 5); var each = (wide - gap * (row - 1)) / row;
                for(var i = 0; i < many; i++) { if(i % row != 0) ImGui.SameLine(); if(Choice("way", $"{i + 1}", each, poses.Mine == i)) poses.Mine = i; }
            }
            if(seats.Yours is { P.Rig.Wet: > 0, P.Rig.Sits.Length: > 0 }) {
                PanelHeading("Where", FontAwesomeIcon.HotTub, wide);
                if(Choice("where", "In the water", half, !seats.OnRim) && seats.OnRim) seats.Rim(); ImGui.SameLine(); if(Choice("where", "On the rim", half, seats.OnRim) && !seats.OnRim) seats.Rim();
                PanelHeading("Arms", FontAwesomeIcon.HandPaper, wide);
                if(Choice("arms", "On the rim", half, seats.Arms)) seats.Arms = true; ImGui.SameLine(); if(Choice("arms", "Free", half, !seats.Arms)) seats.Arms = false;
            }
            if(seats.Yours is { } on && !SeatSpots.Rises(on.P.Rig)) return;
            PanelHeading("Legs during emotes", FontAwesomeIcon.Walking, wide);
            if(Choice("legs", "Stay seated", half, !seats.Legs)) seats.Legs = false; ImGui.SameLine(); if(Choice("legs", "Free", half, seats.Legs)) seats.Legs = true;
            if(ImGui.IsItemHovered()) PluginTip.Text("You get up for an emote and do it with your whole body, then sit back down.");
        } finally { PluginTip.EndPopup(); }
    }
    private static bool Choice(string of, string name, float wide, bool on) { ImGui.PushID(of); var clicked = PanelChoice(name, wide, on); PanelOutline(on); ImGui.PopID(); return clicked; }
}
