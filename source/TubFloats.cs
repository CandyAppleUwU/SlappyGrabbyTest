using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A swim ring in the middle of a hot tub or a jacuzzi, in place of its table: the same as one in a pool, put there by the tub's menu or pulled into it.</summary>
/// <param name="ridden">Somebody's in that one.</param>
internal sealed class TubFloats(GameParts parts, GameHub games, Func<RpItem, bool> ridden) : Game(parts, games) {
    private static readonly string[] Small = ["rp_ring", "rp_float_donut", "rp_float_duck", "rp_float_flamingo"];
    private const float Least = .01f, Grows = 3;            // (so much off its size is none; a second, over to another)
    private readonly List<(RpItem Float, RpItem Tub)> afloat = [];
    /// <summary>Yours, and the tub each is in: where that stood then, where it's been seen since. It goes along with it.</summary>
    private readonly Dictionary<long, (long Tub, Vector3 At, float Yaw, Vector3 Seen)> moored = [];

    internal bool Any => afloat.Count > 0;
    /// <summary>The one in there. Null: none.</summary>
    internal RpItem? In(RpItem tub) => Of(tub) is >= 0 and var at ? afloat[at].Float : null;

    // (a loop: a search by lambda leaves something behind every frame)
    private int Of(RpItem tub) { for(var i = 0; i < afloat.Count; i++) if(afloat[i].Tub == tub) return i; return -1; }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        afloat.Clear();
        foreach(var item in props.All) {
            if(item.Going || !item.P.Placed || item.P.Rig.Garden is not { Carries: "ring" }) continue;
            if(its.Placed.Sliding(item.P.Id) || its.Placed.Placing(item.P.Id)) { moored.Remove(item.P.Id); continue; }
            var mine = item.From.Length == 0;
            if(((mine ? Along(item) : null) ?? At(item.P.PutAt)) is not { } tub) { if(mine) Ashore(item); continue; }
            // (one in each: the same one on every screen)
            var with = Of(tub); if(with >= 0 && string.CompareOrdinal(PoolKey(afloat[with].Float), PoolKey(item)) < 0) continue;
            if(with >= 0) afloat[with] = (item, tub); else afloat.Add((item, tub));
            if(mine) Fits(item, tub, dt);
        }
    }
    /// <summary>The tub that's under that spot, or round it.</summary>
    private RpItem? At(Vector3 spot) {
        foreach(var tub in props.All) {
            if(tub.Going || !tub.P.Placed || !Is(tub.P)) continue; var own = Vector3.Transform(spot - tub.P.Grip.At, Quaternion.Inverse(tub.P.Grip.Turn)) / tub.P.Size; var shape = TubShape.Of(tub.P.Rig);
            if(own.Z > -.15f && own.Z < tub.P.Rig.Wet + .6f && new Vector2(own.X, own.Y).Length() < shape.Edge * shape.Far(MathF.Atan2(own.Y, own.X))) return tub;
        }
        return null;
    }
    /// <summary>A tub with room in its middle.</summary>
    internal static bool Is(Prop p) => p.Rig.Kind == "seat" && p.Rig.Wet > 0 && TubShape.Of(p.Rig).Bench > .1f;

    /// <summary>The tub yours is in already, wherever that's been moved: put there as well once it stands still, for everybody.</summary>
    private RpItem? Along(RpItem item) {
        if(!moored.TryGetValue(item.P.Id, out var had)) { if(At(item.P.PutAt) is { } new_) moored[item.P.Id] = (new_.P.Id, new_.P.PutAt, new_.P.PutYaw, new_.P.PutAt); return null; }
        if(!props.Find(had.Tub, out var tub) || tub.Going || !tub.P.Placed) return null;
        var now = tub.P.PutAt; var still = now == had.Seen && !its.Placed.Sliding(tub.P.Id); moored[item.P.Id] = had with { Seen = now };
        if(!still || Vector3.Distance(now, had.At) < .02f || !RpAdopt(item)) return tub;
        props.Scene?.Put(item.P.Id, now + Vector3.UnitY * (tub.P.Rig.Wet * tub.P.Size), item.P.PutYaw + tub.P.PutYaw - had.Yaw); moored[item.P.Id] = (tub.P.Id, now, tub.P.PutYaw, now); return tub;
    }
    /// <summary>In none (any more): on the ground, if its tub's gone from under it; as big as they're made.</summary>
    private void Ashore(RpItem item) {
        if(item.P.Size < 1) item.P.Size = TableSizing.Of(config, item.P.Type);
        if(moored.Remove(item.P.Id, out var had) && RpAdopt(item)) props.Scene?.Put(item.P.Id, had.At, item.P.PutYaw);
    }
    /// <summary>Small enough for everybody's knees round it, unless somebody's in it: told the others with its size.</summary>
    private void Fits(RpItem item, RpItem tub, float dt) {
        if(ridden(item) || item.P.Rig.Box is not { Length: 6 } box) return;
        var far = MathF.Max(MathF.Max(-box[0], box[3]), MathF.Max(-box[1], box[4])); var fits = MathF.Min(1, (TubShape.Of(tub.P.Rig).Bench + .03f) * tub.P.Size / MathF.Max(far, .1f));
        item.P.Size = MathF.Abs(item.P.Size - fits) < Least ? fits : item.P.Size + (fits - item.P.Size) * (1 - MathF.Exp(-Math.Clamp(dt, 0, .1f) * Grows));
    }

    /// <summary>(The bone update) one that's in a tub, put on its water. False: it's in none.</summary>
    internal bool Floats(RpItem item) {
        foreach(var (one, tub) in afloat) {
            if(one != item) continue;
            var t = Pools.Tide; var seed = (PoolKey(item).Length > 1 ? PoolKey(item)[1] : 7) * .37f; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, item.P.PutYaw + .45f * MathF.Sin(t * .11f + seed) + .12f * MathF.Sin(t * .31f + seed * 2));
            var sways = new Vector3(MathF.Sin(t * .43f + seed), 0, MathF.Cos(t * .37f + seed * 2)) * .018f; var lean = Quaternion.Normalize(new Quaternion(.012f * MathF.Sin(t * .9f + seed), 0, .012f * MathF.Cos(t * .8f + seed), 1));
            item.P.Grip = new(tub.P.Grip.At + Vector3.UnitY * (tub.P.Rig.Wet * tub.P.Size + .006f * MathF.Sin(t * 1.2f + seed)) + sways, Quaternion.Normalize(lean * turn * PropTurns.Upright)); return true;
        }
        return false;
    }

    /// <summary>In the menu of yours: which one's in the middle.</summary>
    internal void Menu(RpItem tub) {
        if(!ImGui.BeginMenu("Floaty in the middle")) return;
        var now = In(tub);
        if(ImGui.MenuItem("None", string.Empty, now == null) && now != null && RpAdopt(now)) props.Remove(now.P.Id);
        foreach(var type in Small) if(ImGui.MenuItem(PropNames.RpName(type), string.Empty, now?.P.Type == type) && now?.P.Type != type) Puts(tub, type);
        ImGui.EndMenu();
    }
    private void Puts(RpItem tub, string type) {
        if(In(tub) is { } had && !RpAdopt(had) || its.Balls.RpTooSoon()) return; var id = tub.P.Id;
        if(!its.Wishes.Later(PropWishes.Ground, type, Now)) Now();
        void Now() {
            if(SelfActor() is not { } me || props.Scene is not { } scene || !props.Find(id, out var to) || to.Going || !to.P.Placed) return;
            if(In(to) is { } before) { if(!RpAdopt(before)) return; moored.Remove(before.P.Id); props.Remove(before.P.Id); }
            if(its.Doings.Equip(me.Address, -1, type, 1) is { } item) scene.Put(item.P.Id, to.P.PutAt + Vector3.UnitY * (to.P.Rig.Wet * to.P.Size), to.P.PutYaw);
        }
    }
    internal void Off() { afloat.Clear(); moored.Clear(); }
}
