using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>Shows per-spot tap and hold controls while crossing from the heart's Push out icon.</summary>
internal sealed class FillPanel {
    private double until, began;
    private Vector2 anchor;
    private int pressed = -1;
    private bool holding;

    internal bool Open(double now) => now < until || pressed >= 0;

    internal void Hover(Vector2 at, double now) {
        anchor = at;
        until = now + .45;
    }

    internal void Close(Flood flood) {
        if(holding) flood.PushOut(pressed, 0);
        holding = false;
        pressed = -1;
        until = 0;
    }

    internal void Draw(Flood flood, double now, float scale) {
        if(!Open(now) || !flood.Levels.Any) { Close(flood); return; }
        var view = ImGui.GetMainViewport();
        var unit = ImGui.GetFontSize();
        const string hint = "Tap for 50 units. Hold to release more.";
        var style = ImGui.GetStyle();
        var gap = style.ItemSpacing.X;
        var label = Math.Max(ImGui.CalcTextSize("Pussy").X, ImGui.CalcTextSize("Anus").X);
        var button = ImGui.CalcTextSize("Push out").X + 2 * style.FramePadding.X;
        var fixedWidth = label + button + 2 * gap;
        var bar = Math.Max(unit * 9, ImGui.CalcTextSize(hint).X - fixedWidth);
        var width = MathF.Ceiling(fixedWidth + bar + 2 * style.WindowPadding.X);
        var x = anchor.X + 24 * scale;
        if(x + width > view.Pos.X + view.Size.X) x = anchor.X - 24 * scale - width;
        var pos = Vector2.Clamp(new(x, anchor.Y - unit * 2), view.Pos, Vector2.Max(view.Pos, view.Pos + view.Size - new Vector2(width, unit * 8)));
        ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(width, 0), ImGuiCond.Always);
        ImGui.SetNextWindowBgAlpha(.78f);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.AlwaysAutoResize;
        var down = false;
        if(ImGui.Begin("##slappyfill", flags)) {
            if(ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem)) until = now + .45;
            for(var h = 0; h < 2; h++) {
                var amount = flood.Levels.Amount(h);
                if(amount <= 0) continue;
                var ratio = amount / FillLevels.Capacity(h);
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted(h == 0 ? "Pussy" : "Anus");
                ImGui.SameLine(style.WindowPadding.X + label + gap);
                if(ratio > 1) ImGui.PushStyleColor(ImGuiCol.PlotHistogram, new Vector4(1, .55f, .15f, .95f));
                ImGui.ProgressBar(Math.Min(ratio, 1), new Vector2(bar, ImGui.GetFrameHeight()), $"{MathF.Ceiling(ratio * 100)}%");
                if(ratio > 1) ImGui.PopStyleColor();
                ImGui.SameLine();
                ImGui.BeginDisabled(flood.Levels.Active >= 0 && (flood.Levels.Active != h || flood.Levels.Overflow));
                ImGui.Button(h == 0 ? "Push out##front" : "Push out##rear");
                if(ImGui.IsItemActivated() && flood.PushOut(h, 50)) {
                    pressed = h;
                    began = now;
                }
                if(pressed == h && ImGui.IsItemActive()) {
                    down = true;
                    until = now + .45;
                    // Extend the initial half-second before its last frame, without restarting the stream.
                    if(!holding && now - began >= .45) holding = flood.PushOut(h, -1);
                }
                ImGui.EndDisabled();
            }
            ImGui.TextDisabled(hint);
        }
        ImGui.End();
        if(!down && pressed >= 0) {
            if(holding) flood.PushOut(pressed, 0);
            holding = false;
            pressed = -1;
        }
    }
}
