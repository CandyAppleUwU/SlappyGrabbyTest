using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Where a pool table of yours stands, and how big it is there.</summary>
internal sealed class PoolPlace(GameParts parts, GameHub games) : Game(parts, games) {
    /// <summary>What's to stand on what's under the mouse: on the floor it's a whole table, on something higher only its top.</summary>
    internal void PoolStands(PropScene scene, RpItem item, Vector3 spot, float yaw, bool own) {
        if(own && SelfActor() is { } me && Root(me.Address, out var at, out _, out _)) {
            var high = spot.Y - at.Y; var pose = high > .25f ? 1 : high < .12f ? 0 : item.P.Pose;
            if(pose != item.P.Pose && Games.Pool.poolMine.Length == 0) scene.SetPose(item.P.Owner, item.P.Id, pose);
        }
        scene.Put(item.P.Id, spot, yaw);
    }
    internal const float PoolSmallest = .70f, PoolBiggest = 1.35f;
    internal void PoolSized(RpItem item, float to) { if(!RpAdopt(item)) return; item.P.Size = Math.Clamp(to, PoolSmallest, PoolBiggest); props.Scene?.Put(item.P.Id, item.P.PutAt, item.P.PutYaw); Games.Pool.PoolLiveOf(PoolKey(item)).Stirs = true; }
}
