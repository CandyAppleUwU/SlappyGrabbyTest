using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A blanket round your shoulders, and round whoever sits right beside you; or spread on the ground. Everybody works out for themselves how it hangs.</summary>
internal sealed class Blankets(GameParts parts, GameHub games) : Game(parts, games) {
    private sealed class Hung {
        internal Vector3[] Top { get; } = new Vector3[8]; internal Vector3[] Low { get; } = new Vector3[8]; internal bool Known { get; set; } internal nint With { get; set; } internal float Both { get; set; } internal double At { get; set; }
    }
    private readonly Dictionary<long, Hung> all = new();
    private const float Beside = .95f, Out = .055f;         // (how near somebody has to be for it to go round both; how far off their bones it hangs)

    internal static bool OnGround(Prop p) => p.Pose == 1;
    /// <summary>(The bone update) round whoever's it is: there with them. False: it lies where it's put.</summary>
    internal bool Carried(RpItem item) {
        if(item.P.Rig.Kind != "blanket" || OnGround(item.P) || !item.P.Placed || UpperBody.Of((nint)item.P.Owner) is not { } own) { all.Remove(item.P.Id); return false; }
        if(!all.TryGetValue(item.P.Id, out var h)) all[item.P.Id] = h = new(); h.At = RpClock; Hangs(h, (nint)item.P.Owner, own);
        var ahead = own.Ahead with { Y = 0 }; item.P.Grip = new(own.Neck, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-ahead.X, -ahead.Z)) * PropTurns.Upright); return true;
    }

    // Eight joints across its upper edge, a hand apart by a third of a metre: behind the neck, over the shoulders, down the front on either side. For two: over the outer shoulder of each, behind both.
    private void Hangs(Hung h, nint who, in UpperBody a) {
        nint with = 0; UpperBody b = default; var near = Beside * a.Size;
        if(h.With != 0 && UpperBody.Of(h.With) is { } still && Vector3.Distance(still.Neck, a.Neck) < near * 1.25f) (with, b) = (h.With, still);
        else foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Owner != who) Try(pair.Owner); if(with == 0 && SelfActor() is { } me && me.Address != who) Try(me.Address);
        void Try(nint other) { if(UpperBody.Of(other) is { } s && Vector3.Distance(s.Neck, who == 0 ? s.Neck : h.Known ? h.Top[3] : s.Neck) < near + .3f && UpperBody.Of(who) is { } own && Vector3.Distance(s.Neck, own.Neck) is var d && d < near && Vector3.Dot(s.Ahead, own.Ahead) > .3f && MathF.Abs(s.Neck.Y - own.Neck.Y) < .35f) { (near, with, b) = (d, other, s); } }
        h.With = with; var dt = Math.Clamp(lastDt, 0, .1f); h.Both += ((with != 0 ? 1 : 0) - h.Both) * (1 - MathF.Exp(-dt * 4));
        // (whoever's further to the left has the end that's at +x: its good side's out, then)
        var second = with != 0; var leftIs = second && Vector3.Dot(b.Neck - a.Neck, a.Left - a.Right) > 0 ? b : a; var rightIs = second && Vector3.Dot(b.Neck - a.Neck, a.Left - a.Right) > 0 ? a : second ? b : a;
        Span<Vector3> top = stackalloc Vector3[8], low = stackalloc Vector3[8];
        for(var i = 0; i < 4; i++) { Side(leftIs, 1, i, 4 + i, top, low, second); Side(rightIs, -1, i, 3 - i, top, low, second); }
        var k = h.Known ? 1 - MathF.Exp(-dt * 16) : 1; for(var i = 0; i < 8; i++) { h.Top[i] = Vector3.Lerp(h.Top[i], top[i], k); h.Low[i] = Vector3.Lerp(h.Low[i], low[i], h.Known ? 1 - MathF.Exp(-dt * 7) : 1); } h.Known = true;

        // one side of it from the middle on: behind the neck, on the shoulder, over the chest, hanging down
        static void Side(in UpperBody of, float way, int i, int into, Span<Vector3> top, Span<Vector3> low, bool two) {
            var s = of.Size; var left = Vector3.Normalize(of.Left - of.Right) * way; var shoulder = way > 0 ? of.Left : of.Right; var back = -of.Ahead; var down = -Vector3.UnitY;
            var behind = two ? of.Neck - left * (.13f * s) + back * (.105f * s) - of.Up * (.03f * s) : of.Neck + left * (.10f * s) + back * (.100f * s) - of.Up * (.01f * s);
            (top[into], low[into]) = i switch {
                0 => (behind, behind + down * (.62f * s) + back * (.085f * s)),
                1 => (shoulder + of.Up * (Out * 1.25f * s) + back * (.025f * s) + left * (.02f * s), shoulder + down * (.56f * s) + left * (.15f * s) + back * (.07f * s)),
                2 => (shoulder - left * (.045f * s) + of.Ahead * (.115f * s) - of.Up * (.10f * s), shoulder + down * (.58f * s) + left * (.13f * s) + of.Ahead * (.17f * s)),
                _ => (shoulder - left * (.075f * s) + of.Ahead * (.165f * s) - of.Up * (.34f * s), shoulder + down * (.70f * s) + left * (.02f * s) + of.Ahead * (.24f * s)),
            };
            low[into].Y = MathF.Max(low[into].Y, of.Hips.Y - .16f * s);   // (what's longer than that lies on what they sit on)
        }
    }

    internal Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 17 ? item.DrinkParts : item.DrinkParts = new Part[17]; for(var i = 0; i < 17; i++) parts[i] = Part.Identity; if(item.P.Rig.Garden is not { Cloth.Length: 3 } g) return parts; var (wide, high) = (g.Cloth[0], g.Cloth[1]); var p = item.P;
        float X(int i) => -wide / 2 + wide * (i + .5f) / 8;
        if(!all.TryGetValue(p.Id, out var h) || !h.Known || OnGround(p)) {
            // flat on the ground, its good side up, a wave in it here and there
            for(var i = 0; i < 8; i++) for(var r = 0; r < 2; r++) { var pin = new Vector3(X(i), 0, r == 0 ? 0 : -high); parts[1 + i + 8 * r] = Part.Map(pin, new(X(i) * .98f, (r == 0 ? -.5f : .5f) * high, .012f + .010f * ((i * 5 + r * 3) % 4) / 3f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2), Vector3.One); }
            return parts;
        }
        var back = Quaternion.Inverse(p.Grip.Turn); Vector3 Own(Vector3 world) => Vector3.Transform(world - p.Grip.At, back) / p.Size;
        for(var i = 0; i < 8; i++) for(var r = 0; r < 2; r++) {
            // (the first joint's at -x)
            var row = r == 0 ? h.Top : h.Low; var here = Own(row[i]); var along = Own(row[Math.Min(i + 1, 7)]) - Own(row[Math.Max(i - 1, 0)]); var up = Own(h.Top[i]) - Own(h.Low[i]); along = SafeNormal(along, Vector3.UnitX); up = SafeNormal(up - along * Vector3.Dot(up, along), Vector3.UnitZ);
            parts[1 + i + 8 * r] = Part.Map(new(X(i), 0, r == 0 ? 0 : -high), here, TurnFrame(Vector3.UnitX, Vector3.UnitZ, along, up), Vector3.One);
        }
        return parts;
    }
    internal void Off() => all.Clear();
}

/// <summary>What the props ask of a blanket.</summary>
internal sealed class BlanketProps(GameParts its, GameHub Games) : TableGame {
    internal override bool Has(string kind) => kind == "blanket";
    internal override float Ahead => .1f;
    internal override string PutUpSays(string type) => "It's round you. Right-click it to lay it on the ground.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => GardenDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => !Blankets.OnGround(item.P);
    internal override Part[] Parts(RpItem item) => Games.Around.Blankets.Parts(item);
    internal override void Menu(RpItem item, nint me) { if(GameList.NotYours(item)) return; var flat = Blankets.OnGround(item.P); if(ImGui.Selectable(flat ? "Put it round you" : "Lay it on the ground") && its.Owners.RpAdopt(item)) { its.Props.Scene?.SetPose(me, item.P.Id, flat ? 0 : 1); if(!flat && Root(me, out var at, out var turn, out _)) its.Props.Scene?.Put(item.P.Id, at + Vector3.Transform(new Vector3(0, 0, .9f), turn), item.P.PutYaw); } }
}
