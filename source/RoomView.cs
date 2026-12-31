using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What your camera's in: under a pool's water or a tub's, or in a sauna full of steam; and a pool that's set to look deep. Worked out here, drawn by the overlay (RoomSight).</summary>
internal sealed class RoomView(GameParts parts, GameHub games) : Game(parts, games) {
    private float wet, thick; private bool under;
    private const float Dries = 4.5f, SeesDeep = 45, SeesTop = 20, SeesSteam = 16;

    /// <summary>Water thrown up there: some of it on the glass, if the camera's near.</summary>
    internal void Drops(Vector3 at, float much) { if(CameraPosition(out var eye) && Vector3.Distance(eye, at) is var far && far < 3.2f) wet = MathF.Max(wet, much * (1 - far / 3.6f)); }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        var seen = CameraPosition(out var eye); var off = !config.Enabled || !config.RpRooms || phone.IsOut || !seen; if(off || !Look(eye, dt, out var room)) { under = false; thick = 0; wet = off ? 0 : MathF.Max(0, wet - dt / Dries); its.Overlay.Hide(OverlayLayer.Room); return; }
        var now = Environment.TickCount64; if(!its.Ghosts.GhostHostReady(now, PictureFor.Effect)) return;
        its.Overlay.Show(OverlayLayer.Room, room with { At = now, Through = OverlayView(), Eye = eye });
    }

    private bool Look(Vector3 eye, float dt, out RoomSight room) {
        room = default!; RpItem? deep = null; var near = SeesDeep; RpItem? top = null; var nearest = SeesTop; RpItem? steams = null; var most = .02f; var rate = MathF.Min(dt, .1f);
        foreach(var item in props.All) {
            var p = item.P; if(item.Going || !p.Placed || !item.Shown) continue; var far = Vector3.Distance(eye, p.Grip.At); if(far > SeesDeep) continue; var rig = p.Rig;
            if(rig.Wet > 0) {
                var own = Vector3.Transform(eye - p.Grip.At, Quaternion.Inverse(p.Grip.Turn)) / p.Size;
                // (its water's at the lens, or over it: a hand's breadth before the eye some of the glass may be under already)
                if(far < 8 * p.Size && own.Z < rig.Wet + .14f / p.Size && own.Z > rig.Deep - .15f && Off(rig, new(own.X, own.Y)) < .02f) {
                    var is_ = own.Z < rig.Wet; if(under && !is_) wet = 1; under = is_; if(is_) wet = 0; else wet = MathF.Max(0, wet - rate / Dries); room = Water(item, 0); return true;
                }
                if(rig.Kind == "swim" && PoolLook.Of(p.Pose).Looks > 0 && far < near) (deep, near) = (item, far);
                if(own.Z > rig.Wet && far - 2.5f * p.Size < nearest) (top, nearest) = (item, far - 2.5f * p.Size);
            }
            if(rig.Kind == "sauna" && far < SeesSteam) { var (steam, burst) = Games.Around.Saunas.How(item); var much = steam + .6f * burst; if(much > most) (steams, most) = (item, much); }
        }
        if(under) { wet = 1; under = false; } wet = MathF.Max(0, wet - rate / Dries);
        thick += ((steams == null ? 0 : most) - thick) * (1 - MathF.Exp(-rate * 3));
        if(steams != null && (deep == null || Vector3.Distance(eye, steams.P.Grip.At) < 3.5f)) { room = Steam(steams, eye); return true; }
        if(deep != null) { room = Water(deep, PoolLook.Of(deep.P.Pose).Looks); return true; }
        // (its surface, from over it: the model's is clear glass)
        if(top != null) { room = Water(top, 0); return true; }
        if(wet > .01f) { room = new(eye - Vector3.UnitY * 50, Quaternion.Identity, 1, false, new(1, 1, 1, 0), new(-1e3f, -1e3f, 0, 0), new(1, 1, 1, 0), default, wet, Calm, Pools.Tide, 0, null); return true; }
        return false;
    }
    private float Calm => config.RpScreenCalm ? 1 : 0;
    /// <summary>How far outside a tub's or a pool's water that is.</summary>
    private static float Off(PropRig rig, Vector2 at) { if(BasinShape.Of(rig) is { Is: true } pool) return pool.Off(at); var tub = TubShape.Of(rig); return at.Length() - tub.Edge * tub.Far(MathF.Atan2(at.Y, at.X)); }

    private RoomSight Water(RpItem item, float deep) {
        var p = item.P; var rig = p.Rig; var pool = BasinShape.Of(rig); var tub = TubShape.Of(rig); var stir = pool.Is ? Games.Around.Pools.Stirred(p.Id) : .10f;
        // (its own colour, as it's dyed: the last of the four. The light in it: that one brightened, or as its lamps go round)
        var dye = PoolLights.Water(item); var lamp = p.Lit && pool.Is ? PoolLights.Of(item) : Vector3.Zero;
        var shape = pool.Is ? new Vector4(pool.Long - pool.Thick, pool.Wide - pool.Thick, MathF.Max(pool.Corner - pool.Thick, .02f), 0) : new Vector4(tub.Edge, tub.Edge, tub.Edge, tub.Square > 0 ? tub.Square : 2);
        return new(p.Grip.At, p.Grip.Turn, p.Size, false, shape, new(rig.Wet, rig.Deep, stir, deep), new(dye, .55f), new(lamp, lamp == default ? 0 : 1), wet, Calm, Pools.Tide, 0, null);
    }
    private RoomSight Steam(RpItem item, Vector3 eye) {
        var p = item.P; var g = p.Rig.Garden!; var r = g.Room; var inside = Saunas.Within(p.Rig, Vector3.Transform(eye - p.Grip.At, Quaternion.Inverse(p.Grip.Turn)) / p.Size, .25f); var burst = Games.Around.Saunas.How(item).Burst;
        return new(p.Grip.At, p.Grip.Turn, p.Size, true, new(r[0], r[1], r[2], r[3]), new(g.Stones[1], burst, 0, 0), new(.93f, .95f, .96f, Math.Clamp(thick, 0, 1.2f)), new(1, .82f, .58f, p.Lit ? 1 : .3f), 0, Calm, Pools.Tide, 0, null);
    }
    internal void Off() { its.Overlay.Hide(OverlayLayer.Room); (wet, thick, under) = (0, 0, false); }
}

/// <summary>What colour a pool's lamps are now: its water's, or slowly from one to the next, the same on every screen.</summary>
internal static class PoolLights {
    private const float Round = 36;                         // (seconds, once through all of them)
    /// <summary>The water's own colour, as it's dyed: the last of the four.</summary>
    internal static Vector3 Water(RpItem item) => Vector3.Clamp(item.Dyes.Length == 24 ? PropDyes.RpDyeAt(item.Dyes, 3) : item.P.Rig.Zones.Length > 3 ? PropDyes.RpDyeAt(item.P.Rig.Zones[3], 0) : Vector3.One, Vector3.Zero, Vector3.One);
    internal static Vector3 Of(RpItem item) {
        if(!PoolLook.Of(item.P.Pose).Changing) { var own = Water(item); return Vector3.Lerp(own / MathF.Max(MathF.Max(own.X, own.Y), MathF.Max(own.Z, .1f)), Vector3.One, .25f); }
        var t = Pools.Tide / Round; t -= MathF.Floor(t); float H(float by) { var h = (t + by) % 1 * 6; return Math.Clamp(MathF.Abs(h - 3) - 1, 0, 1); } return Vector3.Lerp(new(H(0), H(2f / 3), H(1f / 3)), Vector3.One, .15f);
    }
}
