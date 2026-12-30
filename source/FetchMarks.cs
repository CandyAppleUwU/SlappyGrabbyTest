using System;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace GrabbySlappy;

/// <summary>In a window: which props are still to come, and how far they are.</summary>
internal static class FetchMarks {
    internal static readonly Vector4 Pink = new(1f, .52f, .74f, 1f);

    /// <summary>How much of it's here, in words.</summary>
    internal static string Much(in PropFetch.State s) => string.Create(CultureInfo.InvariantCulture, $"{s.Got / 1048576.0:0} of {Math.Max(s.Size / 1048576.0, 1):0} MB");

    /// <summary>What's going on, in words.</summary>
    internal static string Says(in PropFetch.State s) => s.Doing switch {
        PropFetch.Doing.Paused => $"Paused, {s.Done} of {s.Of} props",
        PropFetch.Doing.Waiting => $"Waiting, {s.Done} of {s.Of} props",
        PropFetch.Doing.Stuck => string.Create(CultureInfo.InvariantCulture, $"{s.Why} Trying again in {Math.Ceiling(s.Again):0} s"),
        _ => s.Of == 1 && s.Type.Length > 0 ? $"Downloading {PropNames.RpName(s.Type)}" : $"Downloading props, {s.Done} of {s.Of}",
    };

    /// <summary>A line at the top of the window while there are any to come: how far it is, and a button to pause it or try again. Nothing, once all are here.</summary>
    internal static void Strip(PropFetch fetch, float width) {
        var s = fetch.Seen();
        if(s.Doing == PropFetch.Doing.Nothing) return;
        var em = ImGui.GetFontSize();
        var tall = MathF.Round(1.9f * em);
        var at = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        var bar = new Vector2(width - tall - ImGui.GetStyle().ItemSpacing.X, tall);
        var ink = s.Doing == PropFetch.Doing.Stuck ? Look.Amber : Pink;
        var round = 5 * UiScale;
        draw.AddRectFilled(at, at + bar, ImGui.GetColorU32(Look.ActionBackground), round);
        var share = s.Size > 0 ? Math.Clamp(s.Got / (float)s.Size, 0, 1) : 0;
        if(share > 0) {
            draw.PushClipRect(at, at + new Vector2(bar.X * share, tall), true);
            draw.AddRectFilled(at, at + bar, ImGui.GetColorU32(ink with { W = s.Doing == PropFetch.Doing.Getting ? .42f : .24f }), round);
            draw.PopClipRect();
        }
        var line = at.Y + (tall - em) / 2;
        draw.AddText(new Vector2(at.X + .7f * em, line), ImGui.GetColorU32(ImGuiCol.Text), Says(s));
        if(s.Doing != PropFetch.Doing.Stuck) {
            var much = Much(s);
            draw.AddText(new Vector2(at.X + bar.X - .7f * em - ImGui.CalcTextSize(much).X, line), ImGui.GetColorU32(ImGuiCol.TextDisabled), much);
        }
        ImGui.Dummy(bar);
        ImGui.SameLine();
        var stuck = s.Doing == PropFetch.Doing.Stuck;
        if(Look.ActionButton("##fetch", stuck ? FontAwesomeIcon.SyncAlt : fetch.Paused ? FontAwesomeIcon.Play : FontAwesomeIcon.Pause, null, new Vector2(tall), false, Look.PanelAccent, Look.PanelSelection)) { if(stuck) fetch.Again(); else fetch.Paused = !fetch.Paused; }
        if(ImGui.IsItemHovered()) PluginTip.Text(stuck ? "Try again now." : fetch.Paused ? "Go on." : "Pause. What you or others use still comes.");
    }

    /// <summary>Over the button just drawn: its prop isn't here yet - a small arrow, or how far it is.</summary>
    internal static void Mark(PropPack pack, string type) {
        if(pack.Here(type)) return;
        Vector2 low = ImGui.GetItemRectMin(), high = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();
        var em = ImGui.GetFontSize();
        var round = 5 * UiScale;
        var share = pack.Share(type);
        draw.AddRectFilled(low, high, ImGui.GetColorU32(new Vector4(.05f, .05f, .06f, ImGui.IsItemHovered() ? .18f : .42f)), round);
        if(share > 0) {
            var thick = MathF.Max(3, MathF.Round(.2f * em));
            var from = new Vector2(low.X + round, high.Y - thick - 1);
            draw.AddRectFilled(from, from + new Vector2((high.X - low.X - 2 * round) * share, thick), ImGui.GetColorU32(Pink), thick / 2);
        }
        // (coming: the arrow falls. On a tile, up in its corner)
        var middle = high.Y - low.Y > 3 * em ? low.Y + 1.1f * em : (low.Y + high.Y) / 2;
        var falls = share > 0 ? (float)(clock.Elapsed.TotalSeconds * 1.4 % 1) : .5f;
        Look.IconText(draw, new Vector2(high.X - .95f * em, middle + (falls - .5f) * .35f * em), FontAwesomeIcon.ArrowDown, share > 0 ? Pink with { W = MathF.Sin(falls * MathF.PI) } : new Vector4(1, 1, 1, .42f), .72f);
    }
}
