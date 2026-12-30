using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.Havok.Animation.Rig;

namespace GrabbySlappy;

// Prefer Eve's nf_bulge_a (hips to navel), then the YAS belly bones. Their own physics is already in the pose.
// When neither follows what's worn, Jiggle.cs widens the lower spine.
internal sealed partial class Jiggles {
    private const string BulgeBoneName = "nf_bulge_a";
    private const float BulgeOut = 0.09f;                         // (m out for an amount of 1: at 100%, all the way in, the skin comes out as far as by the spine - 3 cm)
    private const float BulgeDrop = 0.07f;                        // (...and this much of that down)
    private static readonly Vector3 BulgeGrow = new(6.6f, 4.8f, 7f);   // (how much wider / taller / deeper it gets, per metre out)
    private const float BulgeSwells = 14f, BulgeSinks = 9f;       // (a second: it goes with the strokes closer than the spine does)

    /// <summary>Move the selected belly bones together. A redraw can replace the skeleton before the skin is read again.</summary>
    private unsafe bool BellyByBone(nint actor, Body body, hkaPose* pose, string[] names, float amount) {
        int hips = BoneIndex(body, pose, "j_kosi");
        if(hips < 0 || !Read(pose, hips, out _, out var hipsTurn)) return false;
        var by = amount * BulgeOut;
        // (out the way the hips face - not the bone's own way: its physics swings it)
        var move = Vector3.Transform(new Vector3(0f, -BulgeDrop, 1f) * by, Quaternion.Normalize(hipsTurn * Quaternion.Inverse(RestTransform(pose, hips).Turn)));
        if(!float.IsFinite(move.X + move.Y + move.Z)) return false;
        var moved = false;
        foreach(var name in names) {
            var belly = BoneIndex(body, pose, name);
            if(belly < 0 || belly >= pose->ModelPose.Length) continue;
            // YAS splits the weights across bones with different rest axes, attached to both hips and spine.
            var rest = RestTransform(pose, belly);
            float Grow(Vector3 axis) { var way = Vector3.Transform(axis, rest.Turn); return 1f + by * Vector3.Dot(way * way, BulgeGrow); }
            var grow = new Vector3(Grow(Vector3.UnitX), Grow(Vector3.UnitY), Grow(Vector3.UnitZ));
            if(!float.IsFinite(grow.X + grow.Y + grow.Z) || !BellyPut(actor, pose, belly, move, grow)) continue;
            moved = true;
            if(name == BulgeBoneName)   // (Eve's clothing copies sit right on the bone)
                foreach(var clothes in JiggleBelow(pose, belly)) BellyPut(actor, pose, clothes, move, grow);
        }
        return moved;
    }

    private unsafe bool BellyPut(nint actor, hkaPose* pose, int index, Vector3 move, Vector3 grow) {
        var bone = BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate);
        if(bone == null) return false;
        var start = JiggleStart(pose, index, *bone);
        var result = start;
        result.Translation.X += move.X; result.Translation.Y += move.Y; result.Translation.Z += move.Z;
        result.Scale.X *= grow.X; result.Scale.Y *= grow.Y; result.Scale.Z *= grow.Z;
        JiggleWrite(actor, pose, index, bone, start, result);
        return true;
    }

    /// <summary>Choose one set of weighted bones while reading the outfit, before the skin points are thinned.</summary>
    internal static string[]? BulgeBonesWorn(SkinCloud cloud, Dictionary<ZoneKind, Dictionary<string, List<SkinVertex>>> found, out string why) {
        why = "nothing worn follows it";
        var nf = new HashSet<int>();
        var yas = new HashSet<int>();
        var rue = ZoneDef.RueBelly;
        for(var i = 0; i < cloud.BoneNames.Count; i++) {
            var name = cloud.BoneNames[i];
            if(name.EndsWith(BulgeBoneName, StringComparison.Ordinal)) nf.Add(i);
            else if(name == rue.Bone || Array.IndexOf(rue.Carry, name) >= 0) yas.Add(i);
        }
        if(nf.Count > 0 && cloud.Rest.ContainsKey(BulgeBoneName) && FollowsBelly(found, nf, 0.1f, out why)) return [BulgeBoneName];
        // Rue+ Yiggle's chest and legs peak at just 24/255 and 25/255 even with the YAS weights added together.
        if(yas.Count > 0 && FollowsBelly(found, yas, 0.05f, out why)) return yas.Select(i => cloud.BoneNames[i]).ToArray();
        return null;
    }

    /// <summary>(As the skin's read) whether the belly can bulge by its bone: the body or legs worn follow it - their skin,
    /// or a suit in its place - and so does what's right on them: clothes that don't, it would come out through; skin next
    /// to it that doesn't (the other half of the body), it would tear off at the waist.</summary>
    private static bool FollowsBelly(Dictionary<ZoneKind, Dictionary<string, List<SkinVertex>>> found, HashSet<int> slots, float follows, out string why) {
        const float cube = 0.025f, bare = 0.02f;
        // (by cube: the most each piece there follows it, and whether it's skin)
        var pieces = new Dictionary<long, Dictionary<int, (float Most, bool Skin)>>();
        foreach(var byFile in found.Values)
            foreach(var list in byFile.Values)
                foreach(var v in list) {
                    var on = 0f;
                    for(var k = 0; k < v.Bones.Length; k++) if(slots.Contains(v.Bones[k])) on += v.Weights[k];
                    var key = CubeKey(v.Rest, cube);
                    if(!pieces.TryGetValue(key, out var there)) pieces[key] = there = new();
                    there[v.Model] = (there.TryGetValue(v.Model, out var had) ? MathF.Max(had.Most, on) : on, v.OwnSkin);
                }
        int spots = 0, covered = 0, torn = 0;
        foreach(var there in pieces.Values) {
            bool follow = false, skinFollows = false, stiffClothes = false, stiffSkin = false;
            foreach(var (most, own) in there.Values) {
                if(most >= follows) { follow = true; skinFollows |= own; }
                if(most < bare) { if(own) stiffSkin = true; else stiffClothes = true; }
            }
            if(!follow) continue;
            spots++;
            if(stiffClothes) covered++;
            if(stiffSkin && skinFollows) torn++;
        }
        why = $"{spots} spots follow it, {covered} of them by clothes that don't, {torn} by skin that doesn't";
        return spots >= 8 && covered * 4 < spots && torn < 3;
    }
}
