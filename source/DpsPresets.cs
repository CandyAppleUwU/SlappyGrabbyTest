using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using PresetSettings = GrabbySlappy.Settings;

namespace GrabbySlappy;

/// <summary>A saved DPS setup: its settings (as text) and, made in GPose, who gives into whose spot there.</summary>
public sealed class DpsPreset : IOwnedPreset {
    public string Name = string.Empty;
    public string Actor = string.Empty;          // (whom it's tied to - PresetMemory.cs; one only, as first saved)
    public List<string> Actors = new();
    public string Settings = "{}";
    public List<DpsPresetPair> Pairs = new();
    string IOwnedPreset.Name => Name;
    string IOwnedPreset.Actor { get => Actor; set => Actor = value; }
    List<string> IOwnedPreset.Actors => Actors;

    // (what a preset holds: every DPS setting - the DPS window's, its dropdowns', your spots, your hands' strokes, dangling;
    // not where things were picked on a body (the penis's tip, the liquids' spots), nor how far sounds are heard)
    internal static IReadOnlyList<string> DpsPresetFields { get; } = new string[] {
        nameof(PresetSettings.AutoAlign), nameof(PresetSettings.PlapOn), nameof(PresetSettings.PlapBoost), nameof(PresetSettings.PlapSound),
        nameof(PresetSettings.RoomEcho), nameof(PresetSettings.JiggleOn), nameof(PresetSettings.JiggleStrength),
        nameof(PresetSettings.JigglePartStyle), nameof(PresetSettings.ReactOn), nameof(PresetSettings.ReactStrength),
        nameof(PresetSettings.BellyDepthFrom), nameof(PresetSettings.BellyDepthTo), nameof(PresetSettings.MouthOpens), nameof(PresetSettings.MouthJaw),
        nameof(PresetSettings.ThroatOn), nameof(PresetSettings.ThroatStrength), nameof(PresetSettings.ThroatDepthFrom),
        nameof(PresetSettings.ThroatDepthTo),
        nameof(PresetSettings.BjSucks), nameof(PresetSettings.BjGags), nameof(PresetSettings.BjVolume), nameof(PresetSettings.BjGagVolume),
        nameof(PresetSettings.BjSuckSound), nameof(PresetSettings.BjGagSound), nameof(PresetSettings.ButtholeOpens),
        nameof(PresetSettings.ButtholeStrength), nameof(PresetSettings.PussyOpens), nameof(PresetSettings.PussyStrength),
        nameof(PresetSettings.PussyGapes), nameof(PresetSettings.ButtholeGapes), nameof(PresetSettings.BellyFills),
        nameof(PresetSettings.PenisSoftens), nameof(PresetSettings.PenisRests), nameof(PresetSettings.PenisPhysicsOn),
        nameof(PresetSettings.BallPhysics), nameof(PresetSettings.BallDroop), nameof(PresetSettings.BallDroopMost), nameof(PresetSettings.BallLower),
        nameof(PresetSettings.PenisStaysHard), nameof(PresetSettings.PenisSoftAfterCums), nameof(PresetSettings.BallsShrink),
        nameof(PresetSettings.PenisSwingUp), nameof(PresetSettings.PenisSwingDown), nameof(PresetSettings.PenisSwingSides),
        nameof(PresetSettings.PenisSoftOut), nameof(PresetSettings.PenisSoftUp),
        nameof(PresetSettings.TitsMove), nameof(PresetSettings.TitsBob), nameof(PresetSettings.TitsDepth), nameof(PresetSettings.TitsMirror),
        nameof(PresetSettings.TitsCrouch), nameof(PresetSettings.OralBob), nameof(PresetSettings.OralBobSpeed), nameof(PresetSettings.OralBobFrom),
        nameof(PresetSettings.OralBobTo), nameof(PresetSettings.OralLick), nameof(PresetSettings.OralLickSpeed), nameof(PresetSettings.OralLickLength),
        nameof(PresetSettings.OralLickGap), nameof(PresetSettings.OralRimGap), nameof(PresetSettings.OralTongue),
        nameof(PresetSettings.OralLickVolume),
        nameof(PresetSettings.FacesOn), nameof(PresetSettings.FaceStrength), nameof(PresetSettings.FaceStyle), nameof(PresetSettings.FaceTongue),
        nameof(PresetSettings.FaceTongueLift), nameof(PresetSettings.FaceTongueSide), nameof(PresetSettings.FaceGiverStyle),
        nameof(PresetSettings.FaceGiverTongue), nameof(PresetSettings.FaceDrool), nameof(PresetSettings.FaceLipRest),
        nameof(PresetSettings.FaceTongueRest),
        nameof(PresetSettings.MoanOn), nameof(PresetSettings.MoanVoice), nameof(PresetSettings.MoanVoiceMale), nameof(PresetSettings.MoanGender),
        nameof(PresetSettings.MoanVolume), nameof(PresetSettings.MoanRate),
        nameof(PresetSettings.KnotOn), nameof(PresetSettings.KnotAtCm), nameof(PresetSettings.KnotGiveCm), nameof(PresetSettings.DangleParts),
        nameof(PresetSettings.DangleNoLeft), nameof(PresetSettings.DangleNoRight), nameof(PresetSettings.DangleStrength),
        nameof(PresetSettings.DangleStyle), nameof(PresetSettings.HandStrokes), nameof(PresetSettings.HandTiming), nameof(PresetSettings.DpsHoles),
        nameof(PresetSettings.CumColor), nameof(PresetSettings.CumGlow), nameof(PresetSettings.CumThickness), nameof(PresetSettings.CumRopeThickMin),
        nameof(PresetSettings.CumRopeThickMax), nameof(PresetSettings.CumDistanceMin), nameof(PresetSettings.CumDistanceMax),
        nameof(PresetSettings.CumEyeClose), nameof(PresetSettings.CumDroplets), nameof(PresetSettings.CumSplats), nameof(PresetSettings.CumAmount),
        nameof(PresetSettings.CumSpread), nameof(PresetSettings.DpsSpeed),
        // (sounds: on and how loud - how far they're heard is yours alone, not in it)
        nameof(PresetSettings.SndStrokeOn), nameof(PresetSettings.SndStrokeVolume), nameof(PresetSettings.SndFingerOn),
        nameof(PresetSettings.SndFingerVolume), nameof(PresetSettings.SndTitsOn), nameof(PresetSettings.SndTitsVolume),
        nameof(PresetSettings.SndSquelchOn), nameof(PresetSettings.SndSquelchVolume),
        nameof(PresetSettings.SndThrobOn), nameof(PresetSettings.SndThrobVolume), nameof(PresetSettings.SndHeartOn),
        nameof(PresetSettings.SndHeartVolume),
        // (climax, liquids - not the spots picked on a body: those are the body's)
        nameof(PresetSettings.ClimaxUi), nameof(PresetSettings.HeartScale), nameof(PresetSettings.HeartOpacity),
        nameof(PresetSettings.SquirtOnClimax), nameof(PresetSettings.LactateOnClimax), nameof(PresetSettings.MilkDrips),
        nameof(PresetSettings.PussyDrips), nameof(PresetSettings.MilkDripsDps), nameof(PresetSettings.MilkThickness),
        nameof(PresetSettings.SquirtThickness),
        nameof(PresetSettings.SquirtAim), nameof(PresetSettings.MilkAim), nameof(PresetSettings.SquirtAimSide), nameof(PresetSettings.MilkAimSide),
        nameof(PresetSettings.SquirtPower), nameof(PresetSettings.MilkPower),
        // (penis, dangling, Grab Tits, the test toy)
        nameof(PresetSettings.PenisPermaSoft), nameof(PresetSettings.PermaDangle), nameof(PresetSettings.GrabTitsMode),
        nameof(PresetSettings.GrabTitsSpeed), nameof(PresetSettings.DpsToySpeed), nameof(PresetSettings.DpsToySize),
        // (cages: squirting in them - which cages are on is kept apart, "CagesOn")
        nameof(PresetSettings.CageSquirt), nameof(PresetSettings.CageSquirtStyle),
        nameof(PresetSettings.HandAutoGrip), nameof(PresetSettings.HandFingerCurl),
    };
    internal static JsonSerializerOptions DpsPresetJson { get; } = new() { IncludeFields = true };
}

/// <summary>Serializable giver, receiver, spot, and action kind saved as part of a GPose DPS preset.</summary>
public sealed class DpsPresetPair {
    public string Giver = string.Empty, Receiver = string.Empty;   // (their names, as the lists had them)
    public string GiverKey = string.Empty, ReceiverKey = string.Empty;   // (who they are, PresetKeys.cs - empty: not kept)
    public int Spot;
    public int Kind;   // (a hand: 1 fingering her pussy, 2 the butthole; a mouth: 2 a rimjob - 0, or saved before it was kept: neither)
}

// DPS presets (the DPS window, above its dropdowns): every DPS setting saved under a name - and in GPose who's posed into
// whom - loaded again (in GPose: the pairs found again among the actors there), or deleted (asked first). Each is tied to
// whoever had it on, and the list follows whoever's settings are shown (PresetMemory.cs).
internal sealed class DpsPresets(ActorSettings actorSettings, DpsProfiles profiles, DpsActors dpsActors, PosedDps posedDps,
    PresetKeys keys, PresetMemory memory, Action save) {
    private Settings config => actorSettings.Yours();
    internal IReadOnlyList<DpsPreset> All => config.DpsPresets ?? [];
    private string dpsPresetName = string.Empty;
    private int dpsPresetPicked = -1;
    private int dpsPresetDelete = -1;
    private bool dpsPresetDeleteAsk;

    private static string DpsPresetSave(Settings source) {
        var values = new Dictionary<string, object?>();
        foreach(var name in DpsPreset.DpsPresetFields)
            if(typeof(Settings).GetField(name, BindingFlags.Public | BindingFlags.Instance) is { } field) values[name] = field.GetValue(source);
        // (the cages switched on: by their ids - the cages themselves stay in your settings)
        values["CagesOn"] = (source.Cages ?? new List<CageSetup>()).Where(c => c.On).Select(c => c.Id).ToList();
        return JsonSerializer.Serialize(values, DpsPreset.DpsPresetJson);
    }

    private void DpsPresetLoad(DpsPreset preset, Settings target) {
        try {
            using var doc = JsonDocument.Parse(preset.Settings);
            // (every DPS setting: as the preset has it - one it doesn't have (saved before it was a setting, or unreadable):
            // as it comes, not left as it was)
            foreach(var name in DpsPreset.DpsPresetFields) {
                if(typeof(Settings).GetField(name, BindingFlags.Public | BindingFlags.Instance) is not { } field) continue;
                var read = false;
                if(doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(name, out var value))
                    try { if(value.Deserialize(field.FieldType, DpsPreset.DpsPresetJson) is { } got) { field.SetValue(target, got); read = true; } } catch(Exception) { }
                if(!read) ResetPut(target, SettingsDefaults, name);
            }
            // (the cages: on as the preset saved them - one saved before cages, or not in it: off)
            var cagesOn = new HashSet<string>();
            if(doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("CagesOn", out var on) && on.ValueKind == JsonValueKind.Array)
                foreach(var id in on.EnumerateArray()) if(id.ValueKind == JsonValueKind.String && id.GetString() is { } s) cagesOn.Add(s);
            foreach(var cage in target.Cages ?? new List<CageSetup>()) cage.On = cagesOn.Contains(cage.Id);
        } catch(Exception ex) { Log.Warning($"[dps presets] {preset.Name} couldn't be read: {ex}"); }
        profiles.Refresh(target);
    }

    // (in GPose: its pairs, found again among the actors here - by who they are, else by name, as an earlier save had them)
    private void LoadPairs(DpsPreset preset) {
        if(!Client.IsGPosing || preset.Pairs.Count == 0) return;
        var actors = dpsActors.DpsPoseActors();
        static bool Is(string a, string b) => b.Length > 0 && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        // (a save without who they are has only the name - or, from before the two were apart, that in the name's place)
        nint Find(string key, string saved) {
            var who = key.Length > 0 ? key : saved;
            foreach(var (address, _) in actors) if(Is(who, keys.Of(address))) return address;
            foreach(var (address, name) in actors) if(Is(saved, name) || Is(saved, keys.Legacy(address))) return address;
            return 0;
        }
        posedDps.ClearWithKinds();
        var missing = 0;
        foreach(var pair in preset.Pairs) {
            var giver = Find(pair.GiverKey, pair.Giver);
            var receiver = Find(pair.ReceiverKey, pair.Receiver);
            if(giver == 0 || receiver == 0) { missing++; continue; }
            posedDps.AddFromPreset(giver, receiver, pair.Spot, pair.Kind);
        }
        if(missing > 0) Say($"[Slappy & Grabby] DPS preset \"{preset.Name}\": {missing} saved pair(s) not found in the scene.");
    }

    // (picked by hand, or over IPC: its settings and its pairs)
    private void Load(DpsPreset preset, Settings target) {
        DpsPresetLoad(preset, target);
        LoadPairs(preset);
        Say($"[Slappy & Grabby] DPS preset \"{preset.Name}\" loaded.");
    }

    private int Find(string? name) => name == null || config.DpsPresets == null ? -1 : config.DpsPresets.FindIndex(p => p.Name == name.Trim());

    /// <summary>(Someone just started being edited, or yourself once the character is there) the one they had. An actor gets
    /// its settings again - who's posed into whom stays as it is. Yours are as you saved them: only said which is on.</summary>
    internal void AutoLoad(nint actor) {
        config.DpsPresets ??= new List<DpsPreset>();
        if(memory.Remembered(config.DpsPresets, actor) is not { } preset) return;
        if(actor != 0) DpsPresetLoad(preset, actorSettings.Of(actor));
        memory.Took(preset.Name);
        save();
    }

    internal void Forget(nint actor) { if(memory.Forget(actor)) save(); }

    // (IPC: into yours - not whoever's settings the window happens to show)
    internal bool Apply(string? name) {
        if(Find(name) is not (var at and >= 0) || config.DpsPresets?[at] is not { } preset) return false;
        Load(preset, config);
        memory.TookForNow(preset.Name);
        save();
        return true;
    }

    // (under that name, over the one that has it - whom that one was tied to stays)
    private DpsPreset Store(string name, Settings source) {
        var presets = config.DpsPresets ??= new List<DpsPreset>();
        var existing = presets.FindIndex(p => p.Name == name);
        var preset = new DpsPreset { Name = name, Settings = DpsPresetSave(source) };
        if(existing >= 0) (preset.Actor, preset.Actors) = (presets[existing].Actor, new List<string>(presets[existing].Actors));
        string Who(nint actor) { var key = keys.Of(actor); return PresetKeys.Passing(key) ? string.Empty : key; }
        if(Client.IsGPosing)
            foreach(var (giver, receiver, spot) in posedDps.All)
                preset.Pairs.Add(new DpsPresetPair { Giver = dpsActors.GposeActorName(giver), Receiver = dpsActors.GposeActorName(receiver),
                    GiverKey = Who(giver), ReceiverKey = Who(receiver), Spot = spot, Kind = posedDps.KindOf((giver, receiver, spot)) });
        if(existing >= 0) presets[existing] = preset; else presets.Add(preset);
        return preset;
    }

    private void Saved(string name) {
        save();
        Say($"[Slappy & Grabby] DPS preset \"{name}\" saved.");
    }

    /// <summary>(IPC) These settings - and in GPose who's posed into whom - saved under that name, tied to no one new.</summary>
    internal void Save(string name, Settings source) {
        Store(name, source);
        Saved(name);
    }

    internal bool Remove(string? name) {
        if(Find(name) is not (var at and >= 0)) return false;
        Remove(at);
        return true;
    }

    private void Remove(int at) {
        if(config.DpsPresets is not { } presets) return;
        var gone = presets[at].Name;
        presets.RemoveAt(at);
        dpsPresetDelete = -1;   // (one being asked about: its place may be another's now)
        memory.Deleted(gone);
        save();
        Say($"[Slappy & Grabby] DPS preset \"{gone}\" deleted.");
    }

    /// <summary>(The DPS window, above its dropdowns) pick a preset to load it, save the settings as one, delete one.</summary>
    internal bool Draw(float scale, float width = 220f, bool big = false) {
        // (yours - kept in your settings even while a GPose actor's are being edited)
        config.DpsPresets ??= new List<DpsPreset>();
        var presets = config.DpsPresets;
        dpsPresetPicked = memory.Picked(presets);   // (follows whoever's settings are shown)
        var changed = false;
        ImGui.SetNextItemWidth(width * scale);
        if(ImGui.BeginCombo("##dpspresets", dpsPresetPicked >= 0 ? presets[dpsPresetPicked].Name : "Preset")) {
            if(presets.Count == 0) ImGui.TextDisabled("None saved yet.");
            for(var i = 0; i < presets.Count; i++) {
                ImGui.PushID(i);
                var deleteWidth = ImGui.CalcTextSize("Delete").X + ImGui.GetStyle().FramePadding.X * 2;
                var tied = PresetMemory.Tied(presets[i]);
                if(ImGui.Selectable($"{presets[i].Name}{(tied.Length > 0 ? $" ({tied})" : string.Empty)}", i == dpsPresetPicked, ImGuiSelectableFlags.None, new Vector2(ImGui.GetContentRegionAvail().X - deleteWidth - ImGui.GetStyle().ItemSpacing.X, 0))) {
                    memory.Tie(presets, presets[i]);
                    Load(presets[i], actorSettings.Editing);
                    memory.Took(presets[i].Name);
                    memory.Keep();
                    save();
                    changed = true;
                }
                ImGui.SameLine();
                if(ImGui.SmallButton("Delete")) { dpsPresetDelete = i; dpsPresetDeleteAsk = true; ImGui.CloseCurrentPopup(); }
                ImGui.PopID();
            }
            ImGui.EndCombo();
        }
        ImGui.SameLine();
        if(ImGui.Button((big ? "SAVE" : "Save") + "##dpspresetsave")) {
            dpsPresetName = dpsPresetPicked >= 0 ? presets[dpsPresetPicked].Name : $"Preset {presets.Count + 1}";
            ImGui.OpenPopup("##dpspresetname");
        }
        if(PluginTip.BeginPopup("##dpspresetname")) {
            ImGui.TextUnformatted(Client.IsGPosing && posedDps.All.Count > 0 ? "Save DPS settings and current GPose pairings as:" : "Save DPS settings as:");
            ImGui.SetNextItemWidth(220 * scale);
            if(ImGui.IsWindowAppearing()) ImGui.SetKeyboardFocusHere();
            var enter = ImGui.InputText("##dpspresetnameinput", ref dpsPresetName, 64, ImGuiInputTextFlags.EnterReturnsTrue);
            var name = dpsPresetName.Trim();
            var existing = presets.FindIndex(p => p.Name == name);
            if(existing >= 0) ImGui.TextDisabled("Name already exists; saving will overwrite it.");
            if(name.Length == 0) ImGui.BeginDisabled();
            if((ImGui.Button(existing >= 0 ? "Overwrite" : "Save") || enter) && name.Length > 0) {
                memory.Tie(presets, Store(name, actorSettings.Editing));
                memory.Took(name);
                memory.Keep();
                Saved(name);
                ImGui.CloseCurrentPopup();
            }
            if(name.Length == 0) ImGui.EndDisabled();
            ImGui.SameLine();
            if(ImGui.Button("Cancel##dpspresetcancel")) ImGui.CloseCurrentPopup();
            PluginTip.EndPopup();
        }
        // deleting one: asked first
        if(dpsPresetDeleteAsk) { dpsPresetDeleteAsk = false; ImGui.OpenPopup("##dpspresetdelete"); }
        if(PluginTip.BeginPopup("##dpspresetdelete")) {
            if(dpsPresetDelete < 0 || dpsPresetDelete >= presets.Count) ImGui.CloseCurrentPopup();
            else {
                ImGui.TextUnformatted($"Delete preset \"{presets[dpsPresetDelete].Name}\"? This can't be undone.");
                ImGui.Spacing();
                if(ImGui.Button("Delete##dpspresetyes", new Vector2(90 * scale, 0))) {
                    Remove(dpsPresetDelete);
                    ImGui.CloseCurrentPopup();
                }
                ImGui.SameLine();
                if(ImGui.Button("Cancel##dpspresetno", new Vector2(90 * scale, 0))) { dpsPresetDelete = -1; ImGui.CloseCurrentPopup(); }
            }
            PluginTip.EndPopup();
        } else if(!dpsPresetDeleteAsk) dpsPresetDelete = -1;   // (clicked away: not deleted)
        return changed;
    }
}
