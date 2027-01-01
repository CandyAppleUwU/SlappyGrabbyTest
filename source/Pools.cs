using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>The pools there are, as everybody has them: where each one's water is, how stirred it is, what floats in it and where to.</summary>
internal sealed class Pools(GameParts parts, GameHub games) : Game(parts, games) {
    /// <summary>One of them, as it stands now. Its own metres: x along, y across, z up.</summary>
    internal readonly record struct Pool(RpItem Item, BasinShape Shape) {
        internal float Size => Item.P.Size;
        internal Vector3 In(Vector3 world) => Vector3.Transform(world - Item.P.Grip.At, Quaternion.Inverse(Item.P.Grip.Turn)) / Item.P.Size;
        internal Vector3 Out(Vector3 own) => Item.P.Grip.At + Vector3.Transform(own * Item.P.Size, Item.P.Grip.Turn);
        internal Vector3 Way(Vector2 own) => Vector3.Transform(new Vector3(own, 0), Item.P.Grip.Turn);
        /// <summary>How high its water stands (the world's).</summary>
        internal float Water => Item.P.Grip.At.Y + Shape.Water * Item.P.Size;
    }
    private readonly List<Pool> all = [];
    private readonly Dictionary<long, float> stirred = new(); private readonly List<long> stirs = [];
    private readonly FloatsApart apart = new();
    internal IReadOnlyList<Pool> All => all;
    internal bool Any => all.Count > 0;

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        all.Clear();
        foreach(var item in props.All) if(!item.Going && item.P.Placed && item.P.Rig.Kind == "swim" && BasinShape.Of(item.P.Rig) is { Is: true } shape) all.Add(new(item, shape));
        // (what floats goes by the clock, then out of each other's way)
        apart.Begin(); if(all.Count > 0) foreach(var item in props.All) if(Afloat(item, out var pool)) {
            var (spot, yaw, reach) = Drifts(item, pool, Tide); var way = pool.In(pool.Item.P.Grip.At + Vector3.Transform(Vector3.UnitY, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw) * PropTurns.Upright)); var box = item.P.Rig.Box; var k = item.P.Size / pool.Size; if(box.Length < 6) continue;
            var flat = new Vector2(way.X, way.Y); var across = (box[3] - box[0]) / 2 * k; var along = (box[4] - box[1]) / 2 * k; if(flat.LengthSquared() > 1e-4f) apart.Add(item.P.Id, pool.Item.P.Id, pool.Shape, spot, Vector2.Normalize(flat), across + .02f, along + .02f, reach, pool.Size);
        }
        apart.Settle(dt);
        if(stirred.Count == 0) return;
        List<long>? calm = null; stirs.Clear(); stirs.AddRange(stirred.Keys); foreach(var id in stirs) { var now = stirred[id] * MathF.Exp(-dt * .55f); if(now < .01f) (calm ??= []).Add(id); else stirred[id] = now; }
        if(calm != null) foreach(var id in calm) stirred.Remove(id);
    }
    /// <summary>Whichever that's in: no further out than its water's edge, nor above or under it. slack: metres past that.</summary>
    internal Pool? At(Vector3 at, float slack = 0) {
        foreach(var pool in all) { var own = pool.In(at); if(own.Z > -.7f && own.Z < pool.Shape.Rim + 1.2f && pool.Shape.Off(new(own.X, own.Y)) < slack / pool.Size) return pool; }
        return null;
    }
    internal Pool? Of(long id) { foreach(var pool in all) if(pool.Item.P.Id == id) return pool; return null; }
    internal void Stir(long id, float much) => stirred[id] = MathF.Min(1, stirred.GetValueOrDefault(id) + much);
    internal float Stirred(long id) => stirred.GetValueOrDefault(id);
    /// <summary>The same on every screen, near enough: what's afloat goes by it.</summary>
    internal static float Tide => (float)(RpClock % 7200);

    private bool Afloat(RpItem item, out Pool pool) { pool = default; if(item.Going || item.P.Rig.Garden is not { Carries.Length: > 0 } || !item.P.Placed || its.Placed.Sliding(item.P.Id) || its.Placed.Placing(item.P.Id) || At(item.P.PutAt, .3f) is not { } in_) return false; pool = in_; return true; }
    /// <summary>It floats in the water they're in, or stand beside: whoever's on it, it may have gone right across from where they got on.</summary>
    internal bool Carries(RpItem item, Vector3 from) => Afloat(item, out var pool) && At(from, 2.5f) is { } here && here.Item == pool.Item;
    /// <summary>Where it would be by now, by itself: round where it was let go, slowly (past the side, if that was near it). How it's turned (the world's), how far it keeps from the side.</summary>
    private static (Vector2 Spot, float Yaw, float Reach) Drifts(RpItem item, in Pool pool, float t) {
        var own = pool.In(item.P.PutAt); var seed = (int)(PoolSeed(item) % 97) * .37f; var reach = item.P.Rig.Garden!.Reach * item.P.Size / pool.Size + .04f;
        var by = new Vector2(MathF.Sin(t * .083f + seed) + .5f * MathF.Sin(t * .191f + seed * 2), MathF.Cos(t * .071f + seed * 1.7f) + .5f * MathF.Sin(t * .157f + seed * 3)) * (.30f / pool.Size);
        return (new Vector2(own.X, own.Y) + by, item.P.PutYaw + .30f * MathF.Sin(t * .061f + seed * 2.3f) + .10f * MathF.Sin(t * .23f + seed), reach);
    }
    /// <summary>(The bone update) one that floats, put where the water has it. False: it's on dry ground.</summary>
    internal bool Floats(RpItem item) {
        if(all.Count == 0 || !Afloat(item, out var pool)) return false;
        var t = Tide; var (spot, yaw, reach) = Drifts(item, pool, t); spot = pool.Shape.Within(spot + apart.Of(item.P.Id), reach);
        var stir = Stirred(pool.Item.P.Id); float Up(Vector2 at) => BasinShape.Swell(at, t, stir); const float d = .35f; var up = Up(spot);
        var lean = new Vector3(Up(spot + new Vector2(0, d)) - up, -(Up(spot + new Vector2(d, 0)) - up), 0) / d * .9f; var tilt = Quaternion.Normalize(new Quaternion(lean.X / 2, lean.Y / 2, 0, 1));
        var stands = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw) * PropTurns.Upright;
        item.P.Grip = new(pool.Out(new Vector3(spot, pool.Shape.Water + up)), Quaternion.Normalize(pool.Item.P.Grip.Turn * tilt * Quaternion.Inverse(pool.Item.P.Grip.Turn) * stands)); return true;
    }
    private static uint PoolSeed(RpItem item) { uint h = 2166136261; foreach(var c in PoolKey(item)) h = (h ^ c) * 16777619; return h; }
    internal void Off() { all.Clear(); stirred.Clear(); apart.Clear(); }
}
