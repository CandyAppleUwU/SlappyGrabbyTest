using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Bulbs on a string between two poles: on, off, by turns; the glow round each, the light they throw.</summary>
internal sealed class StringLights(GameParts its) {
    private const int Bulbs = 19, Groups = 3; private const float High = 2.55f, Sag = 1.55f, Far = 30;
    private static readonly Vector3 Warm = new(1f, .74f, .42f);

    internal bool Any { get { foreach(var item in its.Props.All) if(item.P.Lit && item.P.Rig.Kind == "strings" && item.Shown) return true; return false; } }
    /// <summary>One bulb, where it hangs. (As it's built: tools for props, garden.py)</summary>
    private static Vector3 Bulb(int i, float long_) { var x = -long_ / 2 + long_ * (i + 1) / (Bulbs + 1); return new(x, 0, High - .07f - .46f * (1 - (MathF.Cosh(Sag * x / (long_ / 2)) - 1) / (MathF.Cosh(Sag) - 1)) - .10f); }
    /// <summary>That third of them is on just now.</summary>
    internal static bool On(Prop p, int group) => p.Lit && (p.Pose == 0 || (int)(Pools.Tide / .9f) % Groups != group);

    internal int Draw(SmokePuff[] puffs, int n, Vector3 anchor) {
        if(!CameraPosition(out var eye)) return n;
        foreach(var item in its.Props.All) {
            var p = item.P; if(!p.Lit || p.Rig.Kind != "strings" || !item.Shown || Vector3.Distance(eye, item.DrawnAt) > Far) continue;
            for(var i = 0; i < Bulbs && n < puffs.Length; i++) { if(!On(p, i % Groups)) continue; var at = item.DrawnAt + Vector3.Transform(Bulb(i, p.Rig.Garden!.Length) * p.Size, item.DrawnTurn); var view = SafeNormal(eye - at, Vector3.UnitZ); puffs[n++] = new SmokePuff { At = at + view * .035f - anchor, Size = .13f * p.Size, Thick = .34f, Stretch = 1, Light = 1, Hot = 2 }; }
        }
        return n;
    }
    /// <summary>What they throw on the ground and whoever's under them: three lights along it are enough.</summary>
    internal void Shines(List<FireLight> into) {
        foreach(var item in its.Props.All) { var p = item.P; if(!p.Lit || p.Rig.Kind != "strings" || !item.Shown) continue; var much = p.Pose == 0 ? 1 : .67f; for(var i = 0; i < 3; i++) into.Add(new(item.DrawnAt + Vector3.Transform(Bulb(4 + i * 5, p.Rig.Garden!.Length) * p.Size, item.DrawnTurn), 3.4f * p.Size, Warm * (.17f * much))); }
    }
}

/// <summary>What the props ask of them.</summary>
internal sealed class StringProps(GameParts its, GameHub Games) : TableGame {
    private static readonly Part Away = new(new(0, 0, 1), Quaternion.Identity, new(.0001f));
    internal override bool Has(string kind) => kind == "strings";
    internal override bool Several => true;
    internal override float Ahead => 2.6f;
    internal override void PutUp(RpItem item) { item.P.Size = TableSizing.Of(its.Config, item.P.Type); if(SelfActor() is { } me) its.Props.Scene?.SetLit(me.Address, item.P.Id, true); }
    internal override Vector3 Beside(Vector3 spot, Quaternion turn) => Games.Around.Beside(spot, turn, "strings", 5);
    internal override void MenuOfYours(RpItem item, nint me) => TableSizing.Menu(its, item);
    internal override string PutUpSays(string type) => "Click it to switch it off or on. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => GardenDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => item.P.Lit && item.P.Pose > 0;
    internal override (string Name, Action Does)? First(RpItem item, int free) => (item.P.Lit ? "Switch it off" : "Switch it on", () => Switch(item));
    private void Switch(RpItem item) { if(SelfActor() is { } me && its.Owners.RpAdopt(item)) its.Props.Scene?.SetLit(me.Address, item.P.Id, !item.P.Lit); }
    internal override void Menu(RpItem item, nint me) { var turns = item.P.Pose == 1; if(ImGui.Checkbox("They take turns", ref turns)) TubLook.Set(its, item, me, turns ? 1 : 0); }
    /// <summary>Each bulb's there twice: lit and not (bones 2 to 4, 5 to 7).</summary>
    internal override Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; for(var i = 0; i < 16; i++) parts[i] = Part.Identity;
        for(var i = 0; i < 3; i++) parts[StringLights.On(item.P, i) ? 5 + i : 2 + i] = Away; return parts;
    }
}
