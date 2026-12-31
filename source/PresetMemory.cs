using System.Collections.Generic;
using System.Linq;

namespace GrabbySlappy;

/// <summary>A saved preset that's tied to whoever had it on.</summary>
internal interface IOwnedPreset {
    string Name { get; }
    string Actor { get; set; }     // (one only, as first saved)
    List<string> Actors { get; }
}

/// <summary>One kind of preset (DPS or holes): whom each is tied to, which each one has on, and which each had last.</summary>
internal sealed class PresetMemory(Settings config, ActorSettings actorSettings, PresetKeys keys, bool holes) {
    // (by actor - 0: yours, edited as yourself - with the settings it went into: those gone, it's not on any more)
    private readonly Dictionary<nint, (Settings Into, string Name)> active = ByAddress.Map<(Settings, string)>();
    private (int Gpose, string Name) forNow;   // (yours, put in over IPC in GPose: on till that GPose is over)
    private static readonly string[] HoleFields = [nameof(Settings.DpsHoles)];

    private Dictionary<string, string> LastByActor => holes ? config.HolePresetLastByActor : config.DpsPresetLastByActor;
    private string LastLocal {
        get => holes ? config.HolePresetLast : config.DpsPresetLast;
        set { if(holes) config.HolePresetLast = value; else config.DpsPresetLast = value; }
    }
    private nint Now => actorSettings.EditedActor != 0 && actorSettings.SceneMode ? actorSettings.EditedActor : 0;

    private Settings? SettingsOf(nint actor) => actor == 0 ? actorSettings.Yours() : actorSettings.Own(actor);

    /// <summary>The one that's on for them - none once their settings are others (GPose over, another at that address).</summary>
    internal string Active(nint actor) {
        if(actor == 0 && actorSettings.HasSnapshot && forNow.Gpose == actorSettings.Gposes) return forNow.Name;
        return active.TryGetValue(actor, out var on) && on.Into == SettingsOf(actor) ? on.Name : string.Empty;
    }

    /// <summary>Which of these is on for whoever's edited now (-1: none).</summary>
    internal int Picked<T>(List<T> all) where T : class, IOwnedPreset {
        var name = Active(Now);
        if(name.Length == 0) return -1;
        var key = keys.Edited();
        // (yours: what's in your saved settings, whomever it's tied to by now)
        return all.FindIndex(p => p.Name == name && (Now == 0 || PresetKeys.Passing(key) || Has(p, key)));
    }

    internal static bool Has(IOwnedPreset preset, string key) =>
        key.Length == 0 ? preset.Actor.Length == 0 : PresetKeys.Same(preset.Actor, key) || preset.Actors.Any(a => PresetKeys.Same(a, key));

    /// <summary>Whom it's tied to, as a list says it - none: empty.</summary>
    internal static string Tied(IOwnedPreset preset) {
        var all = preset.Actors.ToList();
        if(preset.Actor.Length > 0 && !all.Contains(preset.Actor)) all.Insert(0, preset.Actor);
        return string.Join(", ", all.Where(a => !PresetKeys.Passing(a)).Select(PresetKeys.Label));
    }

    /// <summary>(Loaded or saved by hand) tied to whoever's edited now, and to no other of its kind. Any number may share one.</summary>
    internal void Tie<T>(IEnumerable<T> all, T chosen) where T : class, IOwnedPreset {
        var key = keys.Edited();
        if(key.Length == 0 || PresetKeys.Passing(key)) return;
        foreach(var other in all) {
            if(ReferenceEquals(other, chosen)) continue;
            other.Actors.RemoveAll(a => PresetKeys.Same(a, key));
            if(PresetKeys.Same(other.Actor, key)) other.Actor = string.Empty;
        }
        if(!Has(chosen, key)) chosen.Actors.Add(key);
    }

    /// <summary>It's on for whoever's edited now: shown as theirs, and theirs again next time.</summary>
    internal void Took(string name) {
        if(Now == 0) TookMine(name); else active[Now] = (SettingsOf(Now) ?? actorSettings.Yours(), name);
        var key = keys.Edited();
        if(key.Length > 0 && !PresetKeys.Passing(key)) LastByActor[key] = name;
    }

    // (it's in your own saved settings: on for you - tied to no one)
    private void TookMine(string name) {
        active[0] = (actorSettings.Yours(), name);
        forNow = default;
        LastLocal = name;
    }

    /// <summary>(IPC, which loads in GPose only) on for you till that's over, as the settings are - nothing remembered.</summary>
    internal void TookForNow(string name) => forNow = (actorSettings.Gposes, name);

    /// <summary>(Picked or saved by hand) on yourself in GPose: not put back when it ends.</summary>
    internal void Keep() {
        if(Now == 0) actorSettings.Keep(holes ? HoleFields : DpsPreset.DpsPresetFields);
    }

    /// <summary>The one they had (0: yourself): the last, else the latest tied to them - a clone, only the last.</summary>
    internal T? Remembered<T>(List<T> all, nint actor) where T : class, IOwnedPreset {
        string Last(string key) => LastByActor.FirstOrDefault(kv => string.Equals(kv.Key, key, System.StringComparison.OrdinalIgnoreCase)).Value ?? string.Empty;
        T? Named(string name, string key) => name.Length > 0 ? all.FirstOrDefault(p => p.Name == name && Has(p, key)) : null;
        T? Latest(string key) => all.LastOrDefault(p => Has(p, key));
        if(actor == 0) {
            // (what went into your saved settings last - none kept yet: the one tied to your name)
            if(all.FirstOrDefault(p => p.Name == LastLocal) is { } mine) return mine;
            var self = keys.Self();
            return self.Length > 0 ? Named(Last(self), self) ?? Latest(self) : null;
        }
        if(!actorSettings.SceneMode) return null;
        var actorKey = keys.Of(actor);
        if(actorKey.Length == 0 || PresetKeys.Passing(actorKey)) return null;
        var legacy = keys.Legacy(actor);
        var name = Last(actorKey);
        if(name.Length == 0 && legacy.Length > 0) name = Last(legacy);
        // (a clone made after another takes its name: what's tied to that name isn't its own)
        if(PresetKeys.Reused(actorKey)) return Named(name, actorKey) ?? (legacy.Length > 0 ? Named(name, legacy) : null);
        return Named(name, actorKey) ?? (legacy.Length > 0 ? Named(name, legacy) ?? Latest(legacy) : null) ?? Latest(actorKey);
    }

    /// <summary>(An actor of yours removed) what it had is let go - one made in its place doesn't come up with it as "last".
    /// True: something saved changed.</summary>
    internal bool Forget(nint actor) {
        active.Remove(actor);
        var own = new[] { keys.Of(actor), keys.Legacy(actor) };
        var gone = LastByActor.Keys.Where(k => own.Any(o => o.Length > 0 && string.Equals(o, k, System.StringComparison.OrdinalIgnoreCase))).ToList();
        foreach(var key in gone) LastByActor.Remove(key);
        return gone.Count > 0;
    }

    /// <summary>That preset deleted: only those who had it lose it.</summary>
    internal void Deleted(string name) {
        foreach(var actor in active.Where(kv => kv.Value.Name == name).Select(kv => kv.Key).ToList()) active.Remove(actor);
        foreach(var key in LastByActor.Where(kv => kv.Value == name).Select(kv => kv.Key).ToList()) LastByActor.Remove(key);
        if(forNow.Name == name) forNow = default;
        if(LastLocal == name) LastLocal = string.Empty;
    }
}
