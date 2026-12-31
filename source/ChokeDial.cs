using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>The dial of a choke: the ring is the breath that's left, the heart fills with how hard it's squeezed.</summary>
internal sealed class ChokeDial(Chokes chokes, Settings config) {
    private const float Round = 27, Thick = 5;
    private static readonly Vector4 Pink = new(1, .45f, .70f, 1), Hot = new(1, .23f, .31f, 1), Light = new(1, .74f, .86f, 1), Night = new(.07f, .06f, .09f, 1), Grey = new(.72f, .70f, .75f, 1);

    private float theirs, yours, beat;   // (how much of each is there: gone over to)
    private Vector2 at;

    /// <summary>(The UI, every frame.)</summary>
    internal void Draw() {
        var dt = Math.Clamp(ImGui.GetIO().DeltaTime, .0001f, .1f);
        var held = config.Enabled ? chokes.Yours() : null;
        theirs += ((held != null ? 1 : 0) - theirs) * (1 - MathF.Exp(-dt * 10));
        if(held is { } on) Theirs(on, dt);
        var breathless = config.Enabled && (chokes.OnYou || chokes.Left < .97f && !PassedOut.Me);
        yours += ((breathless ? 1 : 0) - yours) * (1 - MathF.Exp(-dt * 8));
        if(yours > .02f) Yours(dt);
    }

    private void Theirs(Chokes.Held held, float dt) {
        if(!GameGui.WorldToScreen(held.Hand.Arm.IntendedPalm is var palm && palm != Vector3.Zero ? palm : held.Hand.Part.SurfaceWorld, out var hand)) return;
        var k = UiScale;
        var to = hand + new Vector2(held.Hand.Side == 0 ? -78 : 78, -34) * k;
        at = theirs < .1f || Vector2.Distance(at, to) > 300 * k ? to : at + (to - at) * (1 - MathF.Exp(-dt * 14));
        Dial(ImGui.GetForegroundDrawList(), at, k, held.Breath, held.Refused ? 0 : held.Hand.Wrap.Squeeze, theirs, held.Waits && !held.Refused, dt);
        var said = held.Refused ? "They said no" : held.Waits ? "Asking..." : held.Hand.Wrap.Squeeze <= 0 ? "Grab key + scroll to squeeze" : string.Empty;
        if(said.Length > 0) BubbleWords(said, at + new Vector2(0, (Round + 16) * k), 13 * k, .95f, theirs);
    }

    private void Yours(float dt) {
        var view = ImGui.GetMainViewport();
        var k = UiScale * 1.35f;
        var middle = view.Pos + view.Size * new Vector2(.5f, .72f);
        var room = new Vector2(Round + 14) * k;
        var over = chokes.OnYou && Vector2.Distance(ImGui.GetMousePos(), middle) < (Round + Thick) * k;
        ImGui.SetNextWindowPos(middle - room, ImGuiCond.Always);
        ImGui.SetNextWindowSize(room * 2, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse;
        if(!over) flags |= ImGuiWindowFlags.NoInputs;
        if(ImGui.Begin("##slappychoke", flags)) {
            Dial(ImGui.GetWindowDrawList(), middle, k, chokes.Left, over ? 0 : 1 - chokes.Left, yours, false, dt);
            // (the way out is always in reach, and said: STOP ALL and the let go key do it too)
            if(chokes.OnYou) BubbleWords(over ? "Click: no more" : "Click to get free", middle + new Vector2(0, (Round + 16) * k), 13 * UiScale, over ? 1 : .85f, yours);
            if(over && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) chokes.GetFree();
        }
        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    private void Dial(ImDrawListPtr draw, Vector2 middle, float k, float left, float squeeze, float there, bool waits, float dt) {
        // (faster and harder as the breath goes: two knocks, then rest)
        beat = (beat + dt * (.9f + 1.5f * (1 - left))) % 1;
        var knock = (Knock(beat, .12f) + .6f * Knock(beat, .32f)) * (.04f + .10f * (1 - left));
        var low = Math.Clamp((.45f - left) / .35f, 0, 1);
        var tint = waits ? Grey : Vector4.Lerp(Pink, Hot, low);
        uint C(Vector4 colour, float much = 1) => ImGui.GetColorU32(colour with { W = much * there });
        for(var i = 4; i >= 0; i--) draw.AddCircleFilled(middle, (Round + 4 + i * 2.5f) * k, C(Night, i == 0 ? .5f : .06f), 64);
        draw.AddCircle(middle, Round * k, C(Light, .16f), 64, Thick * k);
        if(left > .005f) {
            draw.PathArcTo(middle, Round * k, -MathF.PI / 2, -MathF.PI / 2 + MathF.Tau * MathF.Min(left, .9999f), 64);
            draw.PathStroke(C(tint), ImDrawFlags.None, Thick * k);
        }
        var size = new Vector2(1 - .14f * squeeze, 1) * (12.5f * (1 + knock) * k);
        Heart(draw, middle, size, C(tint, .20f));
        if(squeeze <= .01f) return;
        // (its tip is narrow: a third of the squeeze is to look like a third of the heart)
        var top = middle.Y + size.Y * (.93f - 1.95f * MathF.Pow(MathF.Min(squeeze, 1), .72f));
        draw.PushClipRect(new Vector2(middle.X - 2 * size.X, top), middle + 2 * size, true);
        Heart(draw, middle, size, C(tint));
        draw.PopClipRect();
    }

    private static float Knock(float t, float when) => MathF.Exp(-MathF.Pow((t - when) / .06f, 2));

    private static void Heart(ImDrawListPtr draw, Vector2 middle, Vector2 size, uint colour) {
        // (in two halves, each round enough to be filled at once - not smoothed, or a line's seen where they meet)
        var flags = draw.Flags;
        draw.Flags &= ~ImDrawListFlags.AntiAliasedFill;
        for(var side = -1; side <= 1; side += 2) {
            for(var i = 0; i <= 24; i++) {
                var t = side * MathF.PI * i / 24;
                var sin = MathF.Sin(t);
                draw.PathLineTo(middle + size * new Vector2(16 * sin * sin * sin, .92f * (-(13 * MathF.Cos(t) - 5 * MathF.Cos(2 * t) - 2 * MathF.Cos(3 * t) - MathF.Cos(4 * t)) - 2.5f)) / 14.5f);
            }
            draw.PathFillConvex(colour);
        }
        draw.Flags = flags;
    }
}
