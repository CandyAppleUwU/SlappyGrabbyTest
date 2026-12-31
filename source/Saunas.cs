using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How a sauna's set (Prop.Pose): dry and hot, or full of steam.</summary>
internal readonly record struct SaunaLook(bool Steams) {
    internal static SaunaLook Of(int pose) => new((pose & 1) != 0);
    internal int Pose => Steams ? 1 : 0;
}

/// <summary>A sauna: how hot, how much steam, the ladle and the stones, its door; which of its walls are out of the way for whoever looks in.</summary>
internal sealed class Saunas(GameParts parts, GameHub games, WaterFx fx) : Game(parts, games) {
    private sealed class Room {
        internal float Burst { get; set; } internal float Steam { get; set; } internal float Door { get; set; } internal float[] Walls { get; } = new float[8]; internal double LadleAt { get; set; } = -99; internal double Seen { get; set; }
        internal nint By { get; set; } internal bool Hissed { get; set; } internal Vector3 Hand { get; set; }
    }
    private readonly Dictionary<long, Room> rooms = new();
    private const float Pours = 3.6f;                       // (seconds: down into the bucket, over, out on the stones, back)
    internal bool Any => rooms.Count > 0;

    private Room Of(RpItem item) { if(!rooms.TryGetValue(item.P.Id, out var r)) { rooms[item.P.Id] = r = new() { Steam = SaunaLook.Of(item.P.Pose).Steams ? 1 : 0 }; Array.Fill(r.Walls, 1); } r.Seen = RpClock; return r; }
    private static Vector3 In(RpItem item, Vector3 world) => Vector3.Transform(world - item.P.Grip.At, Quaternion.Inverse(item.P.Grip.Turn)) / item.P.Size;
    private static Vector3 Out(RpItem item, Vector3 own) => item.P.Grip.At + Vector3.Transform(own * item.P.Size, item.P.Grip.Turn);
    /// <summary>Where to walk next, to get there: into a room by its door, round it to that if need be. Anywhere else: straight there.</summary>
    internal static Vector3 Way(Prop p, Vector3 from, Vector3 to) {
        if(p.Rig.Garden is not { Room.Length: 4, Hatch.Length: 2 } g) return to; var turn = Quaternion.Inverse(p.Grip.Turn); var at = Vector3.Transform(from - p.Grip.At, turn) / p.Size; var door = g.Hatch[1]; var wide = g.Room[0] + .15f;
        if(MathF.Abs(at.X) < g.Room[0] && at.Y > door + .05f && at.Y < g.Room[1]) return to;
        // (in its doorway: on in. To its side from there, they went through its front)
        if(MathF.Abs(at.X) < .32f && at.Y >= door - .02f && at.Y < g.Room[1]) return p.Grip.At + Vector3.Transform(new Vector3(0, door + .5f, 0) * p.Size, p.Grip.Turn);
        // (in front of it: to its door, then in; beside it or behind: along its side first)
        var next = at.Y < door ? MathF.Abs(at.X) < .24f ? new(0, door + .5f) : new Vector2(0, MathF.Min(door - .45f, MathF.Abs(at.X) < 1 ? at.Y : 0)) : new Vector2(at.X < 0 ? -wide - .35f : wide + .35f, MathF.Abs(at.X) < wide ? at.Y : door - .6f);
        return p.Grip.At + Vector3.Transform(new Vector3(next, 0) * p.Size, p.Grip.Turn);
    }
    /// <summary>In that barrel, so far past its sides.</summary>
    internal static bool Within(PropRig rig, Vector3 own, float over = 0) { if(rig.Garden is not { Room.Length: 4 } g) return false; var r = g.Room; return MathF.Abs(own.Y) < r[1] + over && own.X * own.X + (own.Z - r[2]) * (own.Z - r[2]) < (r[0] + over) * (r[0] + over); }
    /// <summary>How much steam there is in it, 0 to 1; how much of it's just come off the stones.</summary>
    internal (float Steam, float Burst) How(RpItem item) => rooms.TryGetValue(item.P.Id, out var r) ? (r.Steam, r.Burst) : (0, 0);

    /// <summary>Pouring it is offered: not ready yet, so only to the dev.</summary>
    internal static bool Ladled(GameParts its) => its.Dev.IsDev();
    /// <summary>Water on the stones, by that one.</summary>
    internal void Ladles(RpItem item, nint who) { var r = Of(item); if(RpClock - r.LadleAt < Pours) return; (r.LadleAt, r.By, r.Hissed) = (RpClock, who, false); }
    /// <summary>Whoever's in it: they get hot.</summary>
    internal bool Sweats(nint who, Vector3 at, out float hot) {
        hot = 0; foreach(var item in props.All) if(rooms.TryGetValue(item.P.Id, out var r) && Within(item.P.Rig, In(item, at + Vector3.UnitY * .9f))) { hot = (item.P.Lit ? 1 : .25f) * (1 + .8f * r.Burst + .3f * r.Steam); return true; }
        return false;
    }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        var now = RpClock;
        foreach(var item in props.All) {
            if(item.Going || item.P.Rig.Kind != "sauna" || !item.P.Placed) continue; var r = Of(item); var g = item.P.Rig.Garden!; var look = SaunaLook.Of(item.P.Pose);
            r.Steam += ((look.Steams && item.P.Lit ? 1 : 0) - r.Steam) * (1 - MathF.Exp(-dt / (look.Steams ? 5 : 9))); r.Burst *= MathF.Exp(-dt / 16);
            // the ladle: the water's on the stones about halfway
            var t = (float)(now - r.LadleAt) / Pours; if(t is > .56f and < 1 && !r.Hissed) { r.Hissed = true; r.Burst = MathF.Min(1, r.Burst + .75f); PlaySound("rp_sauna_hiss", Out(item, new(g.Stones[0], g.Stones[1], g.Stones[2])), item.P.Lit ? .55f : .12f, 14, r.By); }
            if(t is > .50f and < .72f && item.Shown) for(var i = 0; i < 2; i++) fx.Drips(Out(item, new(g.Stones[0] + Air(-.05f, .05f), g.Stones[1] + Air(-.05f, .05f), g.Stones[2] + .16f)), 1.4f);
            if(!item.Shown) continue;
            if(item.P.Lit) { var stones = Out(item, new(g.Stones[0] + Air(-.12f, .12f), g.Stones[1] + Air(-.10f, .10f), g.Stones[2] + .04f)); if(Random.Shared.NextSingle() < dt * (1.5f + 46 * r.Burst * (t is > .56f and < 1.6f ? 1 : .15f))) fx.Steam(stones, new(Air(-.15f, .15f), Air(.35f, .35f + 1.5f * r.Burst), Air(-.25f, .15f)), .05f, Air(.25f, .70f), Air(1.6f, 3.6f), .05f + .16f * r.Burst); its.Effects.Sounds(item.P.Id, "rp_fire", stones, .10f, 5, 0); }
            // (out of its chimney, and off the roof if it's full)
            if(item.P.Lit && Random.Shared.NextSingle() < dt * 2.4f) fx.Steam(Out(item, new(g.Stones[0], g.Stones[1] + .12f, g.Room[2] + g.Room[0] + .34f)), new(Air(-.05f, .05f), Air(.25f, .5f), Air(-.05f, .05f)), .05f, Air(.3f, .6f), Air(2.4f, 4.2f), .055f);
            // its door: open for whoever's about to go through
            var hatch = Out(item, new(0, g.Hatch[1], .9f)); var wants = AtDoor(hatch, .95f * item.P.Size + .15f) ? 1f : 0;
            var had = r.Door; r.Door += (wants - r.Door) * (1 - MathF.Exp(-dt * (wants > r.Door ? 6 : 2.6f))); if(had < .06f && r.Door >= .06f) PlaySound("rp_door_open", hatch, .28f, 10); if(had > .05f && r.Door <= .05f) PlaySound("rp_door_shut", hatch, .30f, 10); if(r.Door > .15f && r.Steam + r.Burst > .1f && Random.Shared.NextSingle() < dt * 9) fx.Steam(hatch + new Vector3(Air(-.2f, .2f), Air(.2f, 1), Air(-.2f, .2f)), Vector3.Transform(new(0, -.35f, .15f), item.P.Grip.Turn), .12f, Air(.4f, .8f), Air(1.4f, 2.6f), .10f);
            Walls(item, r, dt);
        }
        List<long>? old = null; foreach(var (id, r) in rooms) if(now - r.Seen > 2) (old ??= []).Add(id); if(old != null) foreach(var id in old) rooms.Remove(id);
    }
    // (somebody's at its door, on their feet)
    private bool AtDoor(Vector3 hatch, float near) {
        if(SelfActor() is { } me && By(me.Address)) return true; foreach(var pair in pairs.All) if(pair.Owner is not 0 and var who && By(who)) return true; return false;
        bool By(nint who) => Root(who, out var at, out _, out _) && Vector3.Distance(at + Vector3.UnitY * .9f, hatch) < near && !Games.Around.Seats.Sitting.ContainsKey(who);
    }

    // Its skin is in six pieces (bones 2 to 7: left low, left high, right low, right high, back, front). While you're sat in it, those between your camera and you aren't there (or always, or never: RpSaunaWalls).
    private void Walls(RpItem item, Room r, float dt) {
        var g = item.P.Rig.Garden!; Span<float> to = stackalloc float[8]; to.Fill(1);
        var open = config.RpSaunaWalls switch { 1 => true, 2 => false, _ => SelfActor() is { } me && Games.Around.Seats.Sitting.TryGetValue(me.Address, out var sat) && sat.Item == item.P.Id && sat.Wants && sat.W > .6f };
        if(open && CameraPosition(out var eye) && In(item, eye) is var from && !Within(item.P.Rig, from, -.10f)) {
            // (which of them the way from the camera to the middle of the room goes through, and those next to that if it's near)
            var into = new Vector3(0, Math.Clamp(from.Y, -.5f, .5f), g.Room[2]); var way = Vector3.Normalize(into - from); var (side, high, along) = (-way.X, -way.Z, -way.Y);
            if(MathF.Abs(along) > .62f) to[along > 0 ? 6 : 7] = 0;
            if(MathF.Abs(along) < .93f) { if(side < .38f) { if(high > -.35f) to[3] = 0; if(high < .55f && side < -.2f) to[2] = 0; } if(side > -.38f) { if(high > -.35f) to[5] = 0; if(high < .55f && side > .2f) to[4] = 0; } }
        }
        for(var i = 2; i < 8; i++) r.Walls[i] += (to[i] - r.Walls[i]) * (1 - MathF.Exp(-dt * 12));
    }

    internal void Owners(HashSet<nint> into) { foreach(var r in rooms.Values) if(r.By != 0 && RpClock - r.LadleAt < Pours) into.Add(r.By); }
    /// <summary>How far whoever pours leans over to it (radians).</summary>
    internal float Stoops(nint who) {
        if(rooms.Count > 0) foreach(var r in rooms.Values) if(r.By == who && RpClock - r.LadleAt < Pours) { var t = (float)(RpClock - r.LadleAt) / Pours; return .52f * SmoothStep(Math.Clamp(t / .10f, 0, 1)) * SmoothStep(Math.Clamp((1 - t) / .10f, 0, 1)) * (1 - .35f * SmoothStep(Math.Clamp((t - .22f) / .16f, 0, 1)) * SmoothStep(Math.Clamp((.90f - t) / .12f, 0, 1))); }
        return 0;
    }
    /// <summary>(The bone update) the ladle's handle, for whoever has it.</summary>
    internal bool Holds(nint who, int side) { if(side != 0 && props.Held(who, 0) == null || props.Held(who, side) != null) return false; foreach(var r in rooms.Values) if(r.By == who && RpClock - r.LadleAt < Pours && r.Hand != default) return true; return false; }
    internal LaidHand? Aim(nint who, int side, in RpArmView arm) {
        foreach(var item in props.All) if(rooms.TryGetValue(item.P.Id, out var r) && r.By == who && RpClock - r.LadleAt < Pours && LeanPoses.LeanArm(who, side, arm) is { } b) {
            var (at, turn) = Ladle(item, (float)(RpClock - r.LadleAt) / Pours); Vector3 W(Vector3 own) => Vector3.Transform(own, item.P.Grip.Turn); var handle = W(Vector3.Transform(Vector3.Normalize(Grip - Bowl), turn)); var hand = Out(item, at + Vector3.Transform(Grip - Bowl, turn)); var way = side == 0 ? 1f : -1;
            var outward = Vector3.Transform(new Vector3(way, 0, 0), b.Frame); var palm = SafeNormal(-(outward - handle * Vector3.Dot(outward, handle)), -outward); var fingers = Vector3.Normalize(Vector3.Cross(handle, palm) * way);
            return Games.Cards.Bodies.CardAim(who, side, arm, new(hand, fingers, palm, Vector3.Normalize(Vector3.Transform(new Vector3(way * .75f, -.7f, -.3f), b.Frame)), CardBodies.CardShape.Fist, CardBodies.CardTouch.Palm, .2f, true));
        }
        return null;
    }
    internal static Vector3? LadleAt(RpItem item) => item.P.Rig.Garden is { Ladle.Length: 3 } g ? Out(item, new(g.Ladle[0], g.Ladle[1], g.Ladle[2])) : null;
    // (the ladle as it's made: its bowl's middle at 0, where a hand has its handle)
    private static readonly Vector3 Bowl = default, Grip = new(.149f, -.036f, .355f);
    /// <summary>Where its bowl is, and how it's turned, that far on: down in the bucket, up, over the stones, tipped, and back.</summary>
    private static (Vector3 At, Quaternion Turn) Ladle(RpItem item, float t) {
        var g = item.P.Rig.Garden!; var rest = new Vector3(g.Ladle[0], g.Ladle[1], g.Ladle[2]); var stones = new Vector3(g.Stones[0], g.Stones[1], g.Stones[2]); if(t is < 0 or >= 1) return (rest, Quaternion.Identity);
        static float S(float a, float b, float x) => SmoothStep(Math.Clamp((x - a) / (b - a), 0, 1)); float round = .5f * (S(.03f, .12f, t) + S(.28f, .44f, t) - S(.70f, .84f, t) - S(.90f, .98f, t)), up = S(.14f, .30f, t) - S(.78f, .92f, t), over = S(.24f, .44f, t) - S(.70f, .86f, t), tips = S(.47f, .59f, t) - S(.65f, .75f, t);
        // (its handle to whoever pours; tipped round the middle of that, so the hand comes in while the bowl goes out over the stones)
        var at = Vector3.Lerp(rest, new(stones.X - .02f, stones.Y - .17f, rest.Z), over) + new Vector3(0, 0, (stones.Z + .09f - rest.Z) * up); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI * round); var tip = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.25f * tips); var mid = at + Vector3.Transform(Grip, turn) * .5f;
        return (mid + Vector3.Transform(at - mid, tip), Quaternion.Normalize(tip * turn));
    }

    internal Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; for(var i = 0; i < 16; i++) parts[i] = Part.Identity; var g = item.P.Rig.Garden!; var r = Of(item);
        for(var i = 2; i < 8; i++) if(r.Walls[i] < .5f) parts[i] = new(new(0, 0, g.Room[2]), Quaternion.Identity, new(.0001f));
        var hinge = new Vector3(g.Hatch[0], g.Hatch[1], 0); parts[8] = r.Walls[7] < .5f ? parts[7] : Part.Map(hinge, hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -1.75f * SmoothStep(Math.Clamp(r.Door, 0, 1))), Vector3.One);
        var rest = new Vector3(g.Ladle[0], g.Ladle[1], g.Ladle[2]); var (at, turn) = Ladle(item, (float)(RpClock - r.LadleAt) / Pours); parts[9] = Part.Map(rest, at, turn, Vector3.One); r.Hand = Out(item, at);
        if(!item.P.Lit) parts[10] = new(new(0, 0, .3f), Quaternion.Identity, new(.0001f)); return parts;
    }
    internal void Off() => rooms.Clear();
}

/// <summary>What the props ask of a sauna.</summary>
internal sealed class SaunaProps(GameParts its, GameHub Games) : TableGame {
    private Seats Seats => Games.Around.Seats; private Saunas Saunas => Games.Around.Saunas;
    private static readonly string[] Walls = ["When I sit inside", "Always", "Never"];   // (RpSaunaWalls)
    internal override bool Has(string kind) => kind == "sauna";
    internal override float Ahead => 3.2f;
    internal override void PutUp(RpItem item) { item.P.Size = TableSizing.Of(its.Config, item.P.Type); if(SelfActor() is { } me) its.Props.Scene?.SetLit(me.Address, item.P.Id, true); }
    internal override void MenuOfYours(RpItem item, nint me) => TableSizing.Menu(its, item);
    internal override string PutUpSays(string type) => "Click it to sit down in it. Right-click for steam and more.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => GardenDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => true;
    internal override Part[] Parts(RpItem item) => Saunas.Parts(item);
    internal override bool MineIs(RpItem item) => Seats.Mine.Length > 0 && Seats.Mine == Game.PoolKey(item);
    internal override bool Played(RpItem item) => Seats.Free(item) < Seats.Places(item.P).Length;
    internal override void Owners(HashSet<nint> into) => Saunas.Owners(into);
    internal override bool Holds(nint who, int side) => Saunas.Holds(who, side);
    internal override bool Aim(nint who, int side, in RpArmView arm, out LaidHand? to) { to = Saunas.Aim(who, side, arm); return true; }
    internal override (string Name, Action Does)? First(RpItem item, int free) => Seats.Mine == Game.PoolKey(item) ? ("Get up", Seats.GetUp) : SeatShare.Full(Seats, item) ? null : ("Sit down", () => Seats.Click(item));
    internal override void Menu(RpItem item, nint me) {
        if(!GameList.NotYours(item)) {
            var now = SaunaLook.Of(item.P.Pose); var set = now; var lit = item.P.Lit; if(ImGui.Checkbox("Stove on", ref lit) && its.Owners.RpAdopt(item)) its.Props.Scene?.SetLit(me, item.P.Id, lit);
            if(ImGui.RadioButton("Sauna", !now.Steams)) set = set with { Steams = false }; ImGui.SameLine(); if(ImGui.RadioButton("Steam room", now.Steams)) set = set with { Steams = true };
            if(set != now) TubLook.Set(its, item, me, set.Pose); ImGui.Separator();
        }
        // (on your own screen, whoever's it is)
        ImGui.TextDisabled("Walls out of the way"); var walls = its.Config.RpSaunaWalls;
        for(var i = 0; i < Walls.Length; i++) { if(i > 0) ImGui.SameLine(); if(ImGui.RadioButton(Walls[i], walls == i)) { its.Config.RpSaunaWalls = i; its.Save(); } } ImGui.Separator();
        if(GrabbySlappy.Saunas.Ladled(its) && ImGui.Selectable("Water on the stones")) Games.Around.Acts.Do(item, GardenAct.Ladle);
        Seats.Laps.Menu(item);
        if(Seats.Mine != Game.PoolKey(item)) { if(!SeatShare.Full(Seats, item) && ImGui.Selectable("Sit down")) Seats.Click(item); return; }
        if(ImGui.Selectable("Get up")) Seats.GetUp(); Games.Around.Poses.Menu();
    }
}
