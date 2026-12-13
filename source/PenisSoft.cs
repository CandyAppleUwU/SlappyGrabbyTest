using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using FFXIVClientStructs.Havok.Animation.Rig;

namespace GrabbySlappy;

// After coming: the shaft goes soft - drooping, a little thinner - and firms up again after 30 to 60 s more of it (in
// someone, or stroked), or by itself after a while. The balls throb as it shoots (Climax.cs' throbs) and draw in after,
// back as they were over 3 minutes (or a new zone). Worked out on everyone's plugin from the climaxes it already sees -
// each one's own settings sent along.
public sealed partial class Plugin {
    private const float SoftenFor = 25f;         // (s: soft after coming, over this long)
    private const float SoftByItself = 300f;     // (s: firm again by itself, nothing more happening)
    private const float BallsBackAfter = 180f;   // (s: the balls back as they were)
    private static readonly float[] SoftShare = { 0.34f, 0.26f, 0.19f, 0.13f, 0.08f };   // (of the droop: at each bone down the shaft)
    private static readonly string[] BallBones = { "iv_kintama_phys_l", "iv_kintama_phys_r" };
    private static readonly string[] BallBonesElse = { "iv_kougan_l", "iv_kougan_r" };

    private sealed class SoftState {
        public double CameAt;
        public float Soft, Stim, FirmAfter, Shrink, InBlend;
        public bool Firming;
    }
    private readonly Dictionary<nint, SoftState> softStates = new();   // (the bone update's)
    private readonly System.Collections.Concurrent.ConcurrentQueue<nint> softCame = new();
    private readonly HashSet<int> softTouched = new();

    private (bool Softens, bool Shrinks) PenisSoftOf(nint actor) {
        if(SelfActor() is { } me && me.Address == actor) return (config.PenisSoftens, config.BallsShrink);
        if(RemoteFor(actor)?.PenisSoft is { } theirs) return theirs;
        return (config.PenisSoftens, config.BallsShrink);
    }

    /// <summary>Someone came (you too): their shaft softens after, their balls draw in.</summary>
    internal void PenisCame(nint actor) { if(actor != 0) softCame.Enqueue(actor); }

    private uint softTerritory;

    /// <summary>(Render, before the climax's throbs.) Each one who came: soft, or firming up again.</summary>
    private unsafe void ApplyPenisSoft() {
        // (a new zone: everyone's as they were)
        if(Client.TerritoryType != softTerritory) { softTerritory = Client.TerritoryType; softStates.Clear(); }
        var now = clock.Elapsed.TotalSeconds;
        while(softCame.TryDequeue(out var who)) {
            if(!softStates.TryGetValue(who, out var s)) {
                if(softStates.Count > 32) softStates.Clear();
                softStates[who] = s = new SoftState();
            }
            s.CameAt = now; s.Stim = 0f; s.Firming = false;
            s.FirmAfter = 30f + random.NextSingle() * 30f;
        }
        if(softStates.Count == 0) return;
        var dt = Math.Clamp(lastDt, 0.001f, 0.1f);
        List<nint>? gone = null;
        foreach(var (actor, s) in softStates) {
            if(!ObjectAlive(actor) || DrawnLalafell(actor)) { (gone ??= new()).Add(actor); continue; }
            var (softens, shrinks) = PenisSoftOf(actor);
            var after = (float)(now - s.CameAt - ClimaxLength);
            // (more of it - in someone, or stroked - once it's gone soft: firms up again after a while of that)
            var inside = false;
            var stimulated = false;
            foreach(var (from, on, which, _) in dpsNow)
                if(from == actor) {
                    stimulated = true;
                    if(which == 2 || (holeStates.TryGetValue((on, which), out var h) && now - h.Seen < 0.2 && h.Want > 0.05f)) inside = true;
                }
            foreach(var (_, on, _) in handStrokesNow) if(on == actor) stimulated = true;
            if(after > 5f && stimulated) s.Stim += dt;
            if(s.Stim >= s.FirmAfter || after > SoftByItself) s.Firming = true;
            var want = !softens || s.Firming || after < 0f ? 0f : Math.Clamp(after / SoftenFor, 0f, 1f);
            s.Soft += (want - s.Soft) * (1 - MathF.Exp(-dt * (want < s.Soft ? 0.8f : 3f)));
            // (in someone: the shaft goes where it's put - the droop eased off, not snapped)
            s.InBlend += ((inside ? 1f : 0f) - s.InBlend) * (1 - MathF.Exp(-dt * 6f));
            var shrinkWant = !shrinks || after < 0f ? 0f : after < 10f ? after / 10f : MathF.Max(0f, 1f - (after - 10f) / (BallsBackAfter - 10f));
            s.Shrink += (shrinkWant - s.Shrink) * (1 - MathF.Exp(-dt * 0.6f));
            if(s.Firming && s.Soft < 0.003f && (after > BallsBackAfter || !shrinks) && s.Shrink < 0.003f) { (gone ??= new()).Add(actor); continue; }
            if(FarFromCamera(actor)) continue;
            try { SoftPose(actor, s.Soft * (1f - s.InBlend), s.Shrink); }
            catch(Exception ex) { Log.Warning($"[soft] {ex.Message}"); (gone ??= new()).Add(actor); }
        }
        if(gone != null) foreach(var who in gone) softStates.Remove(who);
    }

    private unsafe void SoftPose(nint actor, float soft, float shrink) {
        if(soft < 0.002f && shrink < 0.002f) return;
        var pose = Pose(actor, out _);
        if(pose == null || pose->ModelInSync == 0 || pose->Skeleton == null) return;
        var body = HandBody(actor);
        // (the shaft: drooping toward the ground - most at the base - and a little thinner. The erect one only: a flaccid
        // one hangs as it is)
        if(soft >= 0.002f && PenisModeOf(actor) == PenisErect && Root(actor, out _, out var rootTurn, out _)) {
            var down = Vector3.Transform(-Vector3.UnitY, Quaternion.Inverse(rootTurn));
            var droop = SmoothStep(Math.Clamp(soft, 0f, 1f)) * 80f * MathF.PI / 180f;
            softTouched.Clear();
            for(var k = 0; k < SoftShare.Length && k + 1 < ErectBones.Length; k++) {
                int b = BoneIndex(body, pose, ErectBones[k]), next = BoneIndex(body, pose, ErectBones[k + 1]);
                if(b < 0 || next < 0 || !Read(pose, b, out var at, out _) || !Read(pose, next, out var nextAt, out _)) break;
                var along = nextAt - at;
                if(along.LengthSquared() < 1e-10f) continue;
                along = Vector3.Normalize(along);
                var axis = Vector3.Cross(along, down);
                if(axis.LengthSquared() < 1e-6f) continue;   // (hanging straight down already)
                var toward = MathF.Acos(Math.Clamp(Vector3.Dot(along, down), -1f, 1f));
                var angle = MathF.Min(droop * SoftShare[k], toward);
                RotateSubtree(body, pose, b, at, Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), angle), softTouched);
            }
            var thin = 1f - 0.08f * soft;
            foreach(var name in ErectBones) {
                var bone = BoneAt(pose, BoneIndex(body, pose, name), hkaPose.PropagateOrNot.DontPropagate);
                if(bone == null) continue;
                bone->Scale.X *= thin; bone->Scale.Y *= thin; bone->Scale.Z *= thin;
            }
        }
        if(shrink >= 0.002f) ScaleBalls(body, pose, 1f - 0.2f * SmoothStep(Math.Clamp(shrink, 0f, 1f)));
    }

    /// <summary>Both balls made bigger or smaller (round where each hangs from) - with all that hangs off them.</summary>
    private static unsafe void ScaleBalls(Body body, hkaPose* pose, float by) {
        if(MathF.Abs(by - 1f) < 1e-4f || !float.IsFinite(by)) return;
        for(var side = 0; side < 2; side++) {
            var i = BoneIndex(body, pose, BallBones[side]);
            if(i < 0) i = BoneIndex(body, pose, BallBonesElse[side]);
            if(i < 0 || i >= pose->ModelPose.Length) continue;
            var root = BoneAt(pose, i, hkaPose.PropagateOrNot.DontPropagate);
            if(root == null) continue;
            var pivot = ToVector(root->Translation);
            foreach(var index in Subtree(body, pose, i)) {
                var bone = BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate);
                if(bone == null) continue;
                var at = pivot + (ToVector(bone->Translation) - pivot) * by;
                bone->Translation.X = at.X; bone->Translation.Y = at.Y; bone->Translation.Z = at.Z;
                bone->Scale.X *= by; bone->Scale.Y *= by; bone->Scale.Z *= by;
            }
        }
    }

    private string PenisSoftState() => $",\"pd\":[{(config.PenisSoftens ? 1 : 0)},{(config.BallsShrink ? 1 : 0)}]";

    private static void ReceivePenisSoft(RemotePlayer remote, JsonElement d) {
        remote.PenisSoft = d.TryGetProperty("pd", out var p) && p.ValueKind == JsonValueKind.Array && p.GetArrayLength() == 2 &&
                           p[0].TryGetInt32(out var a) && p[1].TryGetInt32(out var b) ? (a != 0, b != 0) : null;
    }
}
