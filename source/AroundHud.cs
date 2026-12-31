using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>What there's to do about what has all of you, at the top of the screen for as long as it does: off a ride, up from a seat, out of handcuffs.</summary>
internal sealed class AroundHud(GameParts parts, GameHub games) : Game(parts, games) {
    private float shown;
    private readonly SeatPanel seat = new();
    private readonly SeatPoseMenu poses = new();
    private readonly CuffHandle cuffs = new(parts, games);

    /// <summary>(The UI, every frame)</summary>
    internal void Draw() {
        var around = Games.Around; var any = around.Cuffs.Mine.Length + around.Rides.Mine.Length + around.Seats.Mine.Length + around.Campfires.Mine.Length > 0 || around.Swimmers.You != null;
        if(!config.Enabled || !any && shown < .02f || GameGui.GameUiHidden || phone.IsOut || Client.IsGPosing || SelfActor() is null) { shown = 0; seat.Close(); return; }
        if(around.Seats.Mine.Length > 0) seat.Draw(around.Seats); else seat.Close();
        shown += ((any ? 1 : 0) - shown) * (1 - MathF.Exp(-Math.Clamp(ImGui.GetIO().DeltaTime, .0001f, .1f) * 10)); if(!any) return;
        cuffs.Draw();
        var does = new List<(string Name, Action Does)>(9);
        if(around.Cuffs.Mine.Length > 0) { does.Add(("Take the cuffs off", around.Cuffs.TakeOff)); does.Add((around.Cuffs.Behind ? "Hands in front" : "Hands behind", around.Cuffs.Turn)); if(around.Cuffs.Moved) does.Add(("Reset hands", around.Cuffs.Reset)); }
        if(around.Rides.Mine.Length > 0) does.Add(("Get off", around.Rides.GetOff));
        if(around.Seats.Mine.Length > 0) { Sat(does, around.Seats); }
        if(around.Swimmers.You is { } you) Swims(does, around.Swimmers, you);
        if(around.Campfires.Mine.Length > 0) { if(around.Campfires.How is { Length: > 0 } how) does.Add(($"Eat it: {how}", around.Campfires.Eat)); does.Add(("Put the stick away", around.Campfires.Leave)); }
        var view = GameRoom.Now; var k = UiScale * BubbleUsual; Games.Cards.Buttons.OverNone();
        ImGui.SetNextWindowPos(view.From); ImGui.SetNextWindowSize(view.Whole); ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero); ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoInputs;
        try { if(ImGui.Begin("##slappyaround", flags)) {
            var draw = ImGui.GetWindowDrawList(); var all = -8 * k; foreach(var (name, _) in does) all += Wide(name, k) + 8 * k;
            // (under a game's own bar, if there's a game on as well)
            var at = new Vector2(view.Pos.X + (view.Size.X - all) / 2, view.Pos.Y + (Games.Cards.cardMine.Length + Games.Boards.boardMine.Length + Games.Pool.poolMine.Length > 0 ? 130 : 46) * k);
            foreach(var (name, act) in does) { var wide = Wide(name, k); if(name == Pose) poses.Under(at + new Vector2(0, 19 * k)); if(Games.Cards.Buttons.CardPill(draw, name, at + new Vector2(wide / 2, 0), wide, k, shown, true, CardHud.CardWhite, 13, 27)) { act(); break; } at.X += wide + 8 * k; }
            if(around.Seats.Mine.Length > 0) poses.Draw(around.Seats, around.Poses); else if(around.Swimmers is { You: not null, Mine: SwimWay.Edge } swims) poses.Draw(around.Seats, around.Poses, swims.Side);
        } } finally { ImGui.End(); ImGui.PopStyleVar(2); }
        if(Games.Cards.Buttons.cardOver) ImGui.SetNextFrameWantCaptureMouse(true);
    }
    private void Sat(List<(string Name, Action Does)> does, Seats seats) {
        var on = seats.Yours; var wet = on is { P.Rig.Wet: > 0 }; does.Add((wet ? "Get out" : on is { P.Rig.Kind: "float" } ? "Get off" : "Get up", seats.GetUp)); if(on is { P.Rig.Garden.Lounges: true }) does.Add(("Lie another way", LiesOtherwise)); else does.Add((Pose, poses.Toggle));
        if(on is { P.Rig.Kind: "sauna" } && Saunas.Ladled(its)) does.Add(("Water on the stones", Ladles));
        if(seats.Shared) does.Add(("Move over", seats.MoveOver)); if(seats.Laps.Any) does.Add(("Sit on a lap", seats.Laps.Next));
        does.Add(("Adjust", seat.Toggle)); if(wet || on is { P.Rig.Kind: "sauna" or "dining" }) does.Add(("Options", Options));
    }
    private void Swims(List<(string Name, Action Does)> does, Swimmers swims, Swimmers.Swimmer you) {
        does.Add(("Get out", swims.GetOut)); if(swims.Mine != SwimWay.Edge) { does.Add((swims.Mine == SwimWay.Float ? "Swim again" : "Float on your back", Floats)); if(you.Tall) does.Add((swims.Mine == SwimWay.Stand ? "Swim when you move" : "Stay on your feet", Stands)); does.Add(("Splash", swims.Splash)); }
        if(swims.Mine == SwimWay.Edge) does.Add((Pose, poses.Toggle)); does.Add((swims.Mine == SwimWay.Edge ? "Into the water" : "Sit on the side", Edges)); does.Add(("Options", PoolOptions));
    }
    private void Be(SwimWay way) { var swims = Games.Around.Swimmers; swims.Mine = swims.Mine == way ? SwimWay.Swim : way; }
    private void Floats() => Be(SwimWay.Float); private void Stands() => Be(SwimWay.Stand); private void Edges() => Be(SwimWay.Edge);
    private void PoolOptions() { if(Games.Around.Swimmers.You is { } you) its.Handles.OpenFor(you.Pool); }
    private void Ladles() { if(Games.Around.Seats.Yours is { } on) Games.Around.Acts.Do(on, GardenAct.Ladle); }
    private void LiesOtherwise() => Games.Around.Poses.Next();
    private const string Pose = "Pose";
    /// <summary>What a right-click on it brings up: there's no clicking on it while you're in it.</summary>
    private void Options() { if(Games.Around.Seats.Yours is { } on) its.Handles.OpenFor(on.P.Id); }
    private static float Wide(string name, float k) => GamePanels.Wide(name, 13 * k) + 30 * k;
}
