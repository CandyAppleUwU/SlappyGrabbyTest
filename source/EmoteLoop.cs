using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace GrabbySlappy;

/// <summary>How somebody is on what they're on, as the game tells emotes apart by it.</summary>
internal enum EmoteSeat { Chair, Ground, Lying }
/// <summary>How an emote is done there: up on their feet for it; from the hips up, their legs as they sat; sat, all of it; or over the way they sit, that going on.</summary>
internal enum EmoteAs { Stands, HipsUp, Sat, Over }
/// <summary>One of the game's own versions of an emote for somebody who's sat, and which part of them it moves (0: all of them, 1: from the hips up, 3: on top of whatever they do). Plays 0: there is none.</summary>
internal readonly record struct EmoteSat(ushort Plays, byte Part);

/// <summary>What an emote plays with all of the body, and whether it goes on till they do something else (a dance) or is over by itself (a wave).</summary>
/// <param name="Chair">...done on a chair, on the ground, from the hips up whatever they do: the game's own, if it has one.</param>
/// <param name="Nods">It's their head only: their arms stay where they lie.</param>
internal readonly record struct EmoteLoop(ushort Plays, bool GoesOn, EmoteAs As = EmoteAs.Stands, byte Part = 0, EmoteSat Chair = default, EmoteSat Ground = default, EmoteSat Upper = default, bool Nods = false) {
    // (the game has none of these for somebody who's sat, but there's nothing in them for the legs: bow, beckon, blush, blow a kiss, flex, high five)
    private static bool WaistUp(uint emote) => emote is 4 or 5 or 8 or 46 or 139 or 213;
    /// <summary>As it's done by somebody who's on something so: by the game's own version for that, if it has one; else as it is.</summary>
    internal EmoteLoop On(EmoteSeat seat) {
        var sat = GoesOn ? default : seat switch { EmoteSeat.Chair => Chair, EmoteSeat.Ground => Ground, _ => Upper };
        return sat.Plays == 0 ? this : this with { Plays = sat.Plays, Part = sat.Part, As = sat.Part == 0 ? EmoteAs.Sat : EmoteAs.Over };
    }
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
                // (its versions, in this order: stood, its beginning, sat on the ground, on a chair, from the hips up)
                EmoteSat Of(int i) => row.ActionTimeline.Count > i && row.ActionTimeline[i].ValueNullable is { RowId: > 0 and <= ushort.MaxValue } one && one.Stance is 0 or 1 or 3 ? new((ushort)one.RowId, (byte)one.Stance) : default;
                all[row.RowId] = new((ushort)plays.RowId, mode != 0, mode == 0 && WaistUp(row.RowId) ? EmoteAs.HipsUp : EmoteAs.Stands, 0, Of(3), Of(2), Of(4), row.RowId is 24 or 42);   // (no, yes)
            }
        } catch(Exception ex) { Log.Warning(ex, "[seats] the emotes couldn't be read"); }
        return all;
    }
}

/// <summary>An emote somebody does over the way they sit: for as long as the game plays it.</summary>
internal readonly record struct EmoteOver(EmoteLoop Does, double Since) {
    /// <param name="plays">What the game plays on that part of them.</param>
    internal bool GoesOn(double now, ushort plays) => now - Since < .3 || plays == Does.Plays && now - Since < 90;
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
