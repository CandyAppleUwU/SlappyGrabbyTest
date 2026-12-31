using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace GrabbySlappy;

/// <summary>What's in the card under an opened row of the actors' table, for an actor of your own: what it does, where it stands, its removal.</summary>
internal sealed class ActorRowControls(Actors ownActors, Crouching crouching, HandModes handModes) {
    /// <summary>How tall it comes out: a row of buttons over three of fields.</summary>
    internal static float Height => ImGui.GetFrameHeight() * 4 + 20f * Look.Scale;

    /// <summary>(Where the cursor is, that wide) true: asked to be removed.</summary>
    internal bool Draw(ActorOne actor, float width) {
        var at = ImGui.GetCursorScreenPos();
        // (as the DPS window itself: rounded, the tiles' colours)
        Look.DpsComboStyle(true);
        try {
            var removed = DrawButtons(actor, at, width);
            DrawFields(actor, at + new Vector2(0, ImGui.GetFrameHeight() + 10f * Look.Scale), width);
            return removed;
        } finally { Look.DpsComboStyle(false); }
    }

    private static float ButtonWidth(string text) => ImGui.CalcTextSize(text).X + 40f * Look.Scale;

    private static bool Button(string id, FontAwesomeIcon icon, string text, bool lit, Vector4 accent) =>
        Look.ActionButton(id, icon, text, new Vector2(ButtonWidth(text), ImGui.GetFrameHeight()), lit, accent, lit ? Look.VioletLit : Look.TileBg);

    private bool DrawButtons(ActorOne actor, Vector2 at, float width) {
        var gap = 6f * Look.Scale;
        ImGui.SetCursorScreenPos(at);
        // (your animation, as you are now - kept till it's let go; you targeted - its head on you)
        var copying = actor.Anim != 0;
        if(Button("##actoranim", FontAwesomeIcon.Running, copying ? "Free Anim" : "Set Anim", copying, Look.Violet)) ownActors.SetAnimation(actor, !copying);
        if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) PluginTip.Action(copying ? "Restore original animation" : "Keep actor in your current animation");
        ImGui.SameLine(0, gap);
        var looking = actor.TargetsYou;
        if(Button("##actorlook", FontAwesomeIcon.Eye, looking ? "Untarget you" : "Target you", looking, Look.Sky)) ownActors.TargetYou(actor, !looking);
        if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) PluginTip.Action(looking ? "Stop tracking you" : "Follow you with head and eyes");
        // (a clone of you stays as you were when it was made - made you again, as you are now, only when asked)
        if(actor.Look is { FromYou: true } look) {
            ImGui.SameLine(0, gap);
            ImGui.BeginDisabled(look.Stage != 3);
            if(Button("##actorupdate", FontAwesomeIcon.SyncAlt, "Update Look", false, Look.Amber)) ownActors.RenewLook(actor);
            ImGui.EndDisabled();
            if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) PluginTip.Text("Copy your current appearance onto this clone.\nOtherwise it keeps the look it was spawned with.");
        }
        // (at the far end, away from the rest)
        ImGui.SetCursorScreenPos(at + new Vector2(width - ButtonWidth("Remove"), 0));
        return Button("##actorremove", FontAwesomeIcon.TrashAlt, "Remove", false, Look.Coral);
    }

    // (two columns of a name and its field - the names as wide as their column's longest, so the fields line up.
    // Where it stands: moved a little from there, not while it's led - that puts it back)
    private void DrawFields(ActorOne actor, Vector2 at, float width) {
        var scale = Look.Scale;
        var between = 18f * scale;
        var column = (width - between) / 2;
        var second = column + between;
        var leftName = ImGui.CalcTextSize("Left / right").X + 10f * scale;
        var rightName = ImGui.CalcTextSize("Actor Controls").X + 10f * scale;
        var step = ImGui.GetFrameHeight() + 5f * scale;
        // (the name written, the cursor left where its field goes, as wide as the rest of the column)
        void Cell(string name, bool right, int row) {
            var (x, named) = right ? (second, rightName) : (0f, leftName);
            ImGui.SetCursorScreenPos(at + new Vector2(x, row * step));
            ImGui.AlignTextToFramePadding();
            ImGui.TextDisabled(name);
            ImGui.SetCursorScreenPos(at + new Vector2(x + named, row * step));
            ImGui.SetNextItemWidth(column - named);
        }
        void Drag(string name, string id, ref float value, float speed, string format, bool right, int row) {
            Cell(name, right, row);
            ImGui.DragFloat($"##{id}", ref value, speed, 0f, 0f, format);
            if(ImGui.IsItemClicked(ImGuiMouseButton.Right)) value = 0f;
            if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) PluginTip.Show(null, "Moves the actor where it stands.\nResets if you hold its hand, leash, or carry it.", ("Reset", "RMB"));
        }
        var ledNow = ownActors.Led(actor.Address);
        var by = actor.Offset;
        var turn = actor.Turn;
        ImGui.BeginDisabled(ledNow);
        Drag("Down / up", "actory", ref by.Y, 0.1f, "%.1f cm", false, 0);
        Drag("Back / forward", "actorz", ref by.Z, 0.1f, "%.1f cm", true, 0);
        Drag("Left / right", "actorx", ref by.X, 0.1f, "%.1f cm", false, 1);
        Drag("Turn", "actorturn", ref turn, 0.2f, "%.1f deg", true, 1);
        // (how far down - as the crouch key and wheel take you: knees bent, on the knees, sat back on the heels)
        var down = crouching.LevelOf(actor) / Crouching.Most * 100f;
        Cell("Crouch", false, 2);
        // (only when moved here: risen on the knees - the wheel's - is past the slider's end, and stays as it is)
        var crouchMoved = ImGui.SliderFloat("##actorcrouch", ref down, 0f, 100f, "%.0f%%");
        if(ImGui.IsItemClicked(ImGuiMouseButton.Right)) { down = 0f; crouchMoved = true; }
        if(ImGui.IsItemHovered()) PluginTip.Action("Return to standing", "RMB");
        if(!ledNow) {
            if(crouchMoved) crouching.Set(actor.Address, Math.Clamp(down, 0f, 100f) / 100f * Crouching.Most);
            ownActors.SetOffset(actor, by, turn);
        }
        ImGui.EndDisabled();
        if(Client.IsGPosing) return;   // (GPose: the one posed as is the one controlled - nothing to tick)
        // (the mouse's grabs, slaps and kisses: this actor's, while it's picked - off unless ticked)
        Cell("Actor Controls", true, 2);
        var theirHands = actor.HandsOn;
        if(UiToggle("##actorcontrols", ref theirHands)) {
            ownActors.SetControls(actor, theirHands, handModes.Locked);
            if(theirHands) ownActors.Select(actor.Address);
        }
        if(ImGui.IsItemHovered()) PluginTip.Text("While selected, mouse grabs, slaps, kisses, and climax heart actions\n(Cum, Aimed cum, Clean up, Push out) control this actor instead of you.\nYour own hands stay as they are. Visible only on your screen.");
    }
}
