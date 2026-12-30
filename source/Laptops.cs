using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A laptop: shut under an arm, open once it's put down. Whoever's before it can type at it; lines come up on its screen as they do.</summary>
internal sealed class Laptops(GameParts parts, GameHub games) : Game(parts, games) {
    private const float Near = 1.15f;
    internal sealed class Typist { public string Key = string.Empty; public double Since; public bool Known; public long Item; }
    private readonly Dictionary<nint, Typist> at = ByAddress.Map<Typist>();
    private readonly Dictionary<long, (float Open, float Lines, double Seen)> screens = new();
    /// <summary>The one you're typing at. Empty: none.</summary>
    internal string Mine { get; private set; } = string.Empty;
    private Vector3 from;

    private RpItem? Find(string key) { foreach(var item in props.All) if(!item.Going && item.P.Rig.Kind == "laptop" && item.P.Placed && PoolKey(item) == key) return item; return null; }
    private static Vector3 KeysOf(Prop p) { var k = p.Rig.Keys; return p.World(new(0, k[1], k[2])); }
    internal void Click(RpItem item) {
        if(Mine == PoolKey(item)) { Mine = string.Empty; return; }
        if(SelfActor() is not { } me) return;
        if(Vector3.Distance(KeysOf(item.P), me.Position + Vector3.UnitY * .7f) > Near + .5f) { rpSaid = "Step closer."; return; }
        (Mine, from) = (PoolKey(item), me.Position);
    }
    internal bool By(RpItem item) { foreach(var t in at.Values) if(t.Item == item.P.Id) return true; return false; }

    internal void Step(float dt) {
        var now = RpClock; if(Mine.Length > 0 && (SelfActor() is not { } me || Find(Mine) == null || Vector3.Distance(me.Position, from) > .5f || PassedOut.Me)) Mine = string.Empty;
        foreach(var t in at.Values) t.Known = false;
        if(Mine.Length > 0 && SelfActor() is { } self) On(self.Address, Mine);
        foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Games.Around.Laptop is { } key) On(pair.Owner, key);
        List<nint>? gone = null; foreach(var (who, t) in at) if(!t.Known || !ObjectAlive(who)) (gone ??= new()).Add(who); if(gone != null) foreach(var who in gone) at.Remove(who);
        // (what they type is what they look at, now and then)
        foreach(var (who, t) in at) if(props.Find(t.Item, out var on)) RpLookTo(who, on.P.World(new(0, on.P.Rig.Hinge[1] - .03f, on.P.Rig.Hinge[2] + .07f)), .25f);
        foreach(var item in props.All) {
            if(item.P.Rig.Kind != "laptop") continue; screens.TryGetValue(item.P.Id, out var s); var typed = By(item);
            var ease = 1 - MathF.Exp(-dt * (item.P.Placed ? 2.6f : 6)); s.Open += ((item.P.Placed ? 1 : 0) - s.Open) * ease; if(s.Open > .999f) s.Open = 1; if(typed) s.Lines += dt * 1.15f; s.Seen = now; screens[item.P.Id] = s;
            if(typed && rpAir.NextSingle() < dt * 7.5f) PlaySound("rp_key_" + (1 + rpAir.Next(3)), KeysOf(item.P), Air(.05f, .10f), 6);
        }
        void On(nint who, string key) {
            if(Find(key) is not { } item || !ObjectAlive(who)) return; if(!at.TryGetValue(who, out var t) || t.Key != key) at[who] = t = new() { Key = key, Since = now }; (t.Known, t.Item) = (true, item.P.Id);
        }
    }

    // ---- the hands: each on its half of the keys, one finger down after another, now and then a stop to read
    internal bool Holds(nint who, int side) => at.TryGetValue(who, out var t) && RpClock - t.Since > .10 + .13 * side && props.Held(who, side) == null;
    internal LaidHand? Aim(nint who, int side, in RpArmView arm) {
        if(!at.TryGetValue(who, out var t) || !props.Find(t.Item, out var item)) return null; var p = item.P; var k = p.Rig.Keys; var way = side == 0 ? 1f : -1; var time = (float)(RpClock - t.Since) + side * .37f;
        // (it faces whoever's before it: its keys' near edge to them, -y)
        float spell = time % 9.5f, on = spell < 7.4f ? 1 : 0, beat = MathF.Sin(time * 15.7f + side * 2) * .5f + MathF.Sin(time * 9.1f + side) * .5f, wander = MathF.Sin(time * 1.9f + side * 3);
        var spot = p.World(new(-way * k[0] * 1.05f + .014f * wander * on, k[1] - .006f + .010f * MathF.Sin(time * 2.7f + side), k[2] + .010f + .007f * MathF.Max(0, beat) * on)); Vector3 W(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), p.Grip.Turn);
        return Games.Cards.Bodies.CardAim(who, side, arm, new(spot, Vector3.Normalize(W(way * .22f, .93f, -.22f)), Vector3.Normalize(W(0, -.25f, -.97f)), Vector3.Normalize(W(-way * .75f, -.45f, -.55f)), CardBodies.CardShape.Drum, CardBodies.CardTouch.Tip, .5f, true));
    }

    internal Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; for(var i = 0; i < 16; i++) parts[i] = Part.Identity; screens.TryGetValue(item.P.Id, out var s); var r = item.P.Rig;
        var hinge = new Vector3(r.Hinge[0], r.Hinge[1], r.Hinge[2]); var open = SmoothStep(s.Open); var lid = Part.Map(hinge, hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, r.Opens * (1 - open)), Vector3.One); parts[2] = lid;
        // what's on its screen: a line after another, as far as it's got; the page goes blank and begins again
        int first = (int)r.Writes[0][0], cursor = (int)r.Writes[0][1], n = r.Writes.Length - 1; var typed = s.Lines % (n + 1.5f); var at_ = MathF.Min(typed, n - .001f); var line = (int)at_;
        for(var i = 0; i < n; i++) { var w = r.Writes[1 + i]; var k = open < .97f ? 0 : Math.Clamp(typed - i, 0, 1); var pin = new Vector3(w[0], hinge.Y, hinge.Z); parts[first + i] = k < .02f ? new(hinge, Quaternion.Identity, new(.0001f)) : Part.Map(pin, pin, Quaternion.Identity, new(k, 1, 1)); }
        var shows = open >= .97f && (By(item) || RpClock % 1.06 < .56); var here = r.Writes[1 + line]; var next = r.Writes[1]; parts[cursor] = shows ? Part.Move(Along(here[2] - next[2]) + new Vector3((here[1] - here[0]) * Math.Clamp(typed - line, 0, 1), 0, 0)) : new(hinge, Quaternion.Identity, new(.0001f));
        return parts;
        // (down its screen, that leans back)
        Vector3 Along(float down) { var (sin, cos) = MathF.SinCos(r.Opens); return new(0, down * cos, -down * sin); }
    }

    internal string Say() => Mine.Length > 0 && Mine[0] != '#' ? $",\"lap\":\"{Mine}\"" : string.Empty;
    internal static string? Hear(JsonElement d) => d.TryGetProperty("lap", out var one) && one.ValueKind == JsonValueKind.String && one.GetString() is { Length: > 0 and < 24 } key ? key : null;
    internal bool Any => at.Count > 0 || Mine.Length > 0;
    internal void Off() { at.Clear(); screens.Clear(); Mine = string.Empty; }
}

/// <summary>What the props ask of a laptop.</summary>
internal sealed class LaptopProps(GameHub Games) : TableGame {
    private Laptops Laptops => Games.Around.Laptops;
    internal override bool Has(string kind) => kind == "laptop";
    internal override bool Several => true;
    internal override bool Stirs(RpItem item) => true;
    internal override bool Played(RpItem item) => Laptops.By(item);
    internal override Part[]? Parts(RpItem item) => Laptops.Parts(item);
    internal override (string Name, Action Does)? First(RpItem item, int free) => (Laptops.Mine == Game.PoolKey(item) ? "Stop typing" : "Type", () => Laptops.Click(item));
    internal override bool Holds(nint who, int side) => Laptops.Holds(who, side);
    internal override bool Aim(nint who, int side, in RpArmView arm, out LaidHand? to) { to = Laptops.Aim(who, side, arm); return true; }
    internal override float Comes => 1.35f;
}
