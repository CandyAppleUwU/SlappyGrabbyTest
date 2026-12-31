using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>Who a DPS or hole preset is tied to: an identity that stays the same however the lists name or number them.</summary>
internal sealed class PresetKeys(ActorSettings actorSettings, IReadOnlyList<ActorOne> actors, DpsActors dpsActors) {
    private const string Mcdf = "MCDF:", Clone = "Clone:", CloneAddress = "CloneAddress:", Preset = "Preset:";

    /// <summary>An actor of yours from a file: by the file. One with a name of its own: by that (the list's "(2)" moves about). Anyone
    /// else, yourself too: the name the lists give them.</summary>
    internal string Of(nint actor) {
        foreach(var own in actors) {
            if(own.Address != actor) continue;
            if(own.Look is { Preset: { } preset }) return Preset + preset.Name.Trim();
            if(own.Look is { FromYou: false } look) return Mcdf + look.File;
            return own.Name.Length > 0 ? Clone + own.Name : CloneAddress + actor.ToString("X");
        }
        return dpsActors.GposeActorName(actor);
    }

    /// <summary>What they were tied by before identities were written with their kind - none: empty.</summary>
    internal string Legacy(nint actor) {
        foreach(var own in actors) {
            if(own.Address != actor) continue;
            if(own.Look is { Preset: null, FromYou: false }) return own.Name;
            if(own.Look is { FromYou: true }) return Clone + dpsActors.GposeActorName(actor);
        }
        return string.Empty;
    }

    /// <summary>Yours - your character's name, the same in GPose and out of it, whoever you're posing as. Empty: there's
    /// no character.</summary>
    internal string Self() => Objects.LocalPlayer?.Name.TextValue ?? string.Empty;

    /// <summary>Whoever the DPS settings shown now are.</summary>
    internal string Edited() => actorSettings.EditedActor != 0 && actorSettings.SceneMode ? Of(actorSettings.EditedActor) : Self();

    /// <summary>An identity as a list says it: a file by its name alone, without where it is on your computer.</summary>
    internal static string Label(string key) {
        if(key.StartsWith(Mcdf, StringComparison.Ordinal)) {
            var file = key[Mcdf.Length..];
            file = file[(Math.Max(file.LastIndexOf('\\'), file.LastIndexOf('/')) + 1)..];
            var dot = file.LastIndexOf('.');
            return dot > 0 ? file[..dot] : file;
        }
        if(key.StartsWith(Preset, StringComparison.Ordinal)) return key[Preset.Length..];
        return key.StartsWith(Clone, StringComparison.Ordinal) ? key[Clone.Length..] : key;
    }

    /// <summary>A clone's: the next clone takes its name (or its address) once it's gone.</summary>
    internal static bool Reused(string key) => key.StartsWith(Clone, StringComparison.Ordinal) || Passing(key);

    /// <summary>Only an address (a clone without a name): good while it's there, never written to your settings.</summary>
    internal static bool Passing(string key) => key.StartsWith(CloneAddress, StringComparison.Ordinal);

    /// <summary>The same identity - as it's written now, or as one written without its kind.</summary>
    internal static bool Same(string saved, string key) {
        if(string.Equals(saved, key, StringComparison.OrdinalIgnoreCase)) return true;
        var bare = key.StartsWith(Mcdf, StringComparison.Ordinal) ? key[Mcdf.Length..] : key.StartsWith(Clone, StringComparison.Ordinal) ? key[Clone.Length..] : string.Empty;
        return bare.Length > 0 && string.Equals(saved, bare, StringComparison.OrdinalIgnoreCase);
    }
}
