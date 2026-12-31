using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A balloon on its string: it wants up, the air holds it back, the string goes as far as it goes. Everybody works that out for themselves.</summary>
internal sealed class PartyBalloons {
    private const int Links = 12;
    private sealed class String { public readonly Vector3[] At = new Vector3[Links], Was = new Vector3[Links]; public Vector3 Hand; public float Spin, Turned, Own; public int Frame = -1; public double Seen; public bool Begun; }
    private readonly Dictionary<long, String> all = new();

    internal void Clear() => all.Clear();
    internal void Step() { if(all.Count == 0) return; var now = RpClock; List<long>? gone = null; foreach(var (id, s) in all) if(now - s.Seen > 3) (gone ??= new()).Add(id); if(gone != null) foreach(var id in gone) all.Remove(id); }

    internal Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; var p = item.P; var line = p.Rig.Line; float step = line[2], size = MathF.Max(p.Size, .05f); var hand = item.DrawnAt;
        if(!all.TryGetValue(p.Id, out var s)) all[p.Id] = s = new() { Own = p.Id % 97 }; s.Seen = RpClock;
        if(s.Frame != renderFrame) { Moves(s, hand, step * size, (p.Rig.Anchor.Z + step * (Links - 1)) * -size, size, Math.Clamp(lastDt, 0, .1f)); s.Frame = renderFrame; }
        // in the prop's own frame
        var back = Quaternion.Inverse(item.DrawnTurn); Vector3 In(Vector3 at) => p.Rig.Anchor + Vector3.Transform(at - hand, back) / size; Vector3 Way(Vector3 way) => Vector3.Transform(way, back);
        for(var i = 0; i < 16; i++) parts[i] = Part.Identity;
        var up = Vector3.Normalize(Vector3.Lerp(SafeNormal(s.At[0] - s.At[1], Vector3.UnitY), Vector3.UnitY, .35f)); var body = Quaternion.Normalize(FromTo(Vector3.UnitZ, Way(up)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, s.Turned));
        parts[1] = Part.Map(default, In(s.At[0]), body, Vector3.One);
        for(var k = 0; k < Links; k++) { var to = k < Links - 1 ? s.At[k + 1] : hand; var pin = new Vector3(0, 0, -k * step); parts[(int)line[0] + k] = Part.Map(pin, In(s.At[k]), FromTo(-Vector3.UnitZ, Way(SafeNormal(to - s.At[k], -Vector3.UnitY))), Vector3.One); }
        return parts;
    }

    private static void Moves(String s, Vector3 hand, float step, float last, float size, float dt) {
        if(!s.Begun || Vector3.DistanceSquared(hand, s.Hand) > 9) { for(var k = 0; k < Links; k++) s.At[k] = s.Was[k] = hand + Vector3.UnitY * (last + step * (Links - 1 - k)); (s.Begun, s.Hand) = (true, hand); }
        var n = Math.Max(1, (int)MathF.Ceiling(dt * 120)); var h = dt / n; var from = s.Hand; if(h <= 0) return;
        for(var j = 1; j <= n; j++) {
            var at = Vector3.Lerp(from, hand, j / (float)n); s.Own += h; var t = s.Own;
            // (a breath of air, never quite still. It pulls straight up at its string: any more wind, or less lift, and it swung about at every step)
            var wind = new Vector3(MathF.Sin(t * .61f) + .5f * MathF.Sin(t * 1.37f + 1), .25f * MathF.Sin(t * .9f + 2), MathF.Cos(t * .47f + .6f) + .5f * MathF.Sin(t * 1.13f + 3)) * .06f;
            for(var k = 0; k < Links; k++) {
                var go = (s.At[k] - s.Was[k]) / h; var top = k == 0; var drag = top ? 5.5f : 6f; go += ((top ? Vector3.UnitY * 14f : Vector3.UnitY * -.45f) + (wind - go) * drag) * h; if(go.LengthSquared() > 400) go = default; s.Was[k] = s.At[k]; s.At[k] += go * h;
            }
            for(var round = 0; round < 10; round++) {
                var end = at - s.At[^1]; var off = end.Length(); if(off > last && off > 1e-5f) s.At[^1] += end * ((off - last) / off);
                for(var k = Links - 1; k > 0; k--) { var d = s.At[k - 1] - s.At[k]; var l = d.Length(); if(l < 1e-5f || l <= step && k < Links - 1 && l > step * .6f) continue; var by = d * ((l - step) / l); if(k == Links - 1) s.At[k - 1] -= by; else { var share = k == 1 ? .06f : .5f;   // (the string weighs next to nothing: it never pulls the balloon down)
                    s.At[k - 1] -= by * share; s.At[k] += by * (1 - share); } }
            }
        }
        s.Hand = hand; var goes = s.At[0] - s.Was[0]; s.Spin += (goes.X * 3 - s.Spin * 1.6f) * dt; s.Turned += s.Spin * dt + .02f * MathF.Sin(s.Own * .4f) * dt; _ = size;
    }
}
/// <summary>What the props ask of a balloon on a string.</summary>
internal sealed class BalloonProps(GameHub Games) : TableGame {
    internal override bool Has(string kind) => kind == "balloon";
    internal override bool Several => true;
    internal override bool Stirs(RpItem item) => true;
    internal override Part[]? Parts(RpItem item) => Games.Around.Balloons.Parts(item);
}
