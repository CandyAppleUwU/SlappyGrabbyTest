using System;
using System.Collections.Generic;
using System.Text.Json;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>The ways the game has of sitting on a chair or on the floor: which each of them sits by, at whatever of ours. Change pose changes yours, as it does on the game's own chairs.</summary>
internal sealed class SitPoses(GameParts parts, GameHub games) : Game(parts, games) {
    private const int Most = 9;
    private ushort[]? chair, floor;
    private int was = -1;                                  // (which of the game's own it was at: another one, and you've pressed for it)
    private double changedAt = -9;

    private ushort[] Of(bool ground) {
        if((ground ? floor : chair) is { } known) return known;
        var keys = new List<string>(ground ? CardBodies.CardFloorKeys[..1] : CardBodies.CardChairKeys[..1]);
        for(var i = 1; i < Most; i++) keys.Add($"emote/{(ground ? 'j' : 's')}_pose0{i}_loop");
        var found = new List<ushort>();
        foreach(var name in keys) foreach(var (id, key) in its.Timelines.TimelineNames()) if(id <= ushort.MaxValue && string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) { found.Add((ushort)id); break; }
        if(LoggingOn) Log.Warning($"[seats] {found.Count} ways to sit {(ground ? "on the floor" : "on a chair")}");
        return ground ? floor = found.ToArray() : chair = found.ToArray();
    }

    /// <summary>The game's animation they sit by now. 0: it has none (they're sat by their bones alone).</summary>
    internal ushort For(nint who, bool ground) {
        var all = Of(ground); if(all.Length == 0) return 0;
        return all[Which(who) % all.Length];
    }
    private int Which(nint who) {
        if(SelfActor()?.Address == who) return Math.Clamp(config.RpSitPose, 0, Most);
        foreach(var pair in pairs.All) if(pair.Owner == who) return pair.Games.Around.SitPose;
        return 0;
    }
    /// <summary>The next of them.</summary>
    internal void Next(bool ground = false) { config.RpSitPose = (config.RpSitPose + 1) % Math.Max(1, Of(ground).Length); changedAt = RpClock; Save(); }
    /// <summary>In the menu of whatever you're sat at.</summary>
    internal void Menu() { var n = Of(false).Length; if(n > 1 && ImGui.Selectable($"Sit another way ({config.RpSitPose % n + 1} of {n})")) Next(); }

    /// <summary>(The UI, every frame) your Change pose: sat on something of ours the game thinks you stand, and has you stand another way. That's taken as another way to sit.</summary>
    internal void Step(bool sat) {
        if(!sat || SelfActor() is not { } me) { was = -1; return; }
        var now = BodyState.ChangePose(me.Address); if(now < 0) return;
        if(was >= 0 && now != was && RpClock - changedAt > .25) Next();
        was = now;
    }

    internal string Say(bool sat) => sat && config.RpSitPose > 0 ? $",\"sitp\":{Math.Clamp(config.RpSitPose, 0, Most)}" : string.Empty;
    internal static int Hear(JsonElement d) => d.TryGetProperty("sitp", out var v) && v.NumInt32(out var n) ? Math.Clamp(n, 0, Most) : 0;
}
