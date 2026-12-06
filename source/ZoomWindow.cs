using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace GrabbySlappy;

// The windows' resizing: drag a window's edge or corner and everything in it - text, buttons, sliders, spacing - grows or
// shrinks with it, its shape kept; nothing's ever cut off. How big each was made is kept for next time.
public sealed partial class Plugin {
    /// <summary>How much bigger than as it comes the window being drawn right now is (1 outside one).</summary>
    internal static float UiZoom = 1f;
    /// <summary>The UI's scale for what's being drawn now: Dalamud's own, times the window's.</summary>
    internal static float UiScale => Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale * UiZoom;

    internal abstract class ZoomWindow : Window {
        protected readonly Plugin plugin;
        private readonly Zoom zoom;

        protected ZoomWindow(Plugin plugin, string name, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, Zoom.Flags(flags)) {
            this.plugin = plugin;
            zoom = new Zoom(name);
            SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(40, 30), MaximumSize = new Vector2(6000, 6000) };
        }

        /// <summary>What's in the window.</summary>
        protected abstract void DrawBody();

        public sealed override void Draw() => zoom.Run(plugin, DrawBody);
    }

    /// <summary>One window's resizing (inside its Begin): what's in it drawn as big as the window's been dragged.</summary>
    internal sealed class Zoom {
        private readonly string key;
        private const float Least = 0.6f, Most = 2.5f;
        private float kept = -1f;
        private Vector2 natural, lastSize;
        private bool dragged;

        public Zoom(string name) {
            var at = name.IndexOf("###", StringComparison.Ordinal);
            key = at >= 0 ? name[(at + 3)..] : name;
        }

        /// <summary>A window's flags made resizable: not auto-sized, no scrollbar (it's always just big enough).</summary>
        public static ImGuiWindowFlags Flags(ImGuiWindowFlags flags) =>
            (flags & ~(ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoResize)) | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

        public void Run(Plugin plugin, Action body) {
            var config = plugin.config;
            if(kept < 0) kept = config.WindowZooms.TryGetValue(key, out var z) ? Math.Clamp(z, Least, Most) : 1f;
            var padding = ImGui.GetStyle().WindowPadding;
            var start = ImGui.GetCursorStartPos();
            var size = ImGui.GetWindowSize();
            // (dragged bigger or smaller: from the side that moved most - how much bigger it's all drawn)
            if(natural.X > 1f && lastSize != default) {
                var dx = MathF.Abs(size.X - lastSize.X);
                var dy = MathF.Abs(size.Y - lastSize.Y);
                if(dx > 1f || dy > 1f) {
                    var fromWidth = (size.X - start.X - padding.X) / natural.X;
                    var fromHeight = (size.Y - start.Y - padding.Y) / natural.Y;
                    kept = Math.Clamp(dx >= dy ? fromWidth : fromHeight, Least, Most);
                    dragged = true;
                }
            }
            if(dragged && !ImGui.IsMouseDown(ImGuiMouseButton.Left)) {
                dragged = false;
                config.WindowZooms[key] = kept;
                plugin.Save();
            }

            var style = ImGui.GetStyle();
            var was = UiZoom;
            UiZoom = kept;
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, style.FramePadding * kept);
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, style.ItemSpacing * kept);
            ImGui.PushStyleVar(ImGuiStyleVar.ItemInnerSpacing, style.ItemInnerSpacing * kept);
            ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, style.CellPadding * kept);
            ImGui.PushStyleVar(ImGuiStyleVar.IndentSpacing, style.IndentSpacing * kept);
            ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, style.GrabMinSize * kept);
            try {
                // (drawn as one group - how big that comes out, the window's made; items as wide as in an auto-sized window)
                ImGui.SetWindowFontScale(kept);
                ImGui.PushItemWidth(ImGui.GetFontSize() * 16f);
                ImGui.BeginGroup();
                try { body(); }
                finally { ImGui.EndGroup(); ImGui.PopItemWidth(); }
            } finally {
                ImGui.PopStyleVar(6);
                UiZoom = was;
                ImGui.SetWindowFontScale(1f);
            }
            var used = ImGui.GetItemRectSize();
            natural = used / kept;
            var want = new Vector2(MathF.Ceiling(start.X + used.X + padding.X), MathF.Ceiling(start.Y + used.Y + padding.Y));
            if(MathF.Abs(want.X - size.X) > 0.5f || MathF.Abs(want.Y - size.Y) > 0.5f) ImGui.SetWindowSize(want);
            lastSize = want;
        }
    }
}
