using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using SlappyProps;

using static GrabbySlappy.AroundSaid;

namespace GrabbySlappy;

/// <summary>A grill: what lies on it, how done each side is, turned with a spatula. Its owner keeps it; anybody else at it says what they do, and the owner's does it.</summary>
internal sealed class Grills(GameParts parts, GameHub games) : Game(parts, games) {
    internal sealed class Patty { public bool There, Over; public float Up, Down; public double Turned = -9; }   // (Over: its other side is up; Up, Down: how done the side is that was up, down as it was put on. 1 done, 2.2 burnt)
    internal sealed class Grill { public readonly Patty[] On = [new(), new(), new(), new(), new(), new()]; public float Sizzles; public double Seen; public string Said = string.Empty; }
    private const float Done = 15, Burnt = 2.2f, Turns = .52f, Near = 1.75f;   // (seconds a side takes)
    private readonly Dictionary<long, Grill> all = new();
    private readonly Dictionary<string, int> did = new();              // (each pair's: how much of what they did has been done here)
    private readonly List<(double At, long Item, int Spot)> due = [];
    private (string Key, int Count, Turning Act, int Spot) mine;

    internal Grill Of(RpItem item) { if(!all.TryGetValue(item.P.Id, out var g)) all[item.P.Id] = g = new(); g.Seen = RpClock; return g; }
    private static Vector3 SpotOf(RpItem item, int i) { var s = item.P.Rig.Spots[i]; return item.P.Grip.At + Vector3.Transform(new Vector3(s[0], s[1], s[2]) * item.P.Size, item.P.Grip.Turn); }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        var now = RpClock;
        for(var i = due.Count - 1; i >= 0; i--) if(now >= due[i].At) { var d = due[i]; due.RemoveAt(i); if(props.Find(d.Item, out var item)) Does(item, Turning.Flip, d.Spot); }
        foreach(var item in props.All) {
            if(item.Going || item.P.Rig.Kind != "grill") continue;
            var g = Of(item); var n = 0; var lit = item.P.Lit;
            foreach(var q in g.On) if(q.There) { n++; if(lit && now - q.Turned > Turns) { if(q.Over) q.Up = MathF.Min(q.Up + dt / Done, Burnt + .4f); else q.Down = MathF.Min(q.Down + dt / Done, Burnt + .4f); } }
            if(lit && n > 0 && (g.Sizzles -= dt) <= 0) { g.Sizzles = .92f; PlaySound("rp_grill_sizzle", SpotOf(item, 1), .16f + .03f * n, 12); }
            if(lit && item.Shown) Smokes(item, g, dt);
        }
        // what pairs did at yours
        foreach(var pair in pairs.All) if(pair.Games.Around.Grill is { } said) {
            var first = !did.TryGetValue(pair.Uid, out var had); did[pair.Uid] = said.Count; if(first || said.Count == had) continue;
            foreach(var item in props.All) if(item.From.Length == 0 && item.P.Rig.Kind == "grill" && PoolKey(item) == said.Key && config.RpShare) { if(said.Act == Turning.Flip) due.Add((now + SceneDishes.FlipAt * .6f, item.P.Id, said.Spot)); else Does(item, said.Act, said.Spot); }
        }
        // the spatulas: each to the one its holder's turning
        if(props.Scene != null) foreach(var item in props.All) if(item.P is { Type: "rp_spatula", Busy: true } p) {
            var spot = SelfActor()?.Address == (nint)p.Owner ? (mine.Key, mine.Spot) : pairs.For((nint)p.Owner)?.Games.Around.Grill is { } theirs ? (theirs.Key, theirs.Spot) : (string.Empty, 0);
            foreach(var grill in props.All) if(grill.P.Rig.Kind == "grill" && PoolKey(grill) == spot.Item1) p.Works.WorkAt = SpotOf(grill, spot.Item2);
        }
        if(all.Count > 0) { List<long>? gone = null; foreach(var (id, g) in all) if(now - g.Seen > 3) (gone ??= new()).Add(id); if(gone != null) foreach(var id in gone) all.Remove(id); }
    }
    private void Smokes(RpItem item, Grill g, float dt) {
        for(var i = 0; i < g.On.Length; i++) {
            var q = g.On[i]; if(!q.There) continue; var much = MathF.Max(q.Up, q.Down) > 1.6f ? 1f : .45f; if(rpAir.NextSingle() > dt * (2.2f + 5 * much)) continue;
            its.Effects.Puff(new SmokeAir.Puff { At = SpotOf(item, i) + new Vector3(Air(-.03f, .03f), .02f, Air(-.03f, .03f)), Go = new(Air(-.03f, .03f), Air(.16f, .30f), Air(-.03f, .03f)), Life = Air(1.4f, 2.8f), From = .018f, To = Air(.09f, .17f), Thick = (.10f + .13f * much) * Air(.7f, 1.2f), Grow = .8f, Turn = Air(-3, 3), Spin = Air(-.3f, .3f), Own = Air(0, 60), Stretch = 1.2f, Light = much > .9f ? .55f : .85f, Rise = .05f, Drag = .5f, Sway = .05f, Tile = 8 + rpAir.Next(4) });
        }
    }

    private void Does(RpItem item, Turning act, int spot) {
        var g = Of(item); if(spot < 0 || spot >= g.On.Length) return; var q = g.On[spot];
        switch(act) {
            case Turning.Put: if(!q.There) { (q.There, q.Over, q.Up, q.Down, q.Turned) = (true, false, 0, 0, -9); PlaySound("rp_grill_down", SpotOf(item, spot), .34f, 12); } break;
            case Turning.Take: q.There = false; break;
            case Turning.Flip: if(q.There) { q.Over = !q.Over; q.Turned = RpClock; PlaySound("rp_grill_flip", SpotOf(item, spot), .34f, 12); } break;
        }
    }
    /// <summary>You did that: at once here if it's yours, else its owner's told.</summary>
    private void I(RpItem item, Turning act, int spot) {
        mine = (PoolKey(item), mine.Count % 900 + 1, act, spot);
        if(item.From.Length > 0) { if(!item.Key.StartsWith('#')) return; } else if(act == Turning.Flip) due.Add((RpClock + SceneDishes.FlipAt - .07, item.P.Id, spot)); else Does(item, act, spot);
    }

    // ---- the mouse
    /// <summary>Which place the mouse is on.</summary>
    private int Under(RpItem item) {
        var mouse = ImGui.GetIO().MousePos; var best = -1; var far = 70f;
        for(var i = 0; i < item.P.Rig.Spots.Length; i++) if(GameGui.WorldToScreen(SpotOf(item, i), out var at) && Vector2.Distance(at, mouse) is var d && d < far) (best, far) = (i, d);
        return best;
    }
    internal (string, Action)? First(RpItem item, int free) {
        if(!item.P.Lit) return ("Light it", () => { if(RpAdopt(item) && SelfActor() is { } me) { props.Scene?.SetLit(me.Address, item.P.Id, true); PlaySound("rp_grill_light", SpotOf(item, 1), .4f, 12); } });
        var spot = Under(item); if(spot < 0) return null; var q = Of(item).On[spot];
        return !q.There ? ("Put a patty on", () => I(item, Turning.Put, spot)) : ("Turn it", () => Turn(item, spot));
    }
    /// <summary>Up to it, as near as the hand has to be, and over with it.</summary>
    private void With(RpItem held, RpItem item, int spot) {
        if(held.P.Side is not { } side) return; var at = SpotOf(item, spot); var hand = props.Scene?.Moves.Dishes.FlipReach(held.P.Id, at);
        its.Doings.RpUpTo(at, Props.RpSide(side), () => { I(item, Turning.Flip, spot); its.Doings.RpDo(held, Use.Flip, item.P.Id); }, hand);
    }
    /// <summary>With the spatula there is, or one lent for it.</summary>
    private void Turn(RpItem item, int spot) {
        if(SelfActor() is not { } me) return;
        if(its.Doings.RpHeldAs(me.Address, q => q.Type == "rp_spatula", out var held)) { With(held, item, spot); return; }
        I(item, Turning.Flip, spot);
        its.Doings.Dining.WithTool(me.Address, item, "rp_spatula", Use.Flip); due.RemoveAll(d => d.Item == item.P.Id && d.Spot == spot); if(item.From.Length == 0) due.Add((RpClock + SceneDishes.FlipAt - .07 + .55, item.P.Id, spot));
    }
    /// <summary>(The spatula's own button) whichever's most done on its lower side, at the grill before you.</summary>
    internal bool Works(RpItem held) {
        if(SelfActor() is not { } me) return false;
        foreach(var item in props.All) {
            if(item.Going || item.P.Rig.Kind != "grill" || Vector3.Distance(item.P.Grip.At, me.Position) > Near) continue; var g = Of(item); var best = -1; var most = -1f;
            for(var i = 0; i < g.On.Length; i++) if(g.On[i].There && (g.On[i].Over ? g.On[i].Up : g.On[i].Down) is var done && done > most) (best, most) = (i, done);
            if(best < 0) continue; With(held, item, best); return true;
        }
        return false;
    }
    internal void Menu(RpItem item, nint me) {
        var g = Of(item);
        if(ImGui.Selectable(item.P.Lit ? "Put the coals out" : "Light it") && RpAdopt(item)) props.Scene?.SetLit(me, item.P.Id, !item.P.Lit);
        if(ImGui.Selectable("Fill it with patties")) for(var i = 0; i < g.On.Length; i++) if(!g.On[i].There) { if(item.From.Length == 0) Does(item, Turning.Put, i); else { I(item, Turning.Put, i); break; } }
        var done = Array.FindIndex(g.On, q => q.There && q.Up >= .9f && q.Down >= .9f); ImGui.BeginDisabled(done < 0);
        if(ImGui.Selectable("Take a burger") && its.Doings.RpHandFor(me, item.P.Grip.At) is >= 0 and var side) { I(item, Turning.Take, done); its.Doings.Equip(me, side, "rp_burger", 1); }
        ImGui.EndDisabled();
        if(item.From.Length == 0 && ImGui.Selectable("Clear it")) foreach(var q in g.On) q.There = false;
    }

    // ---- as it's seen
    internal Part[] Parts(RpItem item) {
        const int n = 40; var parts = item.DrinkParts?.Length == n ? item.DrinkParts : item.DrinkParts = new Part[n]; var g = Of(item); var rig = item.P.Rig; var now = RpClock; for(var i = 0; i < 16; i++) parts[i] = Part.Identity;
        for(var i = 0; i < g.On.Length; i++) {
            var q = g.On[i]; var s = rig.Spots[i]; var pin = new Vector3(s[0], s[1], s[2] + .007f); var first = (int)rig.Cooks[0] + (int)rig.Cooks[1] * i;
            // (over: up in a bow, once round, down with a little shake)
            var t = Math.Clamp((float)(now - q.Turned) / Turns, 0, 1); var k = t * t * (3 - 2 * t); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI * ((q.Over ? 0 : 1) + k)); var up = new Vector3(0, -.03f * MathF.Sin(MathF.PI * t), .17f * 4 * t * (1 - t));
            for(var c = 0; c < 4; c++) {
                var side = c < 2 ? q.Up : q.Down; var cooked = c % 2 == 1; var there = q.There && cooked == side >= .55f; var shrunk = 1 - .10f * Math.Clamp(MathF.Min(q.Up, q.Down), 0, 1);
                parts[first + c] = there ? Part.Map(pin, pin + up, turn, new(shrunk, shrunk, 1)) : new(pin, Quaternion.Identity, new(.0001f));
            }
        }
        return parts;
    }

    // ---- pairs
    /// <summary>What lies on yours, how done: three signs each.</summary>
    internal string Says(RpItem item) {
        var g = Of(item); var text = new StringBuilder(20); foreach(var q in g.On) text.Append(!q.There ? 'x' : q.Over ? 'b' : 'a').Append((char)('0' + (int)MathF.Min(q.Up * 3, 9))).Append((char)('0' + (int)MathF.Min(q.Down * 3, 9)));
        return g.Said = text.ToString();
    }
    internal void Hears(RpItem item, string said) {
        var g = Of(item); if(said.Length != 18 || g.Said == said) return; g.Said = said;
        for(var i = 0; i < 6; i++) {
            char w = said[3 * i], u = said[3 * i + 1], d = said[3 * i + 2]; if(w is not ('x' or 'a' or 'b') || !char.IsAsciiDigit(u) || !char.IsAsciiDigit(d)) return; var q = g.On[i]; var over = w == 'b';
            if(w == 'x') { q.There = false; continue; }
            if(!q.There) (q.There, q.Over, q.Turned) = (true, over, -9); else if(q.Over != over) { q.Over = over; q.Turned = RpClock; PlaySound("rp_grill_flip", SpotOf(item, i), .34f, 12); }
            float up = (u - '0') / 3f, down = (d - '0') / 3f; if(MathF.Abs(q.Up - up) > .4f) q.Up = up; if(MathF.Abs(q.Down - down) > .4f) q.Down = down;
        }
    }
    internal string Say() => mine.Count > 0 && mine.Key.Length > 0 && mine.Key[0] != '#' ? string.Create(CultureInfo.InvariantCulture, $",\"gr\":[\"{mine.Key}\",{mine.Count},{(int)mine.Act},{mine.Spot}]") : string.Empty;
    internal static (string Key, int Count, Turning Act, int Spot)? Hear(JsonElement d) =>
        d.TryGetProperty("gr", out var one) && one.ValueKind == JsonValueKind.Array && one.GetArrayLength() >= 4 && one[0].ValueKind == JsonValueKind.String && one[0].GetString() is { Length: > 0 and < 24 } key && one[1].NumInt32(out var count) && count is > 0 and < 1000 && one[2].NumInt32(out var act) && act is >= 0 and <= 2 && one[3].NumInt32(out var spot) && spot is >= 0 and < 6 ? (key, count, (Turning)act, spot) : null;
    internal void Off() { all.Clear(); did.Clear(); due.Clear(); mine = default; }
}

/// <summary>What the props ask of a grill.</summary>
internal sealed class GrillProps(GameHub Games) : TableGame {
    private Grills Grills => Games.Around.Grills;
    internal override bool Has(string kind) => kind == "grill";
    internal override float Ahead => 1.3f;
    internal override string PutUpSays(string type) => "Click it to light it, then to put patties on and turn them. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => PartyDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => true;
    internal override Part[]? Parts(RpItem item) => Grills.Parts(item);
    internal override string Says(RpItem item) => Grills.Says(item);
    internal override void Hears(RpItem item, string said) => Grills.Hears(item, said);
    internal override (string Name, Action Does)? First(RpItem item, int free) => Grills.First(item, free);
    internal override void Menu(RpItem item, nint me) => Grills.Menu(item, me);
}
