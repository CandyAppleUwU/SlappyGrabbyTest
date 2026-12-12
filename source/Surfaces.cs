using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

// Where the cum lands: the floor - or what someone's lying on. A bed, a couch, a platform, a table top in a house has no
// floor the game's collision knows (nothing to stand on), so cum went through it to the floor below. Whoever's around
// lying, sitting or kneeling up on something: what they rest on is taken as a floor too, round where they are - its
// height from their own body (the lowest of their hips, back, legs, feet, hands, a little under them). Further out than
// that: the real floor.
public sealed partial class Plugin {
    private static readonly string[] SupportBones = { "j_kosi", "j_sebo_a", "j_sebo_b", "j_sebo_c", "j_kao", "j_asi_a_l", "j_asi_a_r", "j_asi_b_l", "j_asi_b_r", "j_asi_d_l", "j_asi_d_r", "j_te_l", "j_te_r" };

    /// <summary>The surface under a spot for the cum: the floor - or, near someone up on something, what they're on.</summary>
    private float CumFloor(Vector3 spot, float ground) {
        var floor = FloorUnder(spot, ground) is { } found && found <= spot.Y && found > ground - 3f ? found : ground;
        foreach(var actor in SupportActors()) {
            if(BodySupport(actor, spot, out var top) && top <= spot.Y + 0.01f && top > floor + 0.08f) floor = top;
        }
        return floor;
    }

    /// <summary>Who's around to rest cum on: you, your partner or copy, whoever's in a DPS with you.</summary>
    private List<nint> SupportActors() {
        var list = new List<nint>();
        var me = SelfActor()?.Address ?? 0;
        if(me != 0) list.Add(me);
        if(testClone != 0 && !list.Contains(testClone)) list.Add(testClone);
        foreach(var (from, on, _, _) in dpsNow) { if(!list.Contains(from)) list.Add(from); if(!list.Contains(on)) list.Add(on); }
        return list;
    }

    /// <summary>What someone's resting on, under this spot: the height of their lowest part a little under it - if the spot's
    /// within their reach (their parts' spread, and a hand's width round it). False: not near them.</summary>
    private unsafe bool BodySupport(nint actor, Vector3 spot, out float top) {
        top = 0;
        if(actor == 0 || !ObjectAlive(actor)) return false;
        var pose = Pose(actor, out _);
        if(pose == null || pose->ModelInSync == 0 || !Root(actor, out var rootAt, out var rootTurn, out var rootScale)) return false;
        var body = HandBody(actor);
        float lowest = float.MaxValue, minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        var found = 0;
        foreach(var name in SupportBones) {
            var index = BoneIndex(body, pose, name);
            if(index < 0 || !Read(pose, index, out var local, out _)) continue;
            var world = rootAt + Vector3.Transform(local * rootScale, rootTurn);
            lowest = MathF.Min(lowest, world.Y);
            minX = MathF.Min(minX, world.X); maxX = MathF.Max(maxX, world.X);
            minZ = MathF.Min(minZ, world.Z); maxZ = MathF.Max(maxZ, world.Z);
            found++;
        }
        if(found < 4) return false;
        // (standing - hips well up over the lowest part: not resting on anything; heels lifting you up made the floor
        // under your feet a "couch" a few cm up, and the cum floated there)
        var hipIndex = BoneIndex(body, pose, "j_kosi");
        if(hipIndex >= 0 && Read(pose, hipIndex, out var hipLocal, out _)) {
            var hipY = (rootAt + Vector3.Transform(hipLocal * rootScale, rootTurn)).Y;
            if(hipY - lowest > 0.68f * MathF.Max(rootScale.Y, 0.3f)) return false;
        }
        const float round = 0.45f;   // (round them: about where the bed / couch under them still is)
        if(spot.X < minX - round || spot.X > maxX + round || spot.Z < minZ - round || spot.Z > maxZ + round) return false;
        top = lowest - 0.045f * MathF.Max(rootScale.Y, 0.3f) + Math.Clamp(config.CumSurfaceOffset, -15f, 15f) / 100f;
        return true;
    }
}
