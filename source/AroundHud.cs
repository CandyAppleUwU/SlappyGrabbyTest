using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>What there's to do about what has all of you, at the top of the screen for as long as it does: off a ride, up from a seat, out of handcuffs.</summary>
internal sealed class AroundHud(GameParts parts, GameHub games) : Game(parts, games) {
    private float shown;

    /// <summary>(The UI, every frame)</summary>
    internal void Draw() {
        var around = Games.Around; var any = around.Cuffs.Mine.Length + around.Rides.Mine.Length + around.Seats.Mine.Length > 0;
        if(!config.Enabled || !any && shown < .02f || GameGui.GameUiHidden || phone.IsOut || Client.IsGPosing || SelfActor() is null) { shown = 0; return; }
        shown += ((any ? 1 : 0) - shown) * (1 - MathF.Exp(-Math.Clamp(ImGui.GetIO().DeltaTime, .0001f, .1f) * 10)); if(!any) return;
        var does = new List<(string Name, Action Does)>(6);
        if(around.Cuffs.Mine.Length > 0) { does.Add(("Take the cuffs off", around.Cuffs.TakeOff)); does.Add((around.Cuffs.Behind ? "Hands in front" : "Hands behind", around.Cuffs.Turn)); }
        if(around.Rides.Mine.Length > 0) does.Add(("Get off", around.Rides.GetOff));
        if(around.Seats.Mine.Length > 0) { does.Add(("Get up", around.Seats.GetUp)); if(around.Poses.Several) does.Add(("Sit another way", SitsOtherwise)); if(around.Seats.Shared) does.Add(("Move over", around.Seats.MoveOver)); }
        var view = GameRoom.Now; var k = UiScale * BubbleUsual; Games.Cards.Buttons.OverNone();
        ImGui.SetNextWindowPos(view.From); ImGui.SetNextWindowSize(view.Whole); ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero); ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoInputs;
        try { if(ImGui.Begin("##slappyaround", flags)) {
            var draw = ImGui.GetWindowDrawList(); var all = -8 * k; foreach(var (name, _) in does) all += Wide(name, k) + 8 * k;
            // (under a game's own bar, if there's a game on as well)
            var at = new Vector2(view.Pos.X + (view.Size.X - all) / 2, view.Pos.Y + (Games.Cards.cardMine.Length + Games.Boards.boardMine.Length + Games.Pool.poolMine.Length > 0 ? 130 : 46) * k);
            foreach(var (name, act) in does) { var wide = Wide(name, k); if(Games.Cards.Buttons.CardPill(draw, name, at + new Vector2(wide / 2, 0), wide, k, shown, true, CardHud.CardWhite, 13, 27)) { act(); break; } at.X += wide + 8 * k; }
        } } finally { ImGui.End(); ImGui.PopStyleVar(2); }
        if(Games.Cards.Buttons.cardOver) ImGui.SetNextFrameWantCaptureMouse(true);
    }
    // (not a lambda in there: it would leave something behind every frame, with nothing on the screen)
    private void SitsOtherwise() => Games.Around.Poses.Next();
    private static float Wide(string name, float k) => GamePanels.Wide(name, 13 * k) + 30 * k;
}
