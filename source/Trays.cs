using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What stands on a tray, a plate: each on its place, along with it wherever it's carried. Everybody works out for themselves where that is; pairs are only told what stands on which.</summary>
internal sealed class Trays(GameParts parts, GameHub games) : Game(parts, games) {
    // (Table: it's a table's plate, that's not a tray; Yours: a tray of yours; Last: where it stood on it last)
    private sealed class Stood { public string Tray = string.Empty; public int Seat; public float Turned; public Vector3 PutAt; public double Lost; public bool Table, Yours; public SlappyProps.Pose? Last; }
    private readonly Dictionary<long, Stood> stands = new();        // (by the number here: yours and theirs)
    private readonly Dictionary<long, Vector3> seenAt = new();      // (where each that's put down was last put)
    private string said = string.Empty; private int saidFrame = -99;
    private static readonly Quaternion Level = PropTurns.Upright;

    /// <summary>The places there are on it: a dining table has its plates, if it's laid.</summary>
    internal static float[][] SeatsOf(Prop p) => p.Rig.Garden is not { Top.Length: 4 } ? p.Rig.Seats : DinnerLaid.Laid(p.Pose) ? DinnerLaid.Of(p).Plates : [];
    internal static bool IsTray(Prop p) => SeatsOf(p).Length > 0;
    internal static bool Fits(Prop p) => !PropScene.Fixture(p.Rig.Kind) && p.Rig.Kind is not ("tray" or "hookah" or "hose" or "ball" or "purse" or "towel" or "balloon" or "cuffs" or "laptop") && p.Rig.Bail.Length == 0;
    internal bool Any => stands.Count > 0;
    private const float Reach = .115f;                               // (metres round a place that are that place's: between them all of a tray)

    private RpItem? Tray(string key) { foreach(var item in props.All) if(!item.Going && IsTray(item.P) && PoolKey(item) == key) return item; return null; }
    /// <summary>What's on that place of it. Null: nothing.</summary>
    internal RpItem? On(RpItem tray, int seat) { var key = PoolKey(tray); foreach(var (id, s) in stands) if(s.Seat == seat && s.Tray == key && props.Find(id, out var item) && item.P.Placed) return item; return null; }
    internal int FreeSeat(RpItem tray, Vector3? near = null) {
        var best = -1; var far = float.MaxValue;
        for(var i = 0; i < SeatsOf(tray.P).Length; i++) { if(On(tray, i) != null) continue; var d = near is { } at ? Vector3.Distance(SeatAt(tray, i), at) : i; if(d < far) (best, far) = (i, d); }
        return best;
    }
    internal static Vector3 SeatAt(RpItem tray, int seat) { var s = SeatsOf(tray.P)[seat]; return tray.At + Vector3.Transform((new Vector3(s[0], s[1], s[2]) - tray.P.Rig.Anchor) * tray.P.Size, tray.Turn); }

    /// <summary>Which free place the mouse is on, of any tray there is.</summary>
    internal Vector3? Under(Vector2 mouse, Prop? what) {
        if(what != null && !Fits(what)) return null;
        Vector3? best = null; var far = 1f;
        foreach(var item in props.All) {
            if(item.Going || !item.Shown || !IsTray(item.P)) continue;
            for(var i = 0; i < SeatsOf(item.P).Length; i++) { var at = SeatAt(item, i); if(On(item, i) != null || !GameGui.WorldToScreen(at, out var on)) continue; var wide = GameGui.WorldToScreen(at + Vector3.UnitY * (Reach * item.P.Size), out var over) ? MathF.Max(26, Vector2.Distance(on, over)) : 26; if(Vector2.Distance(on, mouse) / wide is var d && d < far) (best, far) = (at, d); }   // (anywhere on it: the place that's nearest)
        }
        return best;
    }

    /// <summary>(The UI, every frame) what's been put down on one is on it from then; what's been taken up, or has lost its tray, isn't.</summary>
    internal void Step() {
        var now = RpClock;
        foreach(var item in props.All) {
            var p = item.P;
            if(!p.Placed || item.From.Length > 0 || item.Going || p.Busy || !Fits(p)) { if(!p.Placed) seenAt.Remove(p.Id); continue; }
            if(stands.ContainsKey(p.Id) || seenAt.TryGetValue(p.Id, out var was) && was == p.PutAt) continue;
            seenAt[p.Id] = p.PutAt;
            foreach(var tray in props.All) {
                if(tray.Going || !IsTray(tray.P)) continue;
                var seat = FreeSeat(tray, p.PutAt); if(seat < 0) continue;
                // (put down anywhere on it: on it, at the nearest place. Only what stood almost on one of them went along with it, the rest stayed where the tray had been)
                var off = SeatAt(tray, seat) - p.PutAt; if(MathF.Abs(off.Y) > .09f * tray.P.Size || !(tray.P.Rig.Garden == null && Over(tray, p.PutAt) || new Vector2(off.X, off.Z).Length() < (tray.P.Rig.Garden == null ? .06f : .11f) * tray.P.Size)) continue;
                stands[p.Id] = new() { Tray = PoolKey(tray), Seat = seat, Turned = p.PutYaw - YawOf(tray), PutAt = p.PutAt }; break;
            }
        }
        foreach(var pair in pairs.All) if(pair.Games.Around.OnTrays is { } list && pair.Owner != 0) foreach(var (number, tray, seat, turned) in list)
            if(its.Owners.FindTheirs(pair.Uid, number, out var item) && item.P.Placed) stands[item.P.Id] = new() { Tray = tray, Seat = seat, Turned = turned, PutAt = item.P.PutAt, Lost = now };
        List<long>? gone = null, away = null;
        foreach(var (id, s) in stands) {
            if(!props.Find(id, out var item) || !item.P.Placed || item.Going) { (gone ??= new()).Add(id); continue; }
            if(item.From.Length > 0) { if(now - s.Lost > 1.5) (gone ??= new()).Add(id); continue; }
            // (dragged off it, put elsewhere)
            if(item.P.PutAt != s.PutAt) { (gone ??= new()).Add(id); seenAt.Remove(id); continue; }
            var tray = Tray(s.Tray);
            // (the tray's gone, put away or with whoever had it: all that stood on it too. A pair's may only be drawn anew: a moment longer. From a table it falls)
            if(tray == null) { if(s.Lost <= 0) s.Lost = now; else if(now - s.Lost > (s.Table ? .6 : s.Yours ? .1 : 2)) { (gone ??= new()).Add(id); if(s.Table) Falls(item); else (away ??= new()).Add(id); } continue; }
            (s.Lost, s.Table, s.Yours) = (0, tray.P.Rig.Garden != null, tray.From.Length == 0);
            // (carried further than what's kept of a thing that's put down: it's here now)
            if(Vector3.Distance(item.P.PutAt, item.P.Grip.At) > 11 && props.Scene is { } scene) { var at = item.P.Grip.At; scene.Put(id, at, item.P.PutYaw); s.PutAt = item.P.PutAt; }
        }
        if(gone != null) foreach(var id in gone) stands.Remove(id);
        if(away != null) foreach(var id in away) props.Remove(id);
    }
    /// <summary>That's over the tray, a finger past its edge at most.</summary>
    private static bool Over(RpItem tray, Vector3 at) {
        if(tray.P.Rig.Box is not { Length: 6 } b) return false; var own = tray.P.Rig.Anchor + Vector3.Transform(at - tray.At, Quaternion.Inverse(tray.Turn)) / tray.P.Size;
        var round = MathF.Abs((b[3] - b[0]) - (b[4] - b[1])) < .02f; var mid = new Vector2(b[0] + b[3], b[1] + b[4]) / 2; var half = new Vector2(b[3] - b[0], b[4] - b[1]) / 2 + new Vector2(.015f); var off = new Vector2(own.X, own.Y) - mid;
        return round ? off.Length() < half.X : MathF.Abs(off.X) < half.X && MathF.Abs(off.Y) < half.Y;
    }
    private void Falls(RpItem item) { var at = item.P.Grip.At; props.Scene?.Put(item.P.Id, at with { Y = Walker.GroundAt(at, at.Y) ?? at.Y }, item.P.PutYaw); }
    private static float YawOf(RpItem tray) { var way = Vector3.Transform(-Vector3.UnitY, tray.Turn); return MathF.Atan2(way.X, way.Z); }

    /// <summary>(The bone update, once what's held is where it is) each where its tray has it. False: it's on none.</summary>
    internal bool Carried(RpItem item) {
        if(stands.Count == 0 || !stands.TryGetValue(item.P.Id, out var s) || !item.P.Placed) return false;
        // (its tray's just gone: there still, for the moment till it goes too)
        if(Tray(s.Tray) is not { } tray) { if(s.Table || s.Last is not { } last) return false; item.P.Grip = last; return true; }
        if(!tray.Shown || s.Seat >= SeatsOf(tray.P).Length) return false;
        var with = Quaternion.Normalize(tray.Turn * Quaternion.Inverse(Level)); var lies = PropScene.Resting(item.P.Rig, item.P.Size, Vector3.Zero, s.Turned);
        item.P.Grip = new(SeatAt(tray, s.Seat) + Vector3.Transform(lies.At, with), Quaternion.Normalize(with * lies.Turn)); s.Last = item.P.Grip; return true;
    }

    internal string Say() {
        if(stands.Count == 0) return string.Empty; if(saidFrame > renderFrame - 6) return said; saidFrame = renderFrame;
        var text = new StringBuilder(80); var n = 0;
        foreach(var (id, s) in stands) if(n < 12 && s.Tray[0] != '#' && props.Find(id, out var item) && item.From.Length == 0) text.Append(n++ == 0 ? ",\"tray\":[" : ",").Append(CultureInfo.InvariantCulture, $"[{id},\"{s.Tray}\",{s.Seat},{MathF.IEEERemainder(s.Turned, MathF.Tau):0.00}]");
        return said = n > 0 ? text.Append(']').ToString() : string.Empty;
    }
    internal static List<(int Number, string Tray, int Seat, float Turned)>? Hear(JsonElement d) {
        if(!d.TryGetProperty("tray", out var all) || all.ValueKind != JsonValueKind.Array) return null; List<(int, string, int, float)>? list = null;
        foreach(var one in all.EnumerateArray()) {
            if((list?.Count ?? 0) >= 12) break;
            if(one.ValueKind == JsonValueKind.Array && one.GetArrayLength() >= 4 && one[0].NumInt32(out var number) && number > 0 && one[1].ValueKind == JsonValueKind.String && one[1].GetString() is { Length: > 0 and < 24 } key && one[2].NumInt32(out var seat) && seat is >= 0 and < 8 && one[3].NumSingle(out var turned) && MathF.Abs(turned) < 7) (list ??= new()).Add((number, key, seat, turned));
        }
        return list;
    }
    internal void Off() { stands.Clear(); seenAt.Clear(); }
}
