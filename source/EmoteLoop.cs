using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace GrabbySlappy;

/// <summary>What an emote plays with all of the body, and whether it goes on till they do something else (a dance) or is over by itself (a wave).</summary>
internal readonly record struct EmoteLoop(ushort Plays, bool GoesOn) {
    /// <summary>One that sits or lays them down, or gets them up from that by the game's own: they'd be off what they're on.</summary>
    internal static bool Settles(uint emote) => emote is >= 50 and <= 53 or 88 or 89;
    /// <summary>Those that go on, by their row of EmoteMode: what the game says somebody's in.</summary>
    internal static IReadOnlyDictionary<byte, EmoteLoop> Going(IReadOnlyDictionary<uint, EmoteLoop> all) {
        var going = new Dictionary<byte, EmoteLoop>();
        try { foreach(var row in Data.GetExcelSheet<Lumina.Excel.Sheets.EmoteMode>()) if(row.RowId is > 0 and <= byte.MaxValue && all.TryGetValue(row.StartEmote.RowId, out var one) && one.GoesOn) going[(byte)row.RowId] = one; }
        catch(Exception ex) { Log.Warning(ex, "[seats] the going-on emotes couldn't be read"); }
        return going;
    }
    /// <summary>Every one that moves all of them. Not the ways of sitting and lying down: those they have already.</summary>
    internal static IReadOnlyDictionary<uint, EmoteLoop> All() {
        var all = new Dictionary<uint, EmoteLoop>();
        try {
            foreach(var row in Data.GetExcelSheet<Lumina.Excel.Sheets.Emote>()) {
                if(row.ActionTimeline.Count == 0 || row.ActionTimeline[0].ValueNullable is not { } plays || plays.RowId is 0 or > ushort.MaxValue || plays.Stance != 0) continue;
                var mode = row.EmoteMode.RowId == 0 ? 0 : row.EmoteMode.ValueNullable?.ConditionMode ?? 0;
                if(mode == (byte)CharacterModes.InPositionLoop || plays.Key.ExtractText().Contains("pose", StringComparison.Ordinal)) continue;
                all[row.RowId] = new((ushort)plays.RowId, mode != 0);
            }
        } catch(Exception ex) { Log.Warning(ex, "[seats] the emotes couldn't be read"); }
        return all;
    }
}

/// <summary>An emote somebody who's sat is doing: till when.</summary>
internal sealed class EmoteRun(EmoteLoop does, double since) {
    internal EmoteLoop Does { get; } = does;
    private const double Most = 90, Untold = 6, Stood = .25;   // (seconds: longer than any; where it's got can't be read; not a step further, so it's at its end)
    private float last; private double lastAt = since; private bool looped;

    /// <summary>Looked at every frame. False: it's over - played to its end, or whoever does it has stopped.</summary>
    /// <param name="at">How far their base animation has got.</param>
    /// <param name="inLoop">The game has them in an emote that goes on.</param>
    internal bool GoesOn(double now, float at, bool inLoop) {
        var age = now - since;
        if(Does.GoesOn) { looped |= inLoop; return inLoop || !looped && age < 3; }
        // (as their base animation it would begin again: that's its end. Or it stands still there. While it's faded in the one before is still counted)
        if(age < .4) { (last, lastAt) = (0, now); return true; }
        if(at > last) (last, lastAt) = (at, now); if(last <= 0) return age < Untold;
        return !(age > .6 && at < last * .5f || now - lastAt > Stood || age > Most);
    }
}
