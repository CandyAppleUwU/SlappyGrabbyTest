using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

/// <summary>An actor with settings of its own goes by those and never by yours: what's written of them is the same as if they were yours.</summary>
internal static class ActorsOwn {
    // (every setting said in it: one found no more means that this looks at less than it did)
    private const string Said =
        "BallDroop BallDroopMost BallLower BallPhysics BallsShrink BellyDepthFrom BellyDepthTo BellyFills BjGagSound BjGagVolume BjGags BjSuckSound BjSucks " +
        "BjVolume ButtholeGapes ButtholeOpens ButtholeStrength CumAmount CumColor CumDistanceMax CumDistanceMin CumDroplets CumRopeThickMax CumRopeThickMin " +
        "CumSplats CumSpread CumThickness CumTipAlong CumTipAlongF CumTipPitch CumTipPitchF CumTipSide CumTipSideF CumTipUp CumTipUpF CumTipYaw CumTipYawF " +
        "DangleNoLeft DangleNoRight DangleParts DangleStrength DangleStyle DpsOn DpsSpeed DripTipAlong DripTipSide DripTipUp Enabled FaceDrool FaceGiverStyle " +
        "FaceGiverTongue FaceLipRest FaceStrength FaceStyle FaceTongue FaceTongueLift FaceTongueRest FaceTongueSide FacesOn JiggleOn JigglePartStyle " +
        "JiggleStrength KnotAtCm KnotGiveCm KnotOn LipsOffset LipsOffsetSet MoanGender MoanOn MoanRate MoanVoice MoanVoiceMale MoanVolume MouthJaw MouthOpens " +
        "OralBob OralBobFrom OralBobSpeed OralBobTo OralLick OralLickGap OralLickLength OralLickSpeed OralLickVolume OralRimGap OralTongue PenisPhysicsOn " +
        "PenisSoftOut PenisSoftUp PenisSoftens PenisSwingDown PenisSwingSides PenisSwingUp PenisTip PenisTipF PenisTipSet PenisTipSetF PlapBoost PlapOn " +
        "PlapSound PussyGapes PussyOpens PussyStrength ReactOn ReactStrength RoomEcho ThroatDepthFrom ThroatDepthTo ThroatOn ThroatStrength TitsBob TitsDepth " +
        "TitsMirror TitsMove";

    public static void Run(Action<string, IReadOnlyList<string>, string> check) {
        var wrong = new List<string>();
        var h = Wire.Start();
        var actor = Headless.Someone("Invented Actor", 201, default).Address;
        var own = (IDictionary)h.Get("actorSettings.gposeSettings")!;
        string TextOf(object settings) {
            own[actor] = settings;
            h.Call("actorStyles.RebuildStyle", h.Get("actorSettings"), actor, true);
            return (string)h.Get("actorSettings.gposeSelfMirrorJson")!;
        }

        // (all of it said: nothing left out for being off or as it comes)
        foreach(var on in new[] { "Enabled", "DpsOn", "KnotOn", "MoanOn", "FacesOn", "FaceDrool", "ReactOn", "ThroatOn", "LipsOffsetSet", "BellyFills" }) h[on] = true;
        (h["DangleParts"], h["LipsOffset"], h["FaceLipRest"], h["FaceTongueRest"]) = (0xffff, new Vector3(.01f, .02f, .03f), new Vector3(.01f, .02f, .03f), new Vector3(.02f, .01f, .03f));
        Headless.Set(h.Its("bellies"), "bellyFillWant", .5f);
        // Exercise the dynamic level as well as the legacy belly target.
        h.Call("flood.FillFrom", 1, (nint)0);
        var found = new SortedSet<string>(StringComparer.Ordinal);
        foreach(var voice in new[] { 1, 2 }) {
            h["MoanGender"] = voice;
            var theirs = h.Call("actorSettings.CopyOf", h.Settings)!;
            var usual = TextOf(h.Settings);
            if(TextOf(theirs) != usual) wrong.Add("a copy of yours says something else");
            foreach(var f in Headless.SettingsType.GetFields().Where(f => !f.IsStatic && !f.IsLiteral && !f.IsInitOnly)) {
                var (mine, its) = (f.GetValue(h.Settings), f.GetValue(theirs));
                foreach(var other in Others(mine)) {
                    f.SetValue(h.Settings, other);
                    var wanted = TextOf(h.Settings);
                    f.SetValue(h.Settings, mine);
                    f.SetValue(theirs, (other as Array)?.Clone() ?? other);
                    var now = TextOf(theirs);
                    f.SetValue(theirs, its);
                    if(wanted != usual) found.Add(f.Name);
                    if(now != wanted) { wrong.Add($"{f.Name}: yours is taken for the actor's"); break; }
                    // (...and the other way about: yours changed, theirs not)
                    f.SetValue(h.Settings, other);
                    now = TextOf(theirs);
                    f.SetValue(h.Settings, mine);
                    if(now != usual) { wrong.Add($"{f.Name}: yours changed, and the actor's with it"); break; }
                }
            }
        }
        foreach(var name in Said.Split(' ').Except(found)) wrong.Add($"{name}: not said any more, or not found");
        check("an actor's own settings are said, not yours", wrong, $"{found.Count} settings, each of them other than yours");

        // (a speed of yours changed while it goes, the actor's set to another, or to the same: theirs is as set, and yours goes on)
        wrong.Clear();
        const int Bob = 2;
        h["OralBobSpeed"] = 40f;
        var (live, when) = ((float[])h.Get("rateLive|dpsRates.rateLive")!, (float[])h.Get("rateLiveSetting|dpsRates.rateLiveSetting")!);
        var speeds = h.Call("actorSettings.CopyOf", h.Settings)!;
        foreach(var set in new[] { 40f, 90f }) {
            (live[Bob], when[Bob]) = (77f, 40f);
            Headless.Set(speeds, "OralBobSpeed", set);
            TextOf(speeds);
            var style = ((IDictionary)h.Get("actorSettings.gposeStyles")!)[actor]!;
            var mouth = (System.Runtime.CompilerServices.ITuple)Headless.PairValue(style, "Oral")!;
            if(mouth[1] is not float bobs || bobs != set) wrong.Add($"set to {set}: theirs goes at {mouth[1]}");
            if(h.Call("RateNow|dpsRates.RateNow", Bob, h.Settings) is not 77f) wrong.Add($"theirs set to {set}: yours no longer goes at 77");
        }
        // (the actor has its settings already, before its look is made)
        Headless.Answer("IClientState.IsGPosing", _ => true);
        try {
            h.Call("actorSettings.SetStyle", actor, null, null);
            Headless.Set(speeds, "OralBobSpeed", 65f);
            var mouth = (System.Runtime.CompilerServices.ITuple)h.Call("oral.SetOf", actor)!;
            if(mouth[1] is not 65f) wrong.Add($"before its look is made the actor bobs at {mouth[1]} instead of 65");
        } finally { Headless.Answer("IClientState.IsGPosing", _ => false); }
        check("a speed you've changed while it goes is yours alone", wrong, "so it is");
        Presets(check);
        Mirror(check);
        Yourself(check);
        Roles(check);
    }

    private static void Roles(Action<string, IReadOnlyList<string>, string> check) {
        var wrong = new List<string>();
        var copy = Headless.Someone("Testa Probe", 201, default);
        var other = Headless.Someone("Invented Actor", 202, default);
        Headless.Around(Headless.Someone("Testa Probe", 0, default), copy, other);
        var h = Headless.Start();
        var posing = false;
        void Pose(bool on) { posing = on; h.Call("gposeSession.UpdateGposeProfiles|UpdateGposeProfiles"); }
        var rows = new List<(nint, string)> { (copy.Address, "Testa Probe"), (other.Address, "Invented Actor") };
        var part = Headless.Kind("SceneRoles")!.GetNestedType("Part", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!;
        var remembered = (IDictionary)Headless.SettingsType.GetField("SceneRoleByActor")!.GetValue(h.Settings)!;
        void Drawn() => h.Call("dpsWindow.strip.roles.Update", rows);
        void Picked(nint who, string what) => h.Call("dpsWindow.strip.roles.Pick", who, Enum.Parse(part, what));
        void Are(string when, nint giver, nint receiver) {
            var (g, r) = ((nint)h.Call("dpsWindow.strip.roles.get_Giver")!, (nint)h.Call("dpsWindow.strip.roles.get_Receiver")!);
            string Name(nint who) => who == 0 ? "nobody" : who == copy.Address ? "you" : "them";
            if(g != giver || r != receiver) wrong.Add($"{when}: {Name(g)} gives and {Name(r)} receives");
        }
        Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => true);
        Headless.Answer("IClientState.IsGPosing", _ => posing);
        Headless.Answer("ITargetManager.GPoseTarget", _ => copy);
        try {
            h["Enabled"] = true;
            Pose(true);
            // (the bodies as ticked - a skin read can't be had here)
            h["IHavePenis"] = true;
            h.Call("actorSettings.Edit", other.Address);
            Headless.Set(h.Call("actorSettings.Of", other.Address)!, "IHavePussy", true);
            Drawn();
            Are("guessed off their bodies", copy.Address, other.Address);
            if(remembered.Count != 0) wrong.Add("a guess alone was remembered");
            h.Call("dpsWindow.strip.roles.Used");
            if(remembered["Testa Probe"] as string != "Giver" || remembered["Invented Actor"] as string != "Receiver") wrong.Add("what a scene was made with wasn't remembered");

            Picked(other.Address, "Giver");
            Picked(copy.Address, "Receiver");
            Are("picked by hand", other.Address, copy.Address);
            Pose(false);
            Pose(true);
            Drawn();
            Are("the next GPose", other.Address, copy.Address);

            // (the first in the table had it, and was last to lose it: not given back over who has it now)
            Picked(copy.Address, "Giver");
            Picked(other.Address, "Giver");
            Pose(false);
            Pose(true);
            Drawn();
            Are("taken off somebody, then the next GPose", other.Address, 0);

            Pose(false);
            remembered.Clear();
            remembered["Invented Actor"] = "Receiver";
            (h["IHavePenis"], h["IHavePussy"]) = (false, true);
            Pose(true);
            Drawn();
            Are("had last, against a guess", 0, other.Address);
        } finally {
            Headless.Answer("ITargetManager.GPoseTarget", _ => null!);
            Headless.Answer("IClientState.IsGPosing", _ => false);
            Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => false);
            Headless.Around();
        }
        check("giver and receiver are guessed, then as each last had it", wrong, "so they are");
    }

    private static void Yourself(Action<string, IReadOnlyList<string>, string> check) {
        var wrong = new List<string>();
        var copy = Headless.Someone("Testa Probe", 201, default);
        var other = Headless.Someone("Invented Actor", 202, default);
        Headless.Around(Headless.Someone("Testa Probe", 0, default), copy, other);
        var h = Headless.Start();
        static float Speed(object settings) => (float)Headless.SettingsType.GetField("DpsSpeed")!.GetValue(settings)!;
        string On() => (string)h.Call("dpsPresets.memory.Active", (nint)0)!;
        void Picked(string name) { h.Call("dpsPresets.memory.Took", name); h.Call("dpsPresets.memory.Keep"); }
        var posing = false;
        void Pose(bool on) { posing = on; h.Call("gposeSession.UpdateGposeProfiles|UpdateGposeProfiles"); }
        Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => true);
        Headless.Answer("IClientState.IsGPosing", _ => posing);
        Headless.Answer("ITargetManager.GPoseTarget", _ => copy);
        try {
            (h["Enabled"], h["DpsSpeed"]) = (true, .5f);
            h.Call("dpsPresets.Save|Save", "Slow", h.Settings);
            (h["DpsSpeed"]) = .75f;
            Picked("Mine");
            Pose(true);

            h.Call("actorSettings.FollowGposeTarget");
            if(h.Call("actorSettings.get_Editing") != h.Settings || (bool)h.Call("actorSettings.HasOwn", copy.Address)!)
                wrong.Add("your copy, targeted, got settings of its own");
            if((nint)h.Call("actorSettings.EditedAs", copy.Address)! != 0 || (nint)h.Call("actorSettings.EditedAs", other.Address)! != other.Address)
                wrong.Add("your copy isn't taken as you, or someone else is");
            h["DpsSpeed"] = 1.25f;
            if(Speed(h.Call("actorSettings.Of", copy.Address)!) != 1.25f) wrong.Add("your copy missed a change made in GPose");
            h["gposePuppet"] = other.Address;
            if((string)h.Call("dpsPresets.keys.Self")! != "Testa Probe") wrong.Add("yours were named after whoever you pose as");
            h["gposePuppet"] = (nint)0;

            Picked("Picked");
            h["DpsSpeed"] = 1.5f;   // (changed after it, with no preset: put back to what was picked)
            Pose(false);
            if(Speed(h.Settings) != 1.25f || On() != "Picked") wrong.Add($"a preset picked in GPose didn't last: {Speed(h.Settings)}, {On()}");

            Pose(true);
            h["DpsSpeed"] = 1.5f;
            if(h.Ipc["GrabbySlappy.Gpose.Preset.Load"].Answers!.DynamicInvoke("Slow") is not true || Speed(h.Settings) != .5f || On() != "Slow")
                wrong.Add($"loaded over IPC it isn't said to be on: {Speed(h.Settings)}, {On()}");
            Pose(false);
            if(Speed(h.Settings) != 1.25f || On() != "Picked") wrong.Add($"one loaded over IPC stayed: {Speed(h.Settings)}, {On()}");
        } finally {
            h["gposePuppet"] = (nint)0;
            Headless.Answer("ITargetManager.GPoseTarget", _ => null!);
            Headless.Answer("IClientState.IsGPosing", _ => false);
            Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => false);
            Headless.Around();
        }
        check("in GPose you're yourself: your own settings and presets", wrong, "a preset picked there lasts, the rest is put back");
    }

    private static void Mirror(Action<string, IReadOnlyList<string>, string> check) {
        var wrong = new List<string>();
        var h = Wire.Start();
        var copy = Headless.Someone("Invented Self", 201, default);
        var puppet = Headless.Someone("Invented Actor", 202, default);
        Headless.Around(Headless.Someone("Invented Self", 0, default), copy, puppet);
        Headless.Answer("IClientState.IsGPosing", _ => true);
        Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => true);
        var styles = (IDictionary)h.Get("actorSettings.gposeStyles")!;
        object? MirrorNow() {
            h["actorSettings.gposeSelfMirroredAt"] = Environment.TickCount64 - 500;
            h.Call("actorSettings.GposeSelfMirror", h.Call("store.get_Changes"));
            return styles[copy.Address];
        }
        try {
            (h["gposePuppet"], h["Enabled"], h["DpsOn"], h["BellyFills"]) = (puppet.Address, true, true, true);
            var first = MirrorNow();
            // (this changes the text sent to pairs, but isn't a setting of the copy's)
            Headless.Set(h.Its("bellies"), "bellyFillWant", .5f);
            if(first == null || MirrorNow() != first) wrong.Add("the copy's look was lost with no settings changed");
            if(h.Ipc["GrabbySlappy.Dps.SetSpeed"].Answers!.DynamicInvoke(1.25f) is not true ||
               MirrorNow() is not { } faster || Headless.PairValue(faster, "DpsSpeed") is not 1.25f)
                wrong.Add("the copy missed a speed set without saving");
            h["DpsOn"] = false;
            h.Call("Save");
            if(MirrorNow() is not { } off || Headless.PairValue(off, "DpsSpeed") is not 1f)
                wrong.Add("the copy missed a saved change");
        } finally {
            h["gposePuppet"] = (nint)0;
            Headless.Answer("IClientState.IsGPosing", _ => false);
            Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => false);
            Headless.Around();
        }
        check("your GPose copy follows your settings while you pose as another", wrong, "its look lasts until a change");
    }

    private static void Presets(Action<string, IReadOnlyList<string>, string> check) {
        var wrong = new List<string>();
        var actor = Headless.Someone("Invented Actor", 201, default);
        Headless.Around(Headless.Someone("Testa Probe", 0, default), actor);
        var h = Headless.Start();
        bool Preset(string action) => h.Ipc["GrabbySlappy.Gpose.Preset." + action].Answers!.DynamicInvoke("Test") is true;
        static float Speed(object settings) => (float)Headless.SettingsType.GetField("DpsSpeed")!.GetValue(settings)!;
        (h["Enabled"], h["DpsSpeed"]) = (true, .75f);
        var posing = true;
        Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => true);
        Headless.Answer("IClientState.IsGPosing", _ => posing);
        try {
            h.Call("gposeSession.UpdateGposeProfiles|UpdateGposeProfiles");
            h.Call("actorSettings.Edit", actor.Address);
            var own = h.Call("actorSettings.Of", actor.Address)!;
            Headless.Set(own, "DpsSpeed", .5f);
            h["DpsSpeed"] = 1.25f;
            if(!Preset("Save") || h.Call("actorSettings.get_Editing") != own) wrong.Add("save failed or changed who's picked");
            h["DpsSpeed"] = 1.5f;
            if(!Preset("Load") || Speed(h.Settings) != 1.25f) wrong.Add("your speed wasn't loaded");
            if(h.Call("actorSettings.get_Editing") != own || Speed(own) != .5f) wrong.Add("load changed the actor or its speed");

            posing = false;
            h.Call("gposeSession.UpdateGposeProfiles|UpdateGposeProfiles");
            if(Speed(h.Settings) != .75f) wrong.Add("your speed from before GPose wasn't put back");
            posing = true;
            if(Preset("Load")) wrong.Add("loaded before your settings were kept apart");
            h.Call("gposeSession.UpdateGposeProfiles|UpdateGposeProfiles");
            if(h.Call("actorSettings.Of", actor.Address) != h.Settings) wrong.Add("the actor kept its settings into the next GPose");
            if(!Preset("Load") || Speed(h.Settings) != 1.25f) wrong.Add("the preset didn't last");
        } finally {
            Headless.Answer("IClientState.IsGPosing", _ => false);
            Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => false);
            Headless.Around();
        }
        check("IPC saves and loads yours while an actor's settings are shown", wrong, "only the preset lasts beyond GPose");
    }

    /// <summary>What else it could be: a few, as one alone may be past what's kept to.</summary>
    private static IEnumerable<object> Others(object? value) => value switch {
        bool on => [!on],
        int n => [n + 1, n - 1, n ^ 1],
        float n => [n * 1.25f + .1f, n * .5f, n - 1f],
        Vector3 v => [v * .5f + new Vector3(.01f, .02f, .03f)],
        bool[] all => [Array.ConvertAll(all, on => !on)],
        int[] all => [Array.ConvertAll(all, n => n + 1), Array.ConvertAll(all, n => n - 1)],
        float[] all => [Array.ConvertAll(all, n => n * .5f + .1f)],
        _ => [],
    };
}
