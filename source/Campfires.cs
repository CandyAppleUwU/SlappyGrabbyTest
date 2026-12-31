using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A campfire: it burns, sparks fly, logs go on it, marshmallows go brown over it.</summary>
internal sealed class Campfires(GameParts parts, GameHub games, WaterFx fx) : Game(parts, games) {
    private sealed class Burning {
        internal float W { get; set; } internal float Bright { get; set; } = 1; internal double Fed { get; set; } = -99; internal double Out { get; set; } = -99; internal double[] LogAt { get; set; } = [-99, -99]; internal Vector3[] From { get; set; } = new Vector3[2];
        internal int Next { get; set; } internal double Seen { get; set; }
    }
    private sealed class Roasting {
        internal string Key { get; set; } = string.Empty; internal double Since { get; set; } internal int Told { get; set; } internal double EatsAt { get; set; } = -1; internal long Item { get; set; } internal int Stick { get; set; } = -1;
        internal bool Known { get; set; } internal bool Burnt { get; set; } internal float W { get; set; } internal Vector3 Tip { get; set; } internal Vector3 Hand { get; set; } internal float Long { get; set; } internal Quaternion Turn { get; set; } = Quaternion.Identity;
    }
    private readonly Dictionary<long, Burning> fires = new();
    private readonly Dictionary<nint, Roasting> roasts = ByAddress.Map<Roasting>();
    private string mine = string.Empty; private double mySince, myEats = -1; private Vector3 myFrom;
    internal const int Sticks = 6;
    private const float Golden = 9, Done = 15, Burnt = 30, Bites = 1.9f, Reach = 1.7f, Longest = 1.6f;   // (seconds over it; how long it's eaten; how far off one may be)
    private const float LogFlies = .75f;
    internal bool Any => fires.Count > 0 || roasts.Count > 0;
    internal string Mine => mine;

    private RpItem? Find(string key) { foreach(var item in props.All) if(!item.Going && item.P.Rig.Kind == "campfire" && PoolKey(item) == key) return item; return null; }
    private static Vector3 Middle(RpItem item, float up) => item.P.Grip.At + Vector3.UnitY * (up * item.P.Size);

    // ---- what's done at it
    internal void Roast(RpItem item) { if(SelfActor() is not { } me) return; if(!item.P.Lit) { rpSaid = "Light it first."; return; } if(Vector3.Distance(me.Position, item.P.Grip.At) > Reach * (.5f + .5f * item.P.Size)) { rpSaid = "Come closer to the fire."; return; } (mine, mySince, myEats, myFrom) = (PoolKey(item), RpClock, -1, me.Position); }
    /// <summary>Off the fire and into the mouth; done with it.</summary>
    internal void Eat() { if(mine.Length > 0 && myEats < 0) myEats = RpClock; }
    internal void Leave() => mine = string.Empty;
    /// <summary>How it is by now, for the button.</summary>
    internal string How => mine.Length == 0 || myEats >= 0 ? string.Empty : (float)(RpClock - mySince) switch { < Golden => "still white", < Done => "golden", < Burnt => "just right", _ => "burnt" };
    /// <summary>A log on it, from whoever threw it (0: it's just there).</summary>
    internal void Log(RpItem item, nint who) {
        var f = Of(item); var i = f.Next; f.Next = 1 - i; f.LogAt[i] = RpClock; f.From[i] = who != 0 && Root(who, out var at, out var turn, out var scale) ? at + (Vector3.UnitY * 1.0f + Vector3.Transform(new Vector3(-.25f, 0, .35f), turn)) * scale.Y : Middle(item, .8f);
        PlaySound("rp_log_toss", f.From[i], .22f, 12, who);
    }
    private Burning Of(RpItem item) { if(!fires.TryGetValue(item.P.Id, out var f)) fires[item.P.Id] = f = new() { W = item.P.Lit ? 1 : 0 }; f.Seen = RpClock; return f; }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        var now = RpClock;
        foreach(var item in props.All) {
            if(item.Going || item.P.Rig.Kind != "campfire" || !item.P.Placed) continue; var f = Of(item); var had = f.W; f.W = Math.Clamp(f.W + (item.P.Lit ? dt / 3.5f : -dt / 2.2f), 0, 1);
            f.Bright += ((1 + .55f * MathF.Exp(-(float)(now - f.Fed) * .07f)) - f.Bright) * (1 - MathF.Exp(-dt * 1.2f));
            for(var i = 0; i < 2; i++) if(f.LogAt[i] > 0 && now - f.LogAt[i] >= LogFlies && now - f.LogAt[i] - dt < LogFlies) { f.Fed = now; Sparks(item, item.P.Lit ? 60 : 0); PlaySound("rp_fire_log", item.P.Grip.At, .5f, 18); }
            if(!item.P.Lit && had > .25f && f.W <= .25f) for(var i = 0; i < 14; i++) fx.Steam(Middle(item, .25f), new(WaterFx.Some(-.2f, .2f), WaterFx.Some(.3f, .8f), WaterFx.Some(-.2f, .2f)), .08f, WaterFx.Some(.35f, .7f), WaterFx.Some(1.5f, 3.2f), .16f);
            if(f.W > .02f && item.Shown) { its.Effects.Sounds(item.P.Id, "rp_fire", Middle(item, .2f), .34f * f.W * f.Bright, 15, 0); Burns(item, f, dt); }
        }
        List<long>? old = null; foreach(var (id, f) in fires) if(now - f.Seen > 2) (old ??= []).Add(id); if(old != null) foreach(var id in old) fires.Remove(id);
        Roasts(now, dt);
    }
    // smoke, a spark now and then
    private void Burns(RpItem item, Burning f, float dt) {
        if(!CameraPosition(out var eye) || Vector3.Distance(eye, item.P.Grip.At) > 34) return; var k = item.P.Size;
        if(rpAir.NextSingle() < dt * 7 * f.W) fx.Steam(Middle(item, Air(.55f, .85f)) + new Vector3(Air(-.12f, .12f), 0, Air(-.12f, .12f)) * k, new(Air(-.06f, .06f), Air(.45f, .85f), Air(-.06f, .06f)), .07f * k, Air(.45f, .95f) * k, Air(2.6f, 4.8f), .060f);
        if(rpAir.NextSingle() < dt * 3.2f * f.W * f.Bright) Spark(Middle(item, Air(.2f, .45f)) + new Vector3(Air(-.12f, .12f), 0, Air(-.12f, .12f)) * k, .7f);
    }
    private void Sparks(RpItem item, int n) { for(var i = 0; i < n; i++) Spark(Middle(item, Air(.10f, .35f)) + new Vector3(Air(-.2f, .2f), 0, Air(-.2f, .2f)), Air(.8f, 1.8f)); }
    private void Spark(Vector3 at, float fast) => its.Effects.Puff(new SmokeAir.Puff { At = at, Go = new(Air(-.35f, .35f) * fast, Air(.8f, 1.9f) * fast, Air(-.35f, .35f) * fast), Life = Air(.7f, 2.2f), From = Air(.0022f, .0048f), To = .0008f, Thick = 1, Grow = 1, Stretch = 1, Light = 1, Rise = .35f, Drag = .7f, Sway = 1.1f, Hot = 3, Own = Air(0, 60) });

    /// <summary>Its flames: tongues that stand over the logs, each with a life of its own, and the glow round them (with the smoke).</summary>
    internal int Draw(SmokePuff[] puffs, int n, Vector3 anchor) {
        if(!CameraPosition(out var eye)) return n; var time = its.Effects.Time;
        foreach(var item in props.All) {
            if(item.P.Rig.Kind != "campfire" || !fires.TryGetValue(item.P.Id, out var f) || f.W < .02f || !item.Shown || Vector3.Distance(eye, item.DrawnAt) > 45) continue; var k = item.P.Size * (.55f + .45f * f.W) * MathF.Sqrt(f.Bright); var view = SafeNormal(eye - item.DrawnAt, Vector3.UnitZ);
            for(var i = 0; i < 11 && n + 1 < puffs.Length; i++) {
                // (each comes up, stands, is torn off; the ones in the middle higher)
                var own = i * 2.399f; var round = .165f * MathF.Sqrt((i + .5f) / 11); var (sin, cos) = MathF.SinCos(own); var life = time * (1.15f + .13f * (i % 4)) + i * .37f; var t = life - MathF.Floor(life); var tall = (.30f - .75f * round) * (.62f + .38f * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.25f))) * (1 + .16f * MathF.Sin(time * 9.1f + own * 3)); var lean = .05f * MathF.Sin(time * 1.7f + own) + .02f * MathF.Sin(time * 6.3f + own);
                var at = item.DrawnAt + new Vector3(cos * round + lean * .6f, .13f + tall * .75f, sin * round + .04f * MathF.Sin(time * 2.1f + own)) * k;
                puffs[n++] = new SmokePuff { At = at - anchor, Size = tall * .58f * k, Thick = f.W * (1 - .55f * t * t), Turn = lean * 2.4f + .16f * MathF.Sin(time * 5.1f + own), Own = own + MathF.Floor(life) * 1.3f, Stretch = 1.55f, Light = 1, Hot = 1 };
            }
            if(n + 1 < puffs.Length) puffs[n++] = new SmokePuff { At = item.DrawnAt + Vector3.UnitY * (.34f * k) + view * .10f - anchor, Size = 1.05f * k, Thick = .34f * f.W * Flicker(time, item.P.Id), Stretch = 1, Light = 1, Hot = 2 };
            // (a marshmallow that's caught)
            foreach(var r in roasts.Values) if(r.Item == item.P.Id && r.Burnt && r.W > .5f && r.EatsAt < 0 && n + 1 < puffs.Length) puffs[n++] = new SmokePuff { At = r.Tip + Vector3.UnitY * .035f - anchor, Size = .045f * (1 + .1f * MathF.Sin(time * 13)), Thick = .9f, Turn = .1f * MathF.Sin(time * 4), Own = r.Stick * 5, Stretch = 1.3f, Light = 1, Hot = 1 };
        }
        return n;
    }
    private static float Flicker(float time, long own) => .86f + .09f * MathF.Sin(time * 7.3f + own) + .06f * MathF.Sin(time * 13.1f + own * 2) + .05f * MathF.Sin(time * 23.7f);
    /// <summary>The light they throw on what's round them, for whoever draws that (Fireworks).</summary>
    internal void Shines(List<FireLight> into) {
        foreach(var item in props.All) if(item.P.Rig.Kind == "campfire" && item.Shown && fires.TryGetValue(item.P.Id, out var f) && f.W > .03f) {
            var time = its.Effects.Time; var strong = f.W * f.Bright * Flicker(time, item.P.Id); into.Add(new(Middle(item, .62f) + new Vector3(.05f * MathF.Sin(time * 5.7f), .04f * MathF.Sin(time * 8.1f), .05f * MathF.Cos(time * 6.3f)), 5.2f * item.P.Size, new Vector3(1f, .47f, .15f) * (.62f * strong)));
        }
    }

    // ---- marshmallows
    private void Roasts(double now, float dt) {
        var me = SelfActor()?.Address ?? 0; if(mine.Length > 0 && (me == 0 || Find(mine) is not { P.Lit: true } || myEats > 0 && now - myEats > Bites + .5 || !Root(me, out var at, out _, out _) || Vector3.Distance(at, myFrom) > .6f)) mine = string.Empty;
        foreach(var r in roasts.Values) r.Known = false;
        if(mine.Length > 0) One(me, Now);
        foreach(var pair in pairs.All) if(pair.Games.Around.Roast is { } said && pair.Owner is not 0 and var who) One(who, said);
        List<nint>? gone = null;
        foreach(var (who, r) in roasts) {
            r.W = Math.Clamp(r.W + (r.Known ? 1 : -1) * dt / .45f, 0, 1); if(r.W <= 0 && !r.Known || !ObjectAlive(who)) { (gone ??= []).Add(who); continue; }
            var burnt = now - r.Since > Burnt && r.EatsAt < 0; if(burnt && !r.Burnt) PlaySound("rp_roast_burn", r.Tip, .10f, 8, who); r.Burnt = burnt;
            if(r.EatsAt < 0 && now - r.Since > Golden && rpAir.NextSingle() < dt * (burnt ? 9 : 2)) fx.Steam(r.Tip, new(0, .16f, 0), .008f, .05f, 1.4f, burnt ? .22f : .07f);
        }
        if(gone != null) foreach(var who in gone) roasts.Remove(who);

        void One(nint who, in RoastSaid said) {
            if(!ObjectAlive(who) || Find(said.Key) is not { } item) return;
            if(!roasts.TryGetValue(who, out var r) || r.Key != said.Key || r.Told != said.Since) {
                var taken = 0; foreach(var other in roasts.Values) if(other.Item == item.P.Id && other != r) taken |= 1 << other.Stick; var free = 0; while(free < Sticks && (taken & 1 << free) != 0) free++; if(free == Sticks) return;
                roasts[who] = r = new() { Key = said.Key, Told = said.Since, Since = now - RoastSaid.Ago(said.Since, now, 900), Item = item.P.Id, Stick = free };
            }
            r.Known = true; if(said.Eats > 0 && r.EatsAt < 0) r.EatsAt = now - RoastSaid.Ago(said.Eats, now, Bites);
        }
    }
    /// <summary>The hand that has the stick: the right one, if there's nothing in it, else the left.</summary>
    private int SideOf(nint who) => props.Held(who, 1) == null ? 1 : props.Held(who, 0) == null ? 0 : -1;
    internal void Owners(HashSet<nint> into) { foreach(var who in roasts.Keys) into.Add(who); }
    internal bool Holds(nint who, int side) => roasts.TryGetValue(who, out var r) && r.Known && SideOf(who) == side;
    /// <summary>(The bone update) where that hand goes with it: out over the fire, then up to the mouth. The stick's wherever the hand is.</summary>
    internal LaidHand? Aim(nint who, int side, in RpArmView arm) {
        if(!roasts.TryGetValue(who, out var r) || !props.Find(r.Item, out var item) || LeanPoses.LeanArm(who, side, arm) is not { } b) return null;
        var way = side == 0 ? 1f : -1; var reach = arm.Length * arm.WorldScale; var now = RpClock; var t = (float)(now % 600) + r.Stick * 2.7f; Vector3 W(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), b.Frame);
        // over the flames, turned slowly between the fingers
        var fire = Middle(item, .52f) + new Vector3(.035f * MathF.Sin(t * .7f), .02f * MathF.Sin(t * 1.1f), .035f * MathF.Cos(t * .6f)); var made = item.P.Rig.Garden?.Length ?? .62f; if(item.P.Size > 1) fire += SafeNormal((b.Shoulder - fire) with { Y = 0 }, Vector3.UnitZ) * (.36f * (item.P.Size - 1)) - Vector3.UnitY * (.26f * (item.P.Size - 1));   // (a big one: over the side of it that's theirs)
        var size = reach / .47f; var from = b.Shoulder - Vector3.UnitY * (.16f * size); var out_ = fire - from; var long_ = Math.Clamp(out_.Length() - reach * .84f, made, made * Longest); var near = MathF.Min(out_.Length() - long_, reach * .86f); var hand = from + SafeNormal(out_, W(0, 0, 1)) * MathF.Max(near, reach * .45f); var tip = hand + SafeNormal(fire - hand, W(0, 0, 1)) * long_;
        if(r.EatsAt > 0 && its.Effects.MouthOf(who) is { } mouth) {
            // (blown on, then off the end of it in three bites)
            var e = SmoothStep(Math.Clamp((float)(now - r.EatsAt) / .55f, 0, 1)); var beside = b.Shoulder + W(way * .30f * size, -.30f * size, .34f * size); long_ += (made - long_) * e; var along = SafeNormal(mouth - beside, W(0, 1, 0)); var there = mouth - along * long_; if(Vector3.Distance(there, b.Shoulder) > reach * .97f) there = b.Shoulder + Vector3.Normalize(there - b.Shoulder) * (reach * .97f); hand = Vector3.Lerp(hand, there, e); tip = Vector3.Lerp(tip, there + SafeNormal(mouth - there, along) * long_, e); tip = hand + Vector3.Normalize(tip - hand) * long_;
        }
        var stick = Vector3.Normalize(tip - hand); (r.Tip, r.Hand, r.Long) = (tip, hand, long_); r.Turn = Quaternion.Normalize(FromTo(Vector3.UnitZ, stick) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, t * .8f));
        // (round it from beside: the knuckles out, the thumb along it)
        var outward = W(way, 0, 0); var palm = -(outward - stick * Vector3.Dot(outward, stick)); palm = SafeNormal(palm, W(-way, 0, 0)); var fingers = Vector3.Normalize(Vector3.Cross(stick, palm) * way);
        return Games.Cards.Bodies.CardAim(who, side, arm, new(hand, fingers, palm, Vector3.Normalize(W(way * .75f, -.75f, -.25f)), CardBodies.CardShape.Fist, CardBodies.CardTouch.Palm, .2f, r.EatsAt > 0));
    }

    // ---- its moving parts: what glows under the logs, those thrown on, the sticks
    internal Part[] Parts(RpItem item) {
        var n = 5 + 4 * Sticks; if(n < 40) n = 40; var parts = item.DrinkParts?.Length == n ? item.DrinkParts : item.DrinkParts = new Part[n]; for(var i = 0; i < n; i++) parts[i] = Part.Identity; var away = new Part(new(0, 0, -.4f), Quaternion.Identity, new(.0001f)); var f = Of(item); var now = RpClock; var g = item.P.Rig.Garden!; var p = item.P;
        if(f.W < .03f) parts[2] = away;
        var level = Quaternion.Inverse(p.Grip.Turn); Vector3 Own(Vector3 world) => Vector3.Transform(world - p.Grip.At, level) / p.Size;
        for(var i = 0; i < 2 && i < g.Logs.Length; i++) {
            var log = g.Logs[i]; var bone = (int)log[0]; var t = (float)(now - f.LogAt[i]) / LogFlies; if(t > 260) { parts[bone] = away; continue; } if(t >= 1) { var down = SmoothStep(Math.Clamp((t - 160) / 90, 0, 1)); if(down > 0) parts[bone] = new(new(0, 0, -.12f * down), Quaternion.Identity, new(1 - .55f * down)); continue; }
            var pin = new Vector3(log[1], log[2], log[3]); var from = Own(f.From[i]); var at = Vector3.Lerp(from, pin, t) + new Vector3(0, 0, 1.1f * t * (1 - t)); parts[bone] = Part.Map(pin, at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, (1 - t) * 4.2f), Vector3.One);
        }
        for(var i = 5; i < 5 + 4 * Sticks; i++) parts[i] = away;
        foreach(var r in roasts.Values) {
            if(r.Item != p.Id || r.Hand == default || r.W < .35f) continue; var first = 5 + 4 * r.Stick; var for_ = (float)(now - r.Since); var turn = Quaternion.Normalize(level * r.Turn); var at = Own(r.Hand); var one = new Part(at, turn, new(1 / p.Size, 1 / p.Size, r.Long / MathF.Max(g.Length, .1f) / p.Size));   // (a longer one for whoever sits further off)
            parts[first] = one;
            var left = r.EatsAt < 0 ? 1 : (now - r.EatsAt) switch { < .9 => 1, < 1.3 => .72f, < 1.7 => .42f, _ => 0 }; if(left <= 0) continue; var which = (r.EatsAt > 0 ? (float)(r.EatsAt - r.Since) : for_) switch { < Golden => 1, < Burnt => 2, _ => 3 }; var swell = 1 + .10f * Math.Clamp(for_ / Done, 0, 1); 
            parts[first + which] = new(at + Vector3.Transform(new Vector3(0, 0, r.Long - g.Length * left * swell), turn) / p.Size, turn, new(left * swell / p.Size));
        }
        return parts;
    }

    // ---- pairs
    private RoastSaid Now => new(mine, RoastSaid.Told(mySince), myEats < 0 ? 0 : RoastSaid.Told(myEats));
    internal string Say() => mine.Length > 0 && mine[0] != '#' && Now is var it ? string.Create(CultureInfo.InvariantCulture, $",\"roast\":[\"{mine}\",{it.Since},{it.Eats}]") : string.Empty;
    internal static RoastSaid? Hear(JsonElement d) =>
        d.TryGetProperty("roast", out var one) && one.ValueKind == JsonValueKind.Array && one.GetArrayLength() >= 3 && one[0].ValueKind == JsonValueKind.String && one[0].GetString() is { Length: > 0 and < 24 } key && one[1].NumInt32(out var since) && since is > 0 and <= 864000 && one[2].NumInt32(out var eats) && eats is >= 0 and <= 864000 ? new(key, since, eats) : null;
    internal void Off() { fires.Clear(); roasts.Clear(); mine = string.Empty; }
}

/// <summary>What the props ask of a campfire.</summary>
internal sealed class CampfireProps(GameParts its, GameHub Games) : TableGame {
    private Campfires Fires => Games.Around.Campfires;
    internal override bool Has(string kind) => kind == "campfire";
    internal override float Ahead => 1.6f;
    internal override void PutUp(RpItem item) => item.P.Size = TableSizing.Of(its.Config, item.P.Type);
    internal override void MenuOfYours(RpItem item, nint me) => TableSizing.Menu(its, item);
    /// <summary>(Nothing to colour on it)</summary>
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => ([], [], [], []);
    internal override string PutUpSays(string type) => "Click it to light it. Shift + drag moves it.";
    internal override bool Stirs(RpItem item) => true;
    internal override Part[] Parts(RpItem item) => Fires.Parts(item);
    internal override void Owners(HashSet<nint> into) => Fires.Owners(into);
    internal override bool Holds(nint who, int side) => Fires.Holds(who, side);
    internal override bool Aim(nint who, int side, in RpArmView arm, out LaidHand? to) { to = Fires.Aim(who, side, arm); return true; }
    internal override (string Name, Action Does)? First(RpItem item, int free) =>
        !item.P.Lit ? ("Light it", () => Games.Fire.LightsLow(item, free))
        : Fires.Mine.Length > 0 ? ("Eat it", Fires.Eat) : ("Roast a marshmallow", () => Fires.Roast(item));
    internal override void Menu(RpItem item, nint me) {
        if(ImGui.Selectable(item.P.Lit ? "Put it out" : "Light it by itself") && its.Owners.RpAdopt(item)) its.Props.Scene?.SetLit(me, item.P.Id, !item.P.Lit);
        if(ImGui.Selectable("Throw a log on")) Games.Around.Acts.Do(item, GardenAct.Log);
        if(item.P.Lit && Fires.Mine.Length == 0 && ImGui.Selectable("Roast a marshmallow")) Fires.Roast(item);
        if(Fires.Mine.Length > 0) { if(ImGui.Selectable("Eat it")) Fires.Eat(); if(ImGui.Selectable("Put the stick away")) Fires.Leave(); }
    }
}
