using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace GrabbySlappy;

/// <summary>The screen while a game's on: its middle, and the game's own bars out of the way.</summary>
// (what's ours stays within the middle sixteen by nine of it, however wide it is. The chat's never gone)
internal sealed class GameScreen(Settings config, Phone phone) {
    /// <summary>The middle of the screen, sixteen by nine at most.</summary>
    internal static (Vector2 Min, Vector2 Size) Area(Vector2 at, Vector2 size) { var wide = MathF.Min(size.X, size.Y * 16 / 9f); return (new(at.X + (size.X - wide) / 2, at.Y), new(wide, size.Y)); }

    // (health and such, targets, what's cast, hot bars, the list of duties, the map, the party, enemies, money, gauges. Not the chat, nor the main menu and the server's line, nor windows you've opened, nor names over heads)
    internal static readonly string[] Bars = {
        "_ParameterWidget", "_TargetInfo", "_TargetInfoMainTarget", "_TargetInfoBuffDebuff", "_TargetInfoCastBar", "_FocusTargetInfo", "_CastBar", "_LimitBreak", "_Status", "_StatusCustom0", "_StatusCustom1", "_StatusCustom2", "_StatusCustom3", "_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04",
        "_ActionBar05", "_ActionBar06", "_ActionBar07", "_ActionBar08", "_ActionBar09", "_ActionBarEx", "_ActionCross", "_ActionDoubleCrossL", "_ActionDoubleCrossR", "_PartyList", "_AllianceList1", "_AllianceList2", "_EnemyList", "_Exp", "_ToDoList", "ScenarioTree", "_NaviMap", "_BagWidget", "_Money",
    };
    private readonly HashSet<string> gone = new();
    // (the list of duties puts itself back every time anything on it changes, a clock say: seen through as well)
    private const string Duties = "_ToDoList";
    private byte? dutiesWere;

    /// <summary>(The UI, every frame) out of the way while you're at one, back as you're not. Only what was there is brought back.</summary>
    internal unsafe void Step(bool playing) {
        var away = playing && config.RpGameHidesHud && config.Enabled && !phone.IsOut && !Client.IsGPosing && !GameGui.GameUiHidden; if(!away) { if(gone.Count > 0 || dutiesWere != null) Back(); return; }
        foreach(var name in Bars) { var root = Bar(name); if(root == null || !root->IsVisible()) continue; root->ToggleVisibility(false); gone.Add(name); }
        var duties = Bar(Duties); if(duties != null && duties->Color.A != 0) { dutiesWere ??= duties->Color.A; duties->Color.A = 0; }
    }
    internal unsafe void Back() { foreach(var name in gone) { var root = Bar(name); if(root != null && !root->IsVisible()) root->ToggleVisibility(true); } gone.Clear(); if(dutiesWere is { } was) { var duties = Bar(Duties); if(duties != null) duties->Color.A = was; dutiesWere = null; } }
    internal static unsafe AtkResNode* Bar(string name) { var addon = GameGui.GetAddonByName<AtkUnitBase>(name); return addon == null || !addon->IsReady ? null : addon->RootNode; }
}
