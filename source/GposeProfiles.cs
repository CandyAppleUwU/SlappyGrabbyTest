using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.Types;

namespace GrabbySlappy;

// GPose: each actor there its own DPS settings - picked in the DPS window's actors' table, by targeting them or in
// Configure Holes ("Editing"), each starting as a copy of yours. Shown on that actor as a pair's are: their settings put
// in the same form a pair's plugin sends (StyleOf) - so everything that goes by a pair's settings goes by these. Forgotten
// when GPose ends; the preset bar saves and loads them (while that actor's picked). Yourself there is no actor of those:
// your copy goes by your own settings, the very ones (EditedAs, GposeSelfMirror).
internal sealed class ActorSettings(Settings mainConfig, Scene scene, Pairs pairs, Func<nint, bool, bool> rebuildStyle, Action<nint> autoLoadPresets,
    Action<nint> forgetPresets) {
    private readonly System.Collections.Concurrent.ConcurrentDictionary<nint, Settings> gposeSettings = ByAddress.Shared<Settings>();     // (each actor's own - edited in the window)
    private readonly System.Collections.Concurrent.ConcurrentDictionary<nint, RemotePlayer> gposeStyles = ByAddress.Shared<RemotePlayer>();   // (...the same, as a pair's would come)
    private nint gposeEditing;                                             // (the actor whose settings the window shows - 0: yours)
    private bool gposeProfilesWas;
    private long editingGoneSince;                                         // (the edited one not there, since when - 0: there)
    // (yourself: which preset's on is said once there's a character - your saved settings are never loaded over. Again
    // once you're back: the plugin turned on again, logged in again)
    private bool selfPresetSynced;
    private string? gposeMineBefore;   // (your DPS settings as they were going into GPose - back to them coming out)
    // (what's GPose's only: the DPS window's settings - a preset's - and the climax UI's, the tip's)
    private static readonly string[] GposeOnlyFields = DpsPreset.DpsPresetFields.Concat(new[] {
        nameof(Settings.ClimaxUi), nameof(Settings.HeartScale), nameof(Settings.HeartOpacity), nameof(Settings.CumShowTip),
        nameof(Settings.DripTipAlong), nameof(Settings.DripTipUp), nameof(Settings.DripTipSide),
        nameof(Settings.CumTipAlong), nameof(Settings.CumTipUp), nameof(Settings.CumTipSide), nameof(Settings.CumTipPitch), nameof(Settings.CumTipYaw),
        nameof(Settings.CumTipAlongF), nameof(Settings.CumTipUpF), nameof(Settings.CumTipSideF), nameof(Settings.CumTipPitchF),
        nameof(Settings.CumTipYawF),
    }).Distinct().ToArray();

    private string GposeMineSnapshot() {
        var values = new Dictionary<string, object?>();
        foreach(var name in GposeOnlyFields)
            if(typeof(Settings).GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance) is { } field) values[name] = field.GetValue(mainConfig);
        return JsonSerializer.Serialize(values, DpsPreset.DpsPresetJson);
    }

    /// <summary>Your DPS settings put back as they were going into GPose (into these settings).</summary>
    private void GposeMineRestore(Settings into) {
        if(gposeMineBefore == null) return;
        try {
            using var doc = JsonDocument.Parse(gposeMineBefore);
            foreach(var property in doc.RootElement.EnumerateObject())
                if(typeof(Settings).GetField(property.Name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance) is { } field)
                    try { field.SetValue(into, property.Value.Deserialize(field.FieldType, DpsPreset.DpsPresetJson)); } catch(Exception) { }
        } catch(Exception ex) { Log.Warning($"[gpose settings] couldn't put yours back: {ex}"); }
    }

    private static readonly Newtonsoft.Json.JsonSerializerSettings ProfileJson = new() {
        ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace,
        TypeNameHandling = Newtonsoft.Json.TypeNameHandling.Auto,
    };

    /// <summary>What's written of them. In GPose: your DPS settings as they were before it - what's changed there is GPose's only.</summary>
    internal Settings ToSave() {
        if(gposeMineBefore == null) return mainConfig;
        var copy = CopyOf(mainConfig);
        GposeMineRestore(copy);
        return copy;
    }

    internal bool HasSnapshot => gposeMineBefore != null;
    internal int Gposes { get; private set; }   // (how many have begun: what's said of one isn't said of the next)
    internal bool WasPosing => gposeProfilesWas;
    internal nint EditedActor => gposeEditing;
    internal bool SceneMode => Client.IsGPosing || !scene.Actors.IsEmpty;
    internal Settings Yours() => mainConfig;
    internal bool HasOwn(nint actor) => gposeSettings.ContainsKey(actor);
    internal Settings? Own(nint actor) => gposeSettings.TryGetValue(actor, out var own) ? own : null;
    internal bool HasStyle(nint actor) => gposeStyles.ContainsKey(actor);
    internal bool IsPairCopy(nint actor) => gposePairs.ContainsKey(actor);
    internal IEnumerable<RemotePlayer> Styles => gposeStyles.Values;
    internal IEnumerable<KeyValuePair<nint, Settings>> Profiles => gposeSettings.OrderBy(g => g.Key).Where(g => !ReferenceEquals(g.Value, mainConfig));

    /// <summary>This actor's settings: its own in GPose, if it has some - else yours.</summary>
    internal Settings Of(nint actor) =>
        actor != 0 && !gposeSettings.IsEmpty && SceneMode && gposeSettings.TryGetValue(actor, out var own) ? own : mainConfig;

    /// <summary>What this actor's settings are, as a pair's come: its own in GPose - else the pair's (or none).</summary>
    internal RemotePlayer? StyleOf(nint actor) =>
        actor != 0 && !gposeStyles.IsEmpty && SceneMode && gposeStyles.TryGetValue(actor, out var own) ? own :
        pairs.For(actor) ?? (actor != 0 && !gposePairs.IsEmpty && gposePairs.TryGetValue(actor, out var pair) ? pair : null);

    /// <summary>(GPose) Whether this actor's penis is dynamic: its own settings say so - or, your own character there (no
    /// settings of its own), yours. Anyone else: left as their model has it.</summary>
    internal bool GposePenisOn(nint actor) {
        if(gposeSettings.TryGetValue(actor, out var own)) return own.PenisRests || own.PenisPhysicsOn;
        return mainConfig.PenisRests || mainConfig.PenisPhysicsOn;   // (no settings of its own: yours - every actor posed there)
    }

    /// <summary>(GPose) Your own actor there: your copy that isn't an actor of yours.</summary>
    internal IGameObject? GposeSelfCopy() => Objects.LocalPlayer is { } self ? Presence.CopyOf(self, scene.IsActor) : null;

    /// <summary>Your character - in GPose your copy there, whoever you're posing as. 0: none.</summary>
    internal nint You => (Client.IsGPosing ? GposeSelfCopy()?.Address : Objects.LocalPlayer?.Address) ?? 0;

    /// <summary>What's edited when that character is picked. You (in GPose your copy there): 0, your own settings - unless
    /// your copy's been given some of its own (over IPC): those, they're what it goes by.</summary>
    internal nint EditedAs(nint actor) =>
        actor != 0 && actor == You && !(gposeSettings.TryGetValue(actor, out var own) && !ReferenceEquals(own, mainConfig)) ? 0 : actor;

    /// <summary>Whether this one goes by your own settings: you - but in GPose, not the actor you're posing as if it's
    /// been given settings of its own (they go by those).</summary>
    internal bool Mine(nint actor) => actor != 0 && SelfActor()?.Address == actor && !(Client.IsGPosing && gposeStyles.ContainsKey(actor));

    /// <summary>A pair whose plugin didn't send that setting (an older one): theirs is off - never yours put on them. Not a
    /// pair (GPose's actors, your copy): yours, as ever.</summary>
    internal bool SentNone(nint actor) => !Client.IsGPosing && actor != (SelfActor()?.Address ?? 0) && pairs.For(actor) != null;

    internal int[]? JiggleStyle(nint actor) => StyleOf(actor)?.Jiggles.JiggleStyle;
    internal float[]? Jiggle(nint actor) => StyleOf(actor)?.Jiggles.Jiggle;
    internal (float From, float To)? BellyDepth(nint actor) => StyleOf(actor)?.Body.BellyDepth;
    internal float? React(nint actor) => StyleOf(actor)?.Jiggles.React;

    private nint gposeTargetSeen = -1;   // (the GPose target when whose settings are edited last followed it)

    /// <summary>(GPose: the DPS tab, Configure Holes) whose settings are edited follows the actor you target - picked
    /// by hand in the meantime: kept till the target changes.</summary>
    internal void FollowGposeTarget() {
        if(!Client.IsGPosing) { gposeTargetSeen = -1; return; }
        var picked = Targets.GPoseTarget is Dalamud.Game.ClientState.Objects.Types.ICharacter t && t.ObjectIndex >= 200 ? t.Address : 0;
        if(picked == gposeTargetSeen) return;
        gposeTargetSeen = picked;
        Edit(EditedAs(picked));
    }

    /// <summary>(The GPose window) whose DPS settings it shows: the actor picked there, or 0 for yours.</summary>
    internal void Edit(nint actor) {
        gposeEditing = actor;
        editingGoneSince = 0;
        if(actor == 0) {
            // (not before there's a character: loaded at the title screen, yours would be missed)
            if(!selfPresetSynced && mainConfig.Enabled && Client.IsLoggedIn && SelfActor() != null) { selfPresetSynced = true; autoLoadPresets(0); }
            return;
        }
        if(gposeSettings.ContainsKey(actor)) return;
        StartProfile(actor);
        rebuildStyle(actor, false);
        autoLoadPresets(actor);
    }

    internal Settings StartProfile(nint actor) {
        var own = gposeSettings[actor] = CopyOfMySettings();
        // (IPC gave your targeted copy its own settings: the window showed yours for it - its own now)
        if(gposeEditing == 0 && gposeTargetSeen == actor && GposeSelfCopy()?.Address == actor) gposeEditing = actor;
        return own;
    }

    internal void StopEditing(nint actor) {
        if(gposeEditing == actor) gposeEditing = 0;
    }

    /// <summary>(An actor of yours removed) its settings gone with it, and what it's remembered by: the game can give its
    /// address to the next one.</summary>
    internal void Forget(nint actor) {
        forgetPresets(actor);
        gposeSettings.TryRemove(actor, out _);
        gposeStyles.TryRemove(actor, out _);
        StopEditing(actor);
    }

    /// <summary>The settings the DPS window shows now: the GPose actor picked's own - else yours.</summary>
    internal Settings Editing => gposeEditing != 0 && SceneMode && gposeSettings.TryGetValue(gposeEditing, out var own) ? own : mainConfig;

    /// <summary>The DPS settings shown now are an actor's own - not your saved ones.</summary>
    internal bool EditingAnActor => gposeEditing != 0 && SceneMode && gposeSettings.ContainsKey(gposeEditing);
    /// <summary>...and somebody else's: your copy in GPose has its own too, but it's you.</summary>
    internal bool EditingAnother => EditingAnActor && gposeEditing != GposeSelfCopy()?.Address;
    /// <summary>Your settings, for what's yours alone in the DPS settings: null while somebody else's are shown.</summary>
    internal Settings? MineToo => EditingAnother ? null : mainConfig;

    internal void Enter() {
        gposeMineBefore = GposeMineSnapshot();
        Gposes++;
    }

    /// <summary>(GPose) A preset picked or saved for yourself by hand is yours from then on, as out of GPose: coming out,
    /// what it holds is put back as it is now, not as it was going in.</summary>
    internal void Keep(IEnumerable<string> fields) {
        if(gposeMineBefore == null) return;
        var kept = JsonSerializer.Deserialize<Dictionary<string, object?>>(gposeMineBefore, DpsPreset.DpsPresetJson) ?? new();
        foreach(var name in fields)
            if(typeof(Settings).GetField(name) is { } field) kept[name] = field.GetValue(mainConfig);
        gposeMineBefore = JsonSerializer.Serialize(kept, DpsPreset.DpsPresetJson);
    }

    internal void Leave(Action save) {
        // (out of GPose: yours as they were before it)
        if(gposeMineBefore != null) { GposeMineRestore(mainConfig); gposeMineBefore = null; save(); }
        gposeProfilesWas = false;
        selfPresetSynced = false;
        (gposeEditing, gposeTargetSeen, editingGoneSince) = (0, -1, 0);   // (whose settings are shown followed GPose's target)
    }

    internal void Update(bool posing) {
        if(!mainConfig.Enabled || !Client.IsLoggedIn) selfPresetSynced = false;
        if(!posing) {
            // (an actor of your own out here keeps its own settings while it's there - Actors.cs; GPose's go with GPose)
            // (...an actor of yours keeps its own through GPose and out again - the rest are forgotten)
            if(!gposeSettings.IsEmpty)
                foreach(var gone in gposeSettings.Keys.Where(a => !scene.IsActor(a) || !Presence.Has(a)).ToList()) { gposeSettings.TryRemove(gone, out _); gposeStyles.TryRemove(gone, out _); }
            if(!gposeStyles.IsEmpty)
                foreach(var gone in gposeStyles.Keys.Where(a => !gposeSettings.ContainsKey(a)).ToList()) gposeStyles.TryRemove(gone, out _);
            if(gposeEditing != 0 && !scene.IsActor(gposeEditing)) gposeEditing = 0;
            if(!gposePairs.IsEmpty) gposePairs.Clear();
            // (never been in GPose this session, or just left it: yourself gets its preset identity synced once)
            if(!selfPresetSynced && gposeEditing == 0) Edit(0);
            return;
        }
        gposeProfilesWas = true;
        // (an actor of yours keeps its own while it's drawn anew; anyone else gone: theirs go at once)
        if(!gposeSettings.IsEmpty)
            foreach(var gone in gposeSettings.Keys.Where(a => !scene.IsActor(a) && !Presence.Has(a)).ToList()) { gposeSettings.TryRemove(gone, out _); gposeStyles.TryRemove(gone, out _); StopEditing(gone); }
        DropEditedIfGone();
    }

    // (the one being edited, gone: kept two seconds - being drawn anew takes it away for a moment)
    private void DropEditedIfGone() {
        if(gposeEditing == 0 || Presence.Has(gposeEditing)) { editingGoneSince = 0; return; }
        if(editingGoneSince == 0) editingGoneSince = Environment.TickCount64;
        else if(Environment.TickCount64 - editingGoneSince >= 2000) (gposeEditing, editingGoneSince) = (0, 0);
    }

    // (GPose: a pair's actor there - their copy - goes by that pair's settings, as they sent them; till it's given
    // settings of its own there)
    private readonly System.Collections.Concurrent.ConcurrentDictionary<nint, RemotePlayer> gposePairs = ByAddress.Shared<RemotePlayer>();
    internal void PairsFound(Dictionary<nint, RemotePlayer> found) {
        foreach(var gone in gposePairs.Keys) if(!found.ContainsKey(gone)) gposePairs.TryRemove(gone, out _);
        foreach(var (actor, theirs) in found) gposePairs[actor] = theirs;
    }

    /// <summary>A copy of your settings, for an actor to start from.</summary>
    private Settings CopyOfMySettings() {
        try { return CopyOf(mainConfig); }
        catch(Exception ex) {
            Log.Warning($"[gpose settings] couldn't copy yours: {ex}");
            return new Settings();
        }
    }
    /// <summary>(Throws when it can't: new ones in their place mustn't be saved as yours.)</summary>
    internal static Settings CopyOf(Settings settings) =>
        Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(Newtonsoft.Json.JsonConvert.SerializeObject(settings, ProfileJson), ProfileJson) ?? throw new InvalidOperationException("nothing came of it");

    private long gposeSelfMirroredAt;
    private (nint Actor, int Changes, float Speed, bool Lalafell, bool Male) mirroredInputs;

    /// <summary>(GPose, every frame.) Your own character there while you pose as someone else: just another actor then,
    /// with no settings to go by - so it goes by yours (the very same ones: changed, it follows). Posed as again: yours
    /// as ever, and this is taken off.</summary>
    internal void GposeSelfMirror(int changes) {
        if(GposeSelfCopy() is not { } me) return;
        var mirrored = gposeSettings.TryGetValue(me.Address, out var has) && ReferenceEquals(has, mainConfig);
        var self = SelfActor();
        if(self?.Address == me.Address) {
            if(mirrored) { gposeSettings.TryRemove(me.Address, out _); gposeStyles.TryRemove(me.Address, out _); }
            return;
        }
        if(has != null && !mirrored) return;   // (given settings of its own: those)
        var now = Environment.TickCount64;
        var applied = mirrored && gposeStyles.ContainsKey(me.Address);
        if(applied && now - gposeSelfMirroredAt < 500) return;
        gposeSelfMirroredAt = now;
        // (a speed set over IPC or by a pair isn't saved. The body and the voice "As my character" can change too)
        var lala = SelfLalafell;
        var male = !lala && mainConfig.DpsOn && mainConfig.MoanOn && mainConfig.MoanGender is not (1 or 2) && self != null && !DrawnFemale(self.Address);
        var inputs = (me.Address, changes, mainConfig.DpsSpeed, lala, male);
        if(applied && inputs == mirroredInputs) return;
        gposeSettings[me.Address] = mainConfig;
        if(rebuildStyle(me.Address, true)) mirroredInputs = inputs;
    }

    private string gposeSelfMirrorJson = string.Empty;
    internal bool KeepMirror(nint actor, string json) =>
        actor == mirroredInputs.Actor && json == gposeSelfMirrorJson && gposeStyles.ContainsKey(actor);

    internal void SetStyle(nint actor, RemotePlayer? style, string? mirrorJson = null) {
        if(style == null) gposeStyles.TryRemove(actor, out _);
        else gposeStyles[actor] = style;
        if(mirrorJson != null) gposeSelfMirrorJson = mirrorJson;
        else if(actor == mirroredInputs.Actor) mirroredInputs = default;
    }
}
