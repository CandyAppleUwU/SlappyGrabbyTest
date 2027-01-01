using System;
using System.Collections.Generic;
using System.Text.Json;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>The ways the game has of sitting on a chair or on the floor: which each of them sits by, at whatever of ours.</summary>
internal sealed class SitPoses(GameParts parts, GameHub games) : Game(parts, games) {
    private const int Most = 9, Ways = 19;             // (of one sort; all of them that are told apart)
    private ushort[]? chair, floor;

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
    /// <summary>The same on a seat of ours: the ways to sit on the ground come after those for a chair, and are done up there as they are.</summary>
    internal (ushort Plays, bool Ground) On(nint who) { var after = Which(who) - Of(false).Length; return after >= 0 && after < Of(true).Length ? (Of(true)[after], true) : (For(who, false), false); }
    private int Which(nint who) {
        if(SelfActor()?.Address == who) return Math.Clamp(config.RpSitPose, 0, Ways);
        foreach(var pair in pairs.All) if(pair.Owner == who) return pair.Games.Around.SitPose;
        return 0;
    }
    /// <summary>The next of them. (On a seat of ours those on the ground too)</summary>
    internal void Next() { config.RpSitPose = (config.RpSitPose + 1) % Math.Max(1, All); Save(); }
    private int All => Many + (Games.Around.Seats.Yours is { P.Rig.Garden: not { Lounges: true } } || Games.Around.Tables.You ? Grounds : 0);
    /// <summary>How many there are on a chair, which one's yours; that one from now on.</summary>
    internal int Many => Of(false).Length;
    internal int Mine { get => config.RpSitPose < Many + Grounds ? config.RpSitPose : Many is > 0 and var n ? config.RpSitPose % n : 0; set { config.RpSitPose = Math.Clamp(value, 0, Ways); Save(); } }
    /// <summary>...and on the ground: their numbers go on from there.</summary>
    internal int Grounds => Of(true).Length;
    /// <summary>There's more than one way to.</summary>
    internal bool Several => Of(false).Length > 1;
    /// <summary>In the menu of whatever you're sat at.</summary>
    internal void Menu() { var n = Math.Max(1, All); if(n > 1 && ImGui.Selectable($"Sit another way ({config.RpSitPose % n + 1} of {n})")) Next(); }

    internal string Say(bool sat) => sat && config.RpSitPose > 0 ? $",\"sitp\":{Math.Clamp(config.RpSitPose, 0, Ways)}" : string.Empty;
    internal static int Hear(JsonElement d) => d.Says("sitp", out var v) && v.NumInt32(out var n) ? Math.Clamp(n, 0, Ways) : 0;
}
