using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace GrabbySlappy;

/// <summary>The table of actors at the top of the DPS window: who's here, their presets, their parts in a scene, and whom to edit or target.</summary>
internal sealed class ActorStrip(Settings config, ActorSettings actorSettings, Actors ownActors, DpsActors dpsActors, PosedDps posedDps,
    GposeLinks links, PresetMemory dpsPresets, PresetMemory holePresets, SceneRoles roles, ActorRowControls controls, Func<float, string, bool> speedSlider,
    ActorSpawnMenu spawnMenu, Action save) {
    private const int RowsShown = 8;   // (more than that: the table scrolls - a crowded GPose has dozens)
    private static readonly Vector4 Pink = new(1f, 0.55f, 0.78f, 1f);
    private int sceneAction;
    private bool open;                 // (out of GPose: the table asked for, in place of give and receive)
    private nint opened;               // (the actor whose row is opened - 0: none)

    private static bool GposeOnly(int type) => type is >= 2 and <= 5;   // (carried, hand in hand, leashed: nothing does them out of GPose)
    private static float RowHeight => 36f * Look.Scale;
    private static float CardUnder => ActorRowControls.Height + 16f * Look.Scale;   // (what an opened row's tile goes on down by)

    // (the columns, left to right: where each starts, from the table's left)
    private readonly record struct Columns(float Name, float Preset, float Role, float Action, float Dps, float Holes, float RoleAt, float Edit, float Target);

    private static Columns Layout(float width) {
        var scale = Look.Scale;
        float name = 140f * scale, role = 90f * scale, action = 34f * scale, gap = 4f * scale, actionGap = 8f * scale;
        var preset = MathF.Max(54f * scale, (width - 6f * scale * 2 - name - role - action * 2 - gap * 3 - actionGap * 2 - 8f * scale) / 2f);
        var dps = name + gap;
        var holes = dps + preset + gap;
        var roleAt = holes + preset + gap;
        var edit = roleAt + role + actionGap;
        return new(name, preset, role, action, dps, holes, roleAt, edit, edit + action + actionGap);
    }

    // (by itself in GPose, and for a Lalafell, who has no give and receive to go back to - else when asked for)
    private bool Fixed => Client.IsGPosing || SelfLalafell;
    private bool Shown => open || Fixed;

    /// <summary>(The table up) its title row, and how far along it is taken: the panel's Toys, Align and heart go after
    /// that. None: the table's put away, and the panel has its give and receive.</summary>
    internal (Vector2 At, float Taken)? Top { get; private set; }

    /// <summary>(The DPS window, over everything else in it)</summary>
    internal void Draw(float width) {
        spawnMenu.DrawDialogs();   // (the file picker and the presets' window: also once the table's put away)
        Top = null;
        if(!Shown) return;
        DrawTitle();
        var there = There();
        var lalafell = SelfLalafell;   // (a Lalafell: the actors themselves, nothing of a DPS)
        if(!lalafell) roles.Update(there);
        DrawTable(width, there, lalafell);
        if(!lalafell && there.Count > 0) DrawScene(width, there.Count);
        DrawSaid();
        ImGui.Separator();
    }

    // (those a DPS can go between: in GPose all there - out of it you, your actors and other plugins')
    private List<(nint Address, string Name)> There() {
        var there = dpsActors.DpsPoseActors();
        if(!Client.IsGPosing && Objects.LocalPlayer?.Address is { } me) there.Insert(0, (me, dpsActors.GposeActorName(me)));
        return there;
    }

    /// <summary>(At the cursor) the actors' button: puts the table up, or away again - its name, too, while it's up.
    /// Not there while the table's up by itself.</summary>
    internal void Button(float height) {
        var word = Shown ? "ACTORS" : null;
        var size = new Vector2(word == null ? height : ImGui.CalcTextSize(word).X + 40f * Look.Scale, height);
        var controlling = ownActors.ControlOn;   // (their grabs are the mouse's: said even with the table put away)
        if(Look.ActionButton("##actorsview", FontAwesomeIcon.Users, word, size, false, controlling ? Look.Coral : Pink, Look.TileBg)) open = !open;
        if(!ImGui.IsItemHovered()) return;
        var about = "Extra characters beside you, visible only to you.\nSelect one to edit its settings; give out scene roles under the table.";
        PluginTip.Show(controlling ? "CONTROLLING ACTOR!" : null, about, (open ? "Back to Give / Receive" : "Show your actors", "LMB"));
    }

    // (one row: the actors' button, where it can put the table away, and "+ Add actor" - the rest of it is the panel's,
    // for Toys, Align and the heart)
    private void DrawTitle() {
        const string add = "+ Add actor";
        var height = ImGui.GetFrameHeight() + 2 * Look.Scale;
        var size = new Vector2(MathF.Max(88f * Look.Scale, ImGui.CalcTextSize(add).X + 24f * Look.Scale), height);
        var at = ImGui.GetCursorScreenPos();
        if(!Fixed) {
            Button(height);
            ImGui.SameLine();
        }
        ImGui.BeginDisabled(ownActors.Full);
        if(Look.ActionButton("##actorsstripaddbutton", null, add, size, false, Look.Coral, Look.TileBg)) {
            spawnMenu.Opening();
            ImGui.OpenPopup("##actorsstripadd");
        }
        ImGui.EndDisabled();
        Top = (at, ImGui.GetItemRectMax().X - at.X);
        if(!PluginTip.BeginPopup("##actorsstripadd")) return;
        spawnMenu.Draw();
        PluginTip.EndPopup();
    }

    private void DrawTable(float width, List<(nint Address, string Name)> there, bool lalafell) {
        var scale = Look.Scale;
        // (and any of yours a DPS can't have: a Lalafell, or not drawn yet - still to be posed or removed)
        var rows = new List<(nint Address, string Name)>(there);
        if(!Client.IsGPosing) foreach(var a in ownActors.All) if(!rows.Exists(row => row.Address == a.Address)) rows.Add((a.Address, a.Label));
        if(ownActors.OfMine(opened) == null || !rows.Exists(row => row.Address == opened)) opened = 0;
        var shown = Math.Min(rows.Count, RowsShown);
        var inside = rows.Count > shown ? width - ImGui.GetStyle().ScrollbarSize : width;
        var at = Layout(inside);
        var pad = 6f * scale;
        nint gone = 0;
        if(ImGui.BeginChild("##actorsstrip", new Vector2(width, shown * RowHeight + RowHeight / 2 + (opened != 0 ? CardUnder : 0f)), false)) {
            var top = ImGui.GetCursorScreenPos();
            void Header(string text, float x) { ImGui.SetCursorScreenPos(new Vector2(top.X + pad + x, top.Y)); ImGui.TextDisabled(text); }
            Header("Actor", 0);
            if(!lalafell) {
                Header("DPS", at.Dps);
                Header("Holes", at.Holes);
                Header("Role", at.RoleAt);
                Header("Edit", at.Edit + 2f * scale);
            }
            Header("Target", at.Target - 2f * scale);
            ImGui.SetCursorScreenPos(new Vector2(top.X, top.Y + RowHeight / 2));
            var hand = there.Count > 1 && GposeActions.PoseActions[sceneAction].Type == 1;   // (with a hand, one can be both)
            foreach(var (address, name) in rows) {
                var rowAt = ImGui.GetCursorScreenPos();
                var plain = lalafell || !there.Exists(row => row.Address == address);
                var size = new Vector2(inside - pad, RowHeight - 3f * scale);
                var ours = opened == address ? ownActors.OfMine(address) : null;
                var under = ours != null ? CardUnder : 0f;
                ImGui.PushID(address.ToString());
                DrawRow(rowAt, size, under, at, address, name, hand, plain);
                if(ours != null) {
                    ImGui.SetCursorScreenPos(rowAt + new Vector2(10f * scale, size.Y + 8f * scale));
                    if(controls.Draw(ours, size.X - 20f * scale)) gone = address;
                }
                ImGui.PopID();
                ImGui.SetCursorScreenPos(rowAt + new Vector2(0, RowHeight + under));
            }
        }
        ImGui.EndChild();
        if(gone != 0) ownActors.Remove(gone);
    }

    private void DrawRow(Vector2 rowAt, Vector2 size, float under, Columns at, nint address, string name, bool mayBeBoth, bool plain) {
        var scale = Look.Scale;
        var pad = 6f * scale;
        var its = actorSettings.EditedAs(address);   // (yours are edited as 0 - your row's address isn't)
        var selected = its == actorSettings.EditedActor;
        var draw = ImGui.GetWindowDrawList();
        // (opened, the row's own tile goes on down into the card: one shape, a line between them)
        var tile = size + new Vector2(0, under);
        draw.AddRectFilled(rowAt, rowAt + tile, ImGui.GetColorU32(Look.TileBg / 2), 8f * scale);
        if(under > 0) draw.AddLine(rowAt + new Vector2(pad, size.Y), rowAt + new Vector2(size.X - pad, size.Y), ImGui.GetColorU32(Look.TileBg), scale);
        if(selected || under > 0) draw.AddRect(rowAt, rowAt + tile, ImGui.GetColorU32(selected ? Pink : Look.TileBg), 8f * scale, ImDrawFlags.None, 1.2f * scale);

        // (the whole row picks them - what's on it takes its own clicks first)
        ImGui.SetCursorScreenPos(rowAt);
        if(ImGui.InvisibleButton("##actorselect", size)) Edit(its);
        ImGui.SetItemAllowOverlap();
        var colour = ImGui.IsItemHovered() || selected ? Look.White : Look.Soft;
        var arrow = 16f * scale;
        // (yours only open: what they can be told is under the row - and they're picked, as their Actor Controls need)
        if(ownActors.OfMine(address) is { } ours) {
            ImGui.SetCursorScreenPos(rowAt);
            if(ImGui.InvisibleButton("##actoropen", new Vector2(pad + arrow, size.Y))) {
                opened = opened == address ? 0 : address;
                if(opened != 0) Edit(its);
            }
            var hovered = ImGui.IsItemHovered();
            Look.IconText(draw, rowAt + new Vector2(pad + arrow / 2 - 2f * scale, size.Y / 2),
                opened == address ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight, hovered ? Look.White : Look.Muted, 0.75f);
            if(hovered) PluginTip.Action(opened == address ? "Close" : "Animation, offset, and remove", "LMB");
            if(ours is { Look: { Stage: 1, FromYou: false } }) name += " (loading...)";
        }
        draw.AddText(rowAt + new Vector2(pad + arrow, (size.Y - ImGui.GetTextLineHeight()) / 2), ImGui.GetColorU32(colour), Clip(name, at.Name - arrow));

        if(!plain) DrawChoices(rowAt, at, address, its, selected, mayBeBoth);

        ImGui.SetCursorScreenPos(rowAt + new Vector2(pad + at.Target, 5f * scale));
        var posing = Client.IsGPosing;
        if(Look.ActionButton("##actortargetbutton", FontAwesomeIcon.Crosshairs, null, new Vector2(at.Action, 24f * scale), false, Look.Sky, Look.TileBg)) {
            if(posing) dpsActors.DpsPoseTarget(address); else ownActors.Target(address);
        }
        if(ImGui.IsItemHovered()) PluginTip.Action(posing ? "Make this actor the GPose target" : "Target this actor", "LMB");
    }

    private void DrawChoices(Vector2 rowAt, Columns at, nint address, nint its, bool selected, bool mayBeBoth) {
        var scale = Look.Scale;
        var pad = 6f * scale;
        var dps = dpsPresets.Active(its);
        var holes = holePresets.Active(its);
        ImGui.SetCursorScreenPos(rowAt + new Vector2(pad + at.Dps, 5f * scale));
        ImGui.PushID("dps");
        if(Look.Pill(Clip(dps.Length > 0 ? dps : "none", at.Preset), dps.Length > 0 ? Look.White : Look.Coral, dps.Length > 0 ? Look.DpsPinkLit : null, 24f * scale)) Edit(its);
        ImGui.PopID();
        ImGui.SetCursorScreenPos(rowAt + new Vector2(pad + at.Holes, 5f * scale));
        ImGui.PushID("holes");
        if(Look.Pill(Clip(holes.Length > 0 ? holes : "none", at.Preset), Look.Amber, holes.Length > 0 ? Look.TileBg : null, 24f * scale)) Edit(its);
        ImGui.PopID();

        ImGui.SetCursorScreenPos(rowAt + new Vector2(pad + at.RoleAt, 5f * scale));
        DrawRole(address, at.Role, mayBeBoth);

        ImGui.SetCursorScreenPos(rowAt + new Vector2(pad + at.Edit, 5f * scale));
        if(Look.ActionButton("##actoreditbutton", FontAwesomeIcon.Edit, null, new Vector2(at.Action, 24f * scale), selected, Look.Violet, Look.VioletLit)) Edit(its);
        if(ImGui.IsItemHovered()) PluginTip.Action("Edit this actor's settings", "LMB");
    }

    // (their settings shown - your target stays as it is; out of GPose an actor's also the one your mouse goes to, if ticked)
    private void Edit(nint its) {
        if(Client.IsGPosing) actorSettings.Edit(its);
        else ownActors.Select(its);
    }

    private void DrawRole(nint address, float width, bool mayBeBoth) {
        var role = roles.Of(address);
        ImGui.SetNextItemWidth(width);
        if(!ImGui.BeginCombo("##actorrole", role.ToString())) return;
        void Choice(SceneRoles.Part part) { if(ImGui.Selectable(part.ToString(), part == role)) roles.Pick(address, part); }
        Choice(SceneRoles.Part.None);
        Choice(SceneRoles.Part.Giver);
        Choice(SceneRoles.Part.Receiver);
        if(mayBeBoth) Choice(SceneRoles.Part.Both);
        ImGui.EndCombo();
    }

    // (under the table: what the giver does with the receiver, added - and everything posed, cleared and sped up)
    private void DrawScene(float width, int actors) {
        var scale = Look.Scale;
        var posing = Client.IsGPosing;
        var actions = GposeActions.PoseActions;
        sceneAction = Math.Clamp(sceneAction, 0, actions.Length - 1);
        if(!posing && GposeOnly(actions[sceneAction].Type)) sceneAction = 0;
        ImGui.SetNextItemWidth(MathF.Min(120f * scale, width * 0.3f));
        if(ImGui.BeginCombo("##actorsstripaction", actions[sceneAction].Label)) {
            for(var i = 0; i < actions.Length; i++) {
                if(!posing && GposeOnly(actions[i].Type)) continue;
                if(i > 0 && GposeOnly(actions[i].Type) && actions[i - 1].Type is < 2 or 6) { ImGui.Separator(); ImGui.TextDisabled("Other"); }
                if(ImGui.Selectable($"{actions[i].Label}##actorsstripaction{i}", i == sceneAction)) sceneAction = i;
            }
            ImGui.EndCombo();
        }
        ImGui.SameLine();
        var (giver, receiver) = (roles.Giver, roles.Receiver);
        var valid = giver != 0 && receiver != 0 && (giver != receiver || actions[sceneAction].Type == 1);
        ImGui.BeginDisabled(!valid);
        if(ImGui.Button("Add to scene##actorsstrip")) {
            if(!config.DpsOn && actions[sceneAction].Type is 0 or 1 or 6) { config.DpsOn = true; save(); }   // (a DPS only)
            roles.Used();
            links.AddSceneLink(giver, receiver, sceneAction);
        }
        ImGui.EndDisabled();
        ImGui.SameLine();
        if(Look.ActionButton("##actorsstripclear", null, "Clear", new Vector2(52f * scale, ImGui.GetFrameHeight()), false, Look.Coral, Look.TileBg)) posedDps.Clear();
        if(actors >= 2) speedSlider(width, "How fast every DPS posed here goes");
    }

    // (the warning while the mouse is an actor's - then what there is to say of the one picked, else of the last spawn
    // that didn't come off)
    private void DrawSaid() {
        if(ownActors.ControlOn) ImGui.TextColored(new Vector4(1f, 0.25f, 0.25f, 1f), "CONTROLLING ACTOR!");
        var said = ownActors.OfMine(actorSettings.EditedActor)?.Note is { Length: > 0 } note ? note : ownActors.Said;
        if(said.Length == 0) return;
        ImGui.PushTextWrapPos(0f);
        ImGui.TextDisabled(said);
        ImGui.PopTextWrapPos();
    }

    // (a name cut short where it would run well past its column)
    private static string Clip(string text, float width) {
        if(ImGui.CalcTextSize(text).X <= width * 2f) return text;
        while(text.Length > 8 && ImGui.CalcTextSize(text + "...").X > width * 2f) text = text[..^4];
        return text + "...";
    }
}
