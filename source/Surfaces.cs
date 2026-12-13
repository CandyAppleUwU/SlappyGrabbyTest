using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

// Where the cum lands: the floor - or what someone's lying on. A bed, a couch, a platform, a table top in a house has no
// floor the game's collision knows (nothing to stand on), so cum went through it to the floor below. Whoever's around
// lying, sitting or kneeling up on something: what they rest on is taken as a floor too, round where they are - its
// height from their own body (the underside of their trunk and legs - not hands, head or feet, which hang off edges or
// stand on the floor). Further out than that: the real floor.
public sealed partial class Plugin {
    // (what rests on the bed / couch: the trunk and legs - each bone and how far above its skin's underside it sits, for an
    // ordinary body (m, times their size). Hands, head and feet left out: a hand or foot hanging off the edge, or feet on
    // the floor (heels and all) under a couch, aren't what they're lying or sitting on)
    private static readonly (string Bone, float Above)[] RestingBones = {
        ("j_kosi", 0.10f), ("j_sebo_a", 0.10f), ("j_sebo_b", 0.11f), ("j_sebo_c", 0.11f),
        ("j_asi_a_l", 0.08f), ("j_asi_a_r", 0.08f), ("j_asi_b_l", 0.055f), ("j_asi_b_r", 0.055f),
    };
    private static readonly string[] FeetBones = { "j_asi_d_l", "j_asi_d_r" };

    /// <summary>The surface under a spot for the cum: the floor - or, near someone up on something, what they're on.</summary>
    private float CumFloor(Vector3 spot, float ground) {
        var floor = FloorUnder(spot, ground) is { } found && found <= spot.Y && found > ground - 3f ? found : ground;
        foreach(var actor in SupportActors()) {
            if(BodySupport(actor, spot, out var top) && top <= spot.Y + 0.01f && top > floor + 0.05f) floor = top;
            // (standing on it - a bed, a table: where the game has them stand, whatever heels lift the body by)
            if(StandingOn(actor, spot, out var stand) && stand <= spot.Y + 0.01f && stand > floor + 0.05f) floor = stand;
        }
        return floor;
    }

    private const float StandReach = 1.2f;   // (m round where they stand: the bed / table they're up on still there)

    /// <summary>Where the game has them standing (their own position - not the body, which heels lift), if the spot's
    /// round them.</summary>
    private unsafe bool StandingOn(nint actor, Vector3 spot, out float top) {
        top = 0;
        if(actor == 0 || !ObjectAlive(actor)) return false;
        var at = (Vector3)((FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)actor)->Position;
        if(!float.IsFinite(at.X + at.Y + at.Z)) return false;
        var flat = new Vector2(spot.X - at.X, spot.Z - at.Z);
        if(flat.Length() > StandReach) return false;
        top = at.Y;
        return true;
    }

    /// <summary>Who's around to rest cum on: you, your copy, whoever's in a DPS or being stroked, your pairs, and the
    /// players near the camera.</summary>
    private List<nint> SupportActors() {
        var list = new List<nint>();
        void Add(nint a) { if(a != 0 && !list.Contains(a)) list.Add(a); }
        Add(SelfActor()?.Address ?? 0);
        Add(testClone);
        foreach(var (from, on, _, _) in dpsNow) { Add(from); Add(on); }
        foreach(var (from, on, _) in handStrokesNow) { Add(from); Add(on); }
        foreach(var remote in remotes.Values) Add(remote.Owner);
        foreach(var near in softNearby) Add(near);
        return list;
    }

    /// <summary>What someone's resting on, under this spot: the underside of their trunk and legs (the lowest of them - a
    /// bone's height less how far it sits above its skin) - if they're not standing, and the spot's within their reach.
    /// False: not near them, or on their feet.</summary>
    private unsafe bool BodySupport(nint actor, Vector3 spot, out float top) {
        top = 0;
        if(actor == 0 || !ObjectAlive(actor)) return false;
        var pose = Pose(actor, out _);
        if(pose == null || pose->ModelInSync == 0 || !Root(actor, out var rootAt, out var rootTurn, out var rootScale)) return false;
        var body = HandBody(actor);
        var size = Math.Clamp(rootScale.Y, 0.3f, 3f);
        float underside = float.MaxValue, minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue, hipY = float.NaN;
        var found = 0;
        foreach(var (name, above) in RestingBones) {
            var index = BoneIndex(body, pose, name);
            if(index < 0 || !Read(pose, index, out var local, out _)) continue;
            var world = rootAt + Vector3.Transform(local * rootScale, rootTurn);
            if(name == "j_kosi") hipY = world.Y;
            underside = MathF.Min(underside, world.Y - above * size);
            minX = MathF.Min(minX, world.X); maxX = MathF.Max(maxX, world.X);
            minZ = MathF.Min(minZ, world.Z); maxZ = MathF.Max(maxZ, world.Z);
            found++;
        }
        if(found < 4 || float.IsNaN(hipY)) return false;
        // (standing - hips well up over the feet: not resting on anything. Heels lift the feet and the hips together)
        var feetY = float.MaxValue;
        foreach(var name in FeetBones) {
            var index = BoneIndex(body, pose, name);
            if(index >= 0 && Read(pose, index, out var local, out _)) feetY = MathF.Min(feetY, (rootAt + Vector3.Transform(local * rootScale, rootTurn)).Y);
        }
        if(feetY < float.MaxValue && hipY - feetY > 0.62f * size) return false;
        const float round = 0.4f;   // (round them: about where the bed / couch under them still is)
        if(spot.X < minX - round || spot.X > maxX + round || spot.Z < minZ - round || spot.Z > maxZ + round) return false;
        top = underside;
        return true;
    }
}
