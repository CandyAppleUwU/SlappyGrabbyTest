using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Where a pool table of yours stands, and how big it is there: on the floor, on something, or in the place of a house's own billiard table.</summary>
internal sealed class PoolPlace(GameParts parts, GameHub games) : Game(parts, games) {
    internal const float PoolSmallest = .70f, PoolBiggest = 1.35f;
    // (theirs is 3.9 m by 2.1, its cloth 98 cm up. Ours as long as that would have it at 1.25 m: let into the floor, to where people can play on it)
    internal const float TheirSize = 1.65f, TheirCloth = .86f, TheirSunk = (float)PoolTable.Bed * TheirSize - TheirCloth;
    private const float TakenWithin = 1.6f, SnapsWithin = 1.1f, SameFloor = 1.5f, There = .30f;   // (metres: just put up; dragged; up or down; in its place)
    private const int LookEvery = 20;                         // (frames)

    /// <summary>The house's furniture: looked through, and one of theirs shown or not.</summary>
    internal (Action<List<HouseTables.Table>> Look, Action<int, bool> Show) House { get; private set; } = (HouseTables.Look, HouseTables.Show);
    private readonly List<HouseTables.Table> theirs = new();
    private readonly HashSet<int> hidden = new();             // (of theirs: out of sight, by their place in the house's list)
    private readonly Dictionary<long, float> sizes = new();   // (of yours in a place of theirs: as big as it was before)
    private readonly HashSet<long> chosen = new();            // (yours that's been set in its menu to be the whole table, or only its top)
    private long putUp;

    /// <summary>Just put up: into the place of one of theirs, if there's one near.</summary>
    internal void PoolPutUp(RpItem item) => putUp = item.P.Id;
    internal void PoolGone(long id) { sizes.Remove(id); chosen.Remove(id); }

    /// <summary>It stands in the place of one of theirs. (On every screen by where it is: nothing's told of it)</summary>
    internal bool InTheirs(Prop p) { foreach(var one in theirs) if(StandsIn(p, one)) return true; return false; }
    private static bool StandsIn(Prop p, in HouseTables.Table one) => p.Size > PoolBiggest && Flat(p.PutAt, one.At) < There && MathF.Abs(p.PutAt.Y + TheirSunk - one.At.Y) < There;
    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    /// <summary>What's to stand there: the whole table on the floor, or something low; on another table only its top.</summary>
    internal void PoolStands(PropScene scene, RpItem item, Vector3 spot, float yaw, bool own) {
        var fresh = putUp == item.P.Id;
        putUp = 0;
        House.Look(theirs);
        if(TheirsFor(item, fresh, own, spot) is { } one) {
            sizes.TryAdd(item.P.Id, item.P.Size > PoolBiggest ? 1 : item.P.Size);
            item.P.Size = TheirSize;
            if(item.P.Pose != 0) scene.SetPose(item.P.Owner, item.P.Id, 0);
            // (it's the same either way round: as it's turned already)
            var way = MathF.Cos(one.Yaw - yaw) < 0 ? one.Yaw + MathF.PI : one.Yaw;
            scene.Put(item.P.Id, one.At - Vector3.UnitY * TheirSunk, way);
            return;
        }
        if(sizes.Remove(item.P.Id, out var was)) item.P.Size = was; else if(item.P.Size > PoolBiggest) item.P.Size = 1;
        if(own && !chosen.Contains(item.P.Id) && SelfActor() is { } me && Root(me.Address, out var at, out _, out _)) {
            var high = spot.Y - at.Y; var pose = high > .55f ? 1 : high < .45f ? 0 : item.P.Pose;
            if(pose != item.P.Pose && Games.Pool.poolMine.Length == 0) scene.SetPose(item.P.Owner, item.P.Id, pose);
        }
        scene.Put(item.P.Id, spot, yaw);
    }

    private HouseTables.Table? TheirsFor(RpItem item, bool fresh, bool dragged, Vector3 spot) {
        HouseTables.Table? best = null;
        var near = fresh ? TakenWithin : dragged ? SnapsWithin : There;
        if(!fresh && !dragged) spot = item.P.PutAt + Vector3.UnitY * (item.P.Size > PoolBiggest ? TheirSunk : 0);
        foreach(var one in theirs) {
            if(MathF.Abs(one.At.Y - spot.Y) > SameFloor || Flat(one.At, spot) is var far && far >= near || Taken(one, item)) continue;
            (best, near) = (one, far);
        }
        return best;
    }
    private bool Taken(in HouseTables.Table one, RpItem but) { foreach(var item in props.All) if(item != but && item.P.Rig.Kind == "pool" && item.P.Placed && StandsIn(item.P, one)) return true; return false; }

    internal void PoolSized(RpItem item, float to) { if(!RpAdopt(item)) return; item.P.Size = Math.Clamp(to, PoolSmallest, PoolBiggest); props.Scene?.Put(item.P.Id, item.P.PutAt, item.P.PutYaw); Games.Pool.PoolLiveOf(PoolKey(item)).Stirs = true; }
    internal void PoolPosed(RpItem item, int pose) { chosen.Add(item.P.Id); props.Scene?.SetPose(item.P.Owner, item.P.Id, pose); }

    /// <summary>(The UI, every frame) theirs out of sight wherever one of ours is to be seen in its place, a pair's too, and back once it isn't.</summary>
    internal void PoolTheirs() {
        var any = false;
        foreach(var item in props.All) any |= item.P.Rig.Kind == "pool" && item.P.Placed;
        if(!any) { PoolTheirsBack(); return; }
        if(renderFrame % LookEvery == 0) House.Look(theirs);
        foreach(var one in theirs) {
            var ours = false;
            foreach(var item in props.All) ours |= item.P.Rig.Kind == "pool" && item.P.Placed && !item.Going && (item.Shown || its.Placed.OnlyGhost(item.P.Id)) && StandsIn(item.P, one);
            // (said each frame: the game may have drawn it anew)
            if(ours) { hidden.Add(one.Place); House.Show(one.Place, false); } else if(hidden.Remove(one.Place)) House.Show(one.Place, true);
        }
    }

    /// <summary>All of theirs to be seen again.</summary>
    internal void PoolTheirsBack() {
        if(hidden.Count == 0) return;
        foreach(var place in hidden) House.Show(place, true);
        hidden.Clear();
    }
}
