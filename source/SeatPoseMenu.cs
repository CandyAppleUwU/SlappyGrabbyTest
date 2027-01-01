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
    private Vector2 at, pivot;

    /// <summary>(Its button) up, or shut if it was: a click beside a menu has shut that by then.</summary>
    internal void Toggle() => wanted = !open;
    /// <summary>By its button: under that, or over it where there's no room below - never out of the screen.</summary>
    internal void By(Vector2 button, float half, GameRoom view) {
        var up = button.Y > view.From.Y + view.Whole.Y / 2; var wide = 280 * UiScale; pivot = new(0, up ? 1 : 0);
        at = new(Math.Clamp(button.X, view.From.X, MathF.Max(view.From.X, view.From.X + view.Whole.X - wide)), button.Y + (up ? -half : half));
    }

    /// <summary>(In the window its button's in)</summary>
    /// <param name="side">You're sat on a pool's side, not on a seat.</param>
    /// <param name="table">...at a card table, a board.</param>
    internal void Draw(Seats seats, SitPoses poses, PoolSide? side = null, TableSits? table = null) {
        if(wanted) { ImGui.OpenPopup(Id); wanted = false; }
        ImGui.SetNextWindowPos(at, ImGuiCond.Appearing, pivot);
        open = PluginTip.BeginPopup(Id); if(!open) return;
        try {
            var wide = 250 * UiScale; var gap = ImGui.GetStyle().ItemSpacing.X; var half = (wide - gap) / 2; var many = poses.Many;
            if(many > 1) {
                PanelHeading("Way to sit", FontAwesomeIcon.Chair, wide);
                var row = Math.Min(many, 5); var each = (wide - gap * (row - 1)) / row;
                for(var i = 0; i < many; i++) { if(i % row != 0) ImGui.SameLine(); if(Choice("way", $"{i + 1}", each, poses.Mine == i)) poses.Mine = i; }
            }
            if(side == null && poses.Grounds is > 0 and var grounds) {
                PanelHeading("Ground sit", FontAwesomeIcon.Seedling, wide);
                var row = Math.Min(grounds, 5); var each = (wide - gap * (row - 1)) / row;
                for(var i = 0; i < grounds; i++) { if(i % row != 0) ImGui.SameLine(); if(Choice("ground", $"{i + 1}", each, poses.Mine == many + i)) poses.Mine = many + i; }
            }
            if(seats.Yours is { P.Rig.Wet: > 0, P.Rig.Sits.Length: > 0 }) {
                PanelHeading("Where", FontAwesomeIcon.HotTub, wide);
                if(Choice("where", "In the water", half, !seats.OnRim) && seats.OnRim) seats.Rim(); ImGui.SameLine(); if(Choice("where", "On the rim", half, seats.OnRim) && !seats.OnRim) seats.Rim();
                PanelHeading("Arms", FontAwesomeIcon.HandPaper, wide);
                if(Choice("arms", "On the rim", half, seats.Arms)) seats.Arms = true; ImGui.SameLine(); if(Choice("arms", "Free", half, !seats.Arms)) seats.Arms = false;
            }
            if(side == null && seats.Yours != null) {
                PanelHeading("Height", FontAwesomeIcon.ArrowsAltV, wide);
                var up = seats.Nudge.Up * 100; if(SeatPanel.Slide("##height", ref up, seats.Lowest * 100, SeatNudge.High * 100, "%.0f cm", 250)) seats.Nudge = seats.Nudge with { Up = up / 100 };
            }
            if(table != null) Moves(table, wide);
            if(side != null) {
                PanelHeading("Hands", FontAwesomeIcon.HandPaper, wide);
                if(Choice("arms", "On the edge", half, side.Arms)) side.Sit(true, side.Legs); ImGui.SameLine(); if(Choice("arms", "Free", half, !side.Arms)) side.Sit(false, side.Legs);
            }
            var legs = table?.Legs ?? side?.Legs ?? seats.Legs;
            PanelHeading("Your body", FontAwesomeIcon.Walking, wide);
            if(Choice("legs", "Held in place", half, !legs)) Legs(false); ImGui.SameLine(); if(Choice("legs", "Free", half, legs)) Legs(true);
            if(ImGui.IsItemHovered()) PluginTip.Text("The animation plays just as it is, hips, legs, arms and all. Only where you sit stays.");
        } finally { PluginTip.EndPopup(); }
        void Legs(bool free) { if(table != null) table.Legs = free; else if(side != null) side.Sit(side.Arms, free); else seats.Legs = free; }
    }
    // (the chair goes along, whichever way)
    private static void Moves(TableSits table, float wide) {
        PanelHeading("Your seat", FontAwesomeIcon.ArrowsAlt, wide);
        var by = table.Nudge; var (ahead, up, left, turn) = (by.Ahead * 100, by.Up * 100, by.Left * 100, by.Turn * 180 / MathF.PI);
        var moved = SeatPanel.Slide("Closer", ref ahead, -SeatNudge.Side * 100, SeatNudge.Side * 100, "%.0f cm", 170) | SeatPanel.Slide("Height", ref up, SeatNudge.Dry * 100, 50, "%.0f cm", 170)
            | SeatPanel.Slide("Left", ref left, -SeatNudge.Side * 100, SeatNudge.Side * 100, "%.0f cm", 170) | SeatPanel.Slide("Turn", ref turn, -180, 180, "%.0f\u00b0", 170);
        if(moved) table.Nudge = new(left / 100, up / 100, ahead / 100, turn * MathF.PI / 180);
        ImGui.BeginDisabled(!by.Any); if(ToolButton("Back in place", FontAwesomeIcon.Undo, wide, PanelAccent, hint: "As you first sat down.")) table.Nudge = default; PanelOutline(false); ImGui.EndDisabled();
    }
    private static bool Choice(string of, string name, float wide, bool on) { ImGui.PushID(of); var clicked = PanelChoice(name, wide, on); PanelOutline(on); ImGui.PopID(); return clicked; }
}
