using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;

namespace GrabbySlappy;

/// <summary>On the screen: the bubble that says props are being downloaded, with the one that's coming in it.</summary>
/// <param name="away">Not now: the phone's out, a picture's taken.</param>
internal sealed class FetchBubble(Settings config, PropWishes wishes, Action save, Func<bool> away) {
    private const float Size = 42, WishSize = 64;                  // (the other's as big as a prop's own bubble, and where that will be)
    private const double AtOnce = .8, ReadyFor = 2.8, Turn = .35;   // (s: over sooner than that, and nothing's said of it)
    private static readonly Vector4 Grey = new(.75f, .75f, .78f, 1), Mint = new(.52f, .95f, .72f, 1);

    private readonly PropPack pack = wishes.Pack;
    private double since = -1, over = -1, turned;
    private float there, wished;                                   // (gone over to: 0 not, 1 all of it)
    private string picture = string.Empty, before = string.Empty, wish = string.Empty;
    private bool hidden, dragged;
    private Vector2? grab;

    /// <summary>(The UI, every frame.)</summary>
    internal void Draw() {
        var dt = Math.Clamp(ImGui.GetIO().DeltaTime, .0001f, .1f);
        var mayShow = !GameGui.GameUiHidden && !Client.IsGPosing && !away() && !Conditions[ConditionFlag.InCombat] && !Conditions[ConditionFlag.BoundByDuty];
        Wished(mayShow, dt);
        All(mayShow, dt);
    }

    // ---- all of them

    private void All(bool mayShow, float dt) {
        var s = pack.Fetch.Seen();
        var now = clock.Elapsed.TotalSeconds;
        if(s.Doing != PropFetch.Doing.Nothing) { if(since < 0) since = now; over = -1; } else if(since >= 0 && over < 0) over = now;
        var ready = over >= 0;
        if(ready && (now - over > ReadyFor || over - since < AtOnce)) { since = over = -1; ready = false; }
        var up = mayShow && config.FetchBubble && !hidden && since >= 0 && now - since > AtOnce;
        there += ((up ? 1 : 0) - there) * (1 - MathF.Exp(-dt * (up ? 7 : 10)));
        if(there < .02f) { there = 0; grab = null; return; }
        if(s.Type.Length > 0 && s.Type != picture && now - turned > Turn) (before, picture, turned) = (picture, s.Type, now);
        var view = ImGui.GetMainViewport();
        var k = UiScale * BubbleUsual;
        var size = Size * k;
        var room = new Vector2(size * .8f);
        // (at the right edge till it's put somewhere else. Never off the screen)
        var at = Vector2.Clamp(config.FetchBubbleAt == new Vector2(-1) ? view.Size * new Vector2(1, .7f) : config.FetchBubbleAt, room, Vector2.Max(view.Size - room, room));
        if(grab is { } by && ImGui.IsMouseDown(ImGuiMouseButton.Left)) {
            var to = ImGui.GetMousePos() - view.Pos - by;
            dragged |= Vector2.Distance(to, at) > 4 * k;
            if(dragged) config.FetchBubbleAt = at = Vector2.Clamp(to, room, view.Size - room);
        }
        at += view.Pos;
        var mouseOn = up && Vector2.Distance(ImGui.GetMousePos(), at) < size * .5f;
        ImGui.SetNextWindowPos(at - room, ImGuiCond.Always);
        ImGui.SetNextWindowSize(room * 2, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse;
        if(!mouseOn && grab == null) flags |= ImGuiWindowFlags.NoInputs;
        if(ImGui.Begin("##slappyfetch", flags)) {
            var over = mouseOn && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) || grab != null;
            Bubble(s, at, size, k, ready, over, now);
            Words(s, at, size, k, ready, over);
            Mouse(s, at - view.Pos, view.Pos, over);
        }
        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    private void Bubble(in PropFetch.State s, Vector2 at, float size, float k, bool ready, bool over, double now) {
        var draw = ImGui.GetWindowDrawList();
        var alpha = BubbleEase(there);
        var pop = (.6f + .4f * alpha) * (over ? 1.06f : 1);
        HeartArt.Image(draw, s.Doing is PropFetch.Doing.Stuck or PropFetch.Doing.Paused ? "cum_base" : "heart_base", at, size * pop, alpha);
        // (the one that's coming, the one before going)
        var u = BubbleEase((float)Math.Clamp((now - turned) / Turn, 0, 1));
        void Prop(string type, float dim, float down) { if(type.Length > 3 && dim > .01f) HeartArt.Image(draw, type[3..], at + new Vector2(0, down * size), size * .68f * pop, alpha * dim); }
        if(ready) BubbleIcon(draw, at, FontAwesomeIcon.Check, Mint with { W = alpha }, size * .42f);
        else { Prop(before, 1 - u, .22f * u); Prop(picture, u, -.22f * (1 - u)); }
        var share = ready ? 1 : s.Size > 0 ? s.Got / (float)s.Size : 0;
        var ink = ready ? Mint : s.Doing switch { PropFetch.Doing.Stuck => Look.Amber, PropFetch.Doing.Getting => FetchMarks.Pink, _ => Grey };
        Ring(draw, at, size * .56f * pop, 1, new(1, 1, 1, .18f * alpha), 2.6f * k);
        Ring(draw, at, size * .56f * pop, share, ink with { W = .95f * alpha }, 2.6f * k);
        if(ready || s.Doing == PropFetch.Doing.Nothing) return;
        // (at its foot: what it's doing)
        var foot = at + new Vector2(.36f, .36f) * size;
        draw.AddCircleFilled(foot, 8 * k, ImGui.GetColorU32(new Vector4(.07f, .07f, .10f, .92f * alpha)), 24);
        draw.AddCircle(foot, 8 * k, ImGui.GetColorU32(ink with { W = .8f * alpha }), 24, 1.2f * k);
        var falls = (float)(now * 1.3 % 1);
        var (icon, how, moves) = s.Doing switch {
            PropFetch.Doing.Stuck => (FontAwesomeIcon.Exclamation, 1f, 0f), PropFetch.Doing.Paused => (FontAwesomeIcon.Pause, 1f, 0f),
            _ => (FontAwesomeIcon.ArrowDown, MathF.Sin(falls * MathF.PI), (falls - .5f) * 6 * k),
        };
        BubbleIcon(draw, foot + new Vector2(0, moves), icon, new Vector4(1, 1, 1, alpha * how), 9 * k);
    }

    // (beside it till all of them are here: nobody has to open a window to know what's going on)
    private void Words(in PropFetch.State s, Vector2 at, float size, float k, bool ready, bool over) {
        var left = at.X > ImGui.GetMainViewport().Pos.X + ImGui.GetMainViewport().Size.X / 2;
        var side = at + new Vector2((left ? -1 : 1) * (size * .56f + 9 * k), 0);
        BubblePill(ready ? "Your props are ready" : FetchMarks.Says(s), side, left ? -1 : 1, BubbleEase(there), k, s.Doing == PropFetch.Doing.Paused);
        if(!over || ready) return;
        var text = $"{FetchMarks.Much(s)}. Click: {(s.Doing == PropFetch.Doing.Stuck ? "try now" : pack.Fetch.Paused ? "go on" : "pause")}. Right click: hide";
        BubbleWords(text, side + new Vector2((left ? -1 : 1) * BubbleWide(text, 11 * k) / 2, 21 * k), 11 * k, 1, .85f);
    }

    private void Mouse(in PropFetch.State s, Vector2 at, Vector2 corner, bool over) {
        if(over && grab == null && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) (grab, dragged) = (ImGui.GetMousePos() - corner - at, false);
        if(over && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) hidden = true;   // (till the next start)
        if(grab == null || ImGui.IsMouseDown(ImGuiMouseButton.Left)) return;
        grab = null;
        if(dragged) save(); else if(s.Doing == PropFetch.Doing.Stuck) pack.Fetch.Again(); else pack.Fetch.Paused = !pack.Fetch.Paused;
    }

    // ---- the one you're waiting for

    /// <summary>Where a prop's own bubble will be: the same, still filling. (Over it, if there's one already.)</summary>
    private void Wished(bool mayShow, float dt) {
        var up = mayShow && config.RpBubble && wishes.First != null;
        if(wishes.First is { } type) wish = type;
        wished += ((up ? 1 : 0) - wished) * (1 - MathF.Exp(-dt * (up ? 12 : 16)));
        if(wished < .02f || wish.Length <= 3) { wished = 0; return; }
        var view = ImGui.GetMainViewport();
        var k = UiScale * BubbleUsual * Math.Clamp(config.RpBubbleScale, .3f, 3);
        var size = WishSize * k;
        var room = new Vector2(size);
        var at = view.Pos + Vector2.Clamp(config.RpBubbleAt == new Vector2(-1) ? view.Size * new Vector2(.62f, .38f) : config.RpBubbleAt, room, Vector2.Max(view.Size - room, room)) - new Vector2(0, wishes.Holding ? size * 1.7f : 0);
        var draw = ImGui.GetForegroundDrawList();
        var alpha = BubbleEase(wished);
        var share = MathF.Max(pack.Share(wish), 0);
        HeartArt.Image(draw, "cum_base", at, size * (.7f + .3f * alpha), alpha);
        HeartArt.Image(draw, wish[3..], at, size * .70f, alpha * (.35f + .5f * share));
        Ring(draw, at, size * .525f, 1, new(1, 1, 1, .16f * alpha), 2.6f * k);
        Ring(draw, at, size * .525f, share, FetchMarks.Pink with { W = alpha }, 2.6f * k);
        BubbleWords(PropNames.RpName(wish), at + new Vector2(0, size * .5f + 14 * k), 14 * k, 1, alpha);
        BubbleWords("on its way", at + new Vector2(0, size * .5f + 29 * k), 11.5f * k, 1, .8f * alpha);
    }

    private static void Ring(ImDrawListPtr draw, Vector2 at, float round, float share, Vector4 ink, float thick) {
        if(share <= .002f) return;
        draw.PathArcTo(at, round, -MathF.PI / 2, -MathF.PI / 2 + MathF.Tau * MathF.Min(share, .9999f), 48);
        draw.PathStroke(ImGui.GetColorU32(ink), ImDrawFlags.None, thick);
    }
}
