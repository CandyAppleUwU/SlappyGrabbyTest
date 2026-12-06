using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;

namespace GrabbySlappy;

// Limp parts on yourself (/slappy dangle), picked part by part - arms, legs, torso, hips. Each one a weight on a rod
// from what it hangs on, left to gravity: the animation no longer moves it - only as far as the joint goes from where the
// animation would have it. A back slumps forward (drawn there - it'd only topple and spin, left to gravity). Pairs see it (which parts are sent).
public sealed partial class Plugin {
    internal const int LooseArms = 1, LooseLegs = 2, LooseTorso = 8, LooseHips = 16, LoosePenis = 32;   // (4: was the head)
    internal const int LooseAll = LooseArms | LooseLegs | LooseTorso | LooseHips | LoosePenis;
    private const int LooseParts = 6;   // (how many strengths: one per bit, the head's unused)

    /// <summary>One limp part: the bone, what its end is (two: halfway between), how fast its swinging dies down, how
    /// far off the animation it may get (degrees - a joint's reach, nothing more), and - a back, a head: it stands up off
    /// what it hangs on, so gravity would only tip it over the edge and spin it round its reach - how hard it's drawn to
    /// slumped forward instead (none: it hangs).</summary>
    private readonly record struct LooseSpec(int Part, string Bone, string Tip, float Damp, float Most, float Slump = 0f, string Tip2 = "");

    // (parents first: a part's swing takes what hangs on it along, which then hangs from there)
    private static readonly LooseSpec[] LooseSpecs = {
        new(LooseTorso, "j_sebo_a", "j_kubi", 5f, 40f, 30f),
        new(LooseHips, "j_kosi", "j_asi_b_l", 4f, 45f, 0f, "j_asi_b_r"),
        new(LooseArms, "j_ude_a_l", "j_ude_b_l", 1.6f, 170f),
        new(LooseArms, "j_ude_a_r", "j_ude_b_r", 1.6f, 170f),
        new(LooseArms, "j_ude_b_l", "j_te_l", 1.8f, 150f),
        new(LooseArms, "j_ude_b_r", "j_te_r", 1.8f, 150f),
        new(LooseLegs, "j_asi_a_l", "j_asi_b_l", 2.2f, 100f),
        new(LooseLegs, "j_asi_a_r", "j_asi_b_r", 2.2f, 100f),
        new(LooseLegs, "j_asi_b_l", "j_asi_d_l", 2.2f, 120f),
        new(LooseLegs, "j_asi_b_r", "j_asi_d_r", 2.2f, 120f),
        // (the penis: link by link down its chain - the erect one only; the soft one has its own physics)
        new(LoosePenis, "iv_ochinko_a", "iv_ochinko_b", 2.6f, 35f),
        new(LoosePenis, "iv_ochinko_b", "iv_ochinko_c", 2.4f, 30f),
        new(LoosePenis, "iv_ochinko_c", "iv_ochinko_d", 2.2f, 30f),
        new(LoosePenis, "iv_ochinko_d", "iv_ochinko_e", 2.0f, 30f),
        new(LoosePenis, "iv_ochinko_e", "iv_ochinko_f", 1.8f, 30f),
    };

    private struct Limp { public Vector3 At, Speed, PivotWas, WorldWas, WorldSpeed, Shove; public bool On; }

    private sealed class LooseRun {
        public Body Body = null!;
        public int Mask;
        public double Seen;
        public readonly Limp[] Parts = new Limp[LooseSpecs.Length];
    }

    private const float LimpGravity = 9.8f;
    private const float LimpHeldDamp = 22f;   // (at none of its strength: this much thicker - moving barely swings it)

    /// <summary>One limp part, a frame on: a weight on a rod from what it hangs on - only gravity (and its lean) pull it.
    /// Its strength: how much moving about swings it - at full, it flails; less, the air holds it thicker, it's carried
    /// along with what it hangs on and only sinks down. Where its end is now (world).</summary>
    private static Vector3 LimpStep(ref Limp part, in LooseSpec spec, Vector3 pivot, Vector3 posedEnd, float length, Vector3 forward, float strength, float dt) {
        if(!part.On || Vector3.Distance(part.At, pivot) > length * 2.5f + 0.3f || Vector3.Distance(part.PivotWas, pivot) > 1f ||
           !float.IsFinite(part.At.X) || !float.IsFinite(part.Speed.X)) {
            part = new Limp { At = posedEnd, PivotWas = pivot, On = true };
            return posedEnd;
        }
        var pivotSpeed = (pivot - part.PivotWas) / dt;
        part.PivotWas = pivot;
        // (past full: the air thinner still - it swings longer and freer)
        var damp = (spec.Damp + LimpHeldDamp * (1f - MathF.Min(strength, 1f))) / MathF.Max(strength, 1f);
        var gravity = new Vector3(0, -LimpGravity, 0);
        var slumped = Vector3.Zero;
        if(spec.Slump > 0f) {
            // (where it slumps to: the animation's way, tipped forward most of its reach)
            var side = Vector3.Cross(Vector3.UnitY, forward);
            var up = posedEnd - pivot;
            if(side.LengthSquared() > 1e-6f && up.LengthSquared() > 1e-8f)
                slumped = pivot + Vector3.Transform(up, Quaternion.CreateFromAxisAngle(Vector3.Normalize(side), spec.Most * 0.8f * MathF.PI / 180));
            else slumped = posedEnd;
        }
        const int steps = 3;
        var h = dt / steps;
        for(var n = 0; n < steps; n++) {
            var pull = (spec.Slump > 0f ? (slumped - part.At) * spec.Slump : gravity) - (part.Speed - pivotSpeed) * damp;
            part.Speed += pull * h;
            var was = part.At;
            part.At += part.Speed * h;
            var arm = part.At - pivot;
            var far = arm.Length();
            if(far > 1e-4f) part.At = pivot + arm / far * length;
            part.Speed = (part.At - was) / h;
        }
        return part.At;
    }

    /// <summary>A short part (the penis), a frame on - worked out on the body itself, not in the world: walking or
    /// running along doesn't drag it behind (a rod that short would only be flung round and round); only the body's
    /// jolts - speeding up, stopping, the bounce of each step - and gravity swing it, and a spring draws it back toward
    /// how the animation has it (the weaker it's set, the stronger). Where its end is now (world).</summary>
    private static Vector3 LimpStepShort(ref Limp part, Vector3 pivotWorld, Vector3 posedWorld, float length, Vector3 rootAt, Quaternion rootTurn, float strength, float dt, bool held = false) {
        var toBody = Quaternion.Inverse(rootTurn);
        var pivot = Vector3.Transform(pivotWorld - rootAt, toBody);
        var posed = Vector3.Transform(posedWorld - rootAt, toBody);
        if(!part.On || Vector3.Distance(part.PivotWas, pivot) > 0.25f || Vector3.Distance(part.WorldWas, pivotWorld) > 1f ||
           !float.IsFinite(part.At.X) || !float.IsFinite(part.Speed.X) || !float.IsFinite(part.Shove.X)) {
            part = new Limp { At = posed, PivotWas = pivot, WorldWas = pivotWorld, On = true };
            return posedWorld;
        }
        // (the jolt: how much the spot it hangs on sped up or slowed this frame - smoothed, and never more than a hard stop)
        var worldSpeed = (pivotWorld - part.WorldWas) / dt;
        var jolt = (worldSpeed - part.WorldSpeed) / dt;
        part.WorldWas = pivotWorld;
        part.WorldSpeed = worldSpeed;
        part.Shove = Vector3.Lerp(part.Shove, jolt, 1f - MathF.Exp(-dt * 15f));
        var shove = part.Shove.Length() > 25f ? part.Shove * (25f / part.Shove.Length()) : part.Shove;
        // (and how the spot moved on the body itself - the part above it swinging)
        var pivotMoved = pivot - part.PivotWas;
        part.PivotWas = pivot;
        part.At += pivotMoved;
        if(held) {
            // (held: kept where it hung - nothing swings it)
            part.Speed = Vector3.Zero;
            part.Shove = Vector3.Zero;
            var heldArm = part.At - pivot;
            if(heldArm.LengthSquared() > 1e-10f) part.At = pivot + Vector3.Normalize(heldArm) * length;
            return rootAt + Vector3.Transform(part.At, rootTurn);
        }
        var gravity = Vector3.Transform(new Vector3(0, -LimpGravity, 0), toBody);
        var push = gravity - Vector3.Transform(shove, toBody) * 0.6f * MathF.Max(strength, 1f);
        // (past full: the spring weaker still - floppier)
        var stiff = strength <= 1f ? 30f + (1f - strength) * 300f : 30f / (strength * strength);
        var damp = 2f * MathF.Sqrt(stiff) * 0.6f;
        const int steps = 4;
        var h = dt / steps;
        for(var n = 0; n < steps; n++) {
            var pull = push + (posed - part.At) * stiff - part.Speed * damp;
            part.Speed += pull * h;
            var was = part.At;
            part.At += part.Speed * h;
            var arm = part.At - pivot;
            var far = arm.Length();
            if(far > 1e-5f) part.At = pivot + arm / far * length;
            part.Speed = (part.At - was) / h;
            var fast = part.Speed.Length();
            if(fast > 3f) part.Speed *= 3f / fast;
        }
        return rootAt + Vector3.Transform(part.At, rootTurn);
    }

    private static readonly int PenisZone = Array.FindIndex(ZoneDef.All, z => z.Kind == ZoneKind.Penis);

    private readonly Dictionary<nint, LooseRun> looseRuns = new();
    private readonly Dictionary<int, hkQsTransformf> looseStarts = new();
    private readonly HashSet<int> looseTouched = new();
    private readonly HashSet<int> looseTree = new();
    internal Window dangleWindow = null!;

    private string DangleState() {
        if((config.DangleParts & LooseAll) == 0 || !config.Enabled) return string.Empty;
        var s = DangleStrengths(config);
        return FormattableString.Invariant($",\"dg\":{config.DangleParts & LooseAll},\"dgs\":[{s[0]:0.##},{s[1]:0.##},{s[2]:0.##},{s[3]:0.##},{s[4]:0.##},{s[5]:0.##}]");
    }

    /// <summary>How limp each part is (0 to 1), in the parts' order: arms, legs, head, torso, hips, penis.</summary>
    private static float[] DangleStrengths(Settings config) {
        if(config.DangleStrength is not { Length: LooseParts }) {
            var all = new[] { 0.5f, 0.6f, 1f, 1f, 1f, 0.7f };
            if(config.DangleStrength != null) for(var i = 0; i < Math.Min(config.DangleStrength.Length, LooseParts); i++) all[i] = config.DangleStrength[i];
            config.DangleStrength = all;
        }
        return config.DangleStrength;
    }

    private static void ReceiveDangle(RemotePlayer remote, JsonElement d) {
        remote.Dangle = d.TryGetProperty("dg", out var parts) && parts.ValueKind == JsonValueKind.Number && parts.TryGetInt32(out var mask) ? mask & LooseAll : 0;
        var strength = new[] { 1f, 1f, 1f, 1f, 1f, 1f };
        if(d.TryGetProperty("dgs", out var list) && list.ValueKind == JsonValueKind.Array) {
            var i = 0;
            foreach(var v in list.EnumerateArray()) {
                if(i >= LooseParts) break;
                if(v.ValueKind == JsonValueKind.Number && v.TryGetSingle(out var f) && float.IsFinite(f)) strength[i] = Math.Clamp(f, 0f, 2f);
                i++;
            }
        }
        remote.DangleStrength = strength;
    }

    private readonly Dictionary<nint, LooseRun> looseRunsPenis = new();

    /// <summary>The bone update: your loose parts, and your pairs'. The penis first of all (before grabs): a hand that
    /// takes it takes it where it hangs - the rest after the hands, the leash, the carry.</summary>
    private void ApplyDangle(bool penis) {
        var runs = penis ? looseRunsPenis : looseRuns;
        if(!config.Enabled) { runs.Clear(); return; }
        var now = clock.Elapsed.TotalSeconds;
        var only = penis ? LoosePenis : LooseAll & ~LoosePenis;
        if(SelfActor() is { } self) DangleOne(self.Address, Client.IsPvP ? 0 : config.DangleParts & only, DangleStrengths(config), now, runs);
        foreach(var remote in remotes.Values)
            if(remote.Owner != 0 && (remote.Dangle & only) != 0 && ObjectAlive(remote.Owner)) DangleOne(remote.Owner, remote.Dangle & only, remote.DangleStrength, now, runs);
        if(runs.Count > 0) {
            List<nint>? gone = null;
            foreach(var (who, run) in runs) if(now - run.Seen > 2.0) (gone ??= new()).Add(who);
            if(gone != null) foreach(var who in gone) runs.Remove(who);
        }
    }

    private unsafe void DangleOne(nint actor, int mask, float[] strengths, double now, Dictionary<nint, LooseRun> looseRuns) {
        // (no penis on a Lalafell; and not while it's a DPS giver's - the DPS has it then)
        if(DrawnLalafell(actor) || SelfLalafell) mask &= ~LoosePenis;
        else if((mask & LoosePenis) != 0) {
            foreach(var d in dpsNow) if(d.From == actor) { mask &= ~LoosePenis; break; }
            // (a hand stroking it - a pair's on their own, say, a DPS not known here: it's the stroke's then too)
            if(PenisZone >= 0 && AnyHandOn(actor, PenisZone) is { Stroking: true }) mask &= ~LoosePenis;
            // (being lined up: the shaft as the animation has it)
            if(LineUpFor(actor)) mask &= ~LoosePenis;
        }
        // (a hand on it - yours or a pair's: it stays just as it hung, still, and the grab moves it from there; let go: it swings on)
        var penisHeld = (mask & LoosePenis) != 0 && PenisZone >= 0 && AnyHandOn(actor, PenisZone) != null;
        if(mask == 0) { looseRuns.Remove(actor); return; }
        // (carried, or carrying: the carry's own swinging has them)
        if(carryPosed.Contains(actor) || carryCarriers.Contains(actor)) { looseRuns.Remove(actor); return; }
        var pose = Pose(actor, out _);
        if(pose == null || pose->ModelInSync == 0 || pose->Skeleton == null) return;
        if(!Root(actor, out var rootAt, out var rootTurn, out var rootScale)) return;
        // (far from the camera: as the animation has them, like a carried one's)
        if(CameraPosition(out var camera) && Vector3.Distance(camera, rootAt) >= CarryLooseWithin) { looseRuns.Remove(actor); return; }
        var count = Math.Min(pose->Skeleton->Bones.Length, pose->ModelPose.Length);
        if(count <= 0 || count > 4096) return;
        if(!looseRuns.TryGetValue(actor, out var run)) {
            if(looseRuns.Count > 32) looseRuns.Clear();
            looseRuns[actor] = run = new LooseRun { Body = new Body { Actor = actor } };
        }
        // (other parts, or a moment away: everything hangs still to begin with)
        if(run.Mask != mask || now - run.Seen > 0.5) { run.Mask = mask; Array.Clear(run.Parts); }
        run.Seen = now;
        var body = run.Body;
        var dt = Math.Clamp(lastDt, 0.001f, 0.05f);
        var forward = Vector3.Transform(Vector3.UnitZ, rootTurn);

        // every bone that may move, as the game has it this frame (or put back, if it didn't pose it again since)
        looseTree.Clear();
        foreach(var l in LooseSpecs) {
            if((mask & l.Part) == 0) continue;
            var b = BoneIndex(body, pose, l.Bone);
            if(b < 0 || b >= count) continue;
            foreach(var i in Subtree(body, pose, b)) if(i < count) looseTree.Add(i);
        }
        if(looseTree.Count == 0) return;
        looseStarts.Clear();
        foreach(var i in looseTree) {
            var bone = BoneAt(pose, i, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) return;
            var start = StartOf(body, i, *bone);
            looseStarts[i] = start;
            *bone = start;
        }

        looseTouched.Clear();
        for(var k = 0; k < LooseSpecs.Length; k++) {
            var l = LooseSpecs[k];
            if((mask & l.Part) == 0) continue;
            int b = BoneIndex(body, pose, l.Bone), t = BoneIndex(body, pose, l.Tip);
            var t2 = l.Tip2.Length > 0 ? BoneIndex(body, pose, l.Tip2) : -1;
            if(b < 0 || t < 0 || b >= count || t >= count || t2 >= count) continue;
            var pivotBone = BoneAt(pose, b, hkaPose.PropagateOrNot.DontPropagate);
            var tipBone = BoneAt(pose, t, hkaPose.PropagateOrNot.DontPropagate);
            if(pivotBone == null || tipBone == null) continue;
            var pivot = ToVector(pivotBone->Translation);
            var tip = ToVector(tipBone->Translation);
            if(t2 >= 0 && BoneAt(pose, t2, hkaPose.PropagateOrNot.DontPropagate) is var tip2Bone && tip2Bone != null) tip = (tip + ToVector(tip2Bone->Translation)) * 0.5f;
            var posed = tip - pivot;
            var pivotWorld = rootAt + Vector3.Transform(pivot * rootScale, rootTurn);
            var goalWorld = rootAt + Vector3.Transform(tip * rootScale, rootTurn);
            var length = Vector3.Distance(pivotWorld, goalWorld);
            if(!(length > 0.004f) || !float.IsFinite(length)) continue;
            var slot = System.Numerics.BitOperations.TrailingZeroCount(l.Part);
            var strength = slot < strengths.Length ? Math.Clamp(strengths[slot], 0f, 2f) : 1f;
            var hangs = l.Part == LoosePenis
                ? LimpStepShort(ref run.Parts[k], pivotWorld, goalWorld, length, rootAt, rootTurn, strength, dt, penisHeld)
                : LimpStep(ref run.Parts[k], l, pivotWorld, goalWorld, length, forward, strength, dt);
            var swung = Vector3.Transform(hangs - pivotWorld, Quaternion.Inverse(rootTurn));
            if(swung.LengthSquared() < 1e-8f || posed.LengthSquared() < 1e-8f) continue;
            var angle = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(posed), Vector3.Normalize(swung)), -1f, 1f));
            if(!(angle > 0.002f) || !float.IsFinite(angle)) continue;
            var most = MathF.Min(l.Most * (1f + MathF.Max(strength - 1f, 0f) * 0.5f), 180f) * MathF.PI / 180;
            var swing = Quaternion.Slerp(Quaternion.Identity, FromTo(posed, swung), MathF.Min(1f, most / angle));
            if(angle > most) {
                // (as far as the joint goes: the weight stopped there, what it had going that way gone)
                ref var part = ref run.Parts[k];
                var held = pivotWorld + Vector3.Transform(Vector3.Transform(Vector3.Normalize(posed), swing), rootTurn) * length;
                if(l.Part == LoosePenis) {
                    // (worked out on the body: there too - stopped against its reach, not bouncing off it)
                    var heldHere = Vector3.Transform(held - rootAt, Quaternion.Inverse(rootTurn));
                    part.Speed = (heldHere - part.At) / dt * 0.2f + part.Speed * 0.3f;
                    part.At = heldHere;
                } else {
                    part.Speed = (held - part.At) / dt * 0.2f + part.Speed * 0.5f;
                    part.At = held;
                }
            }
            if(!float.IsFinite(swing.W) || !float.IsFinite(swing.X)) continue;
            RotateSubtree(body, pose, b, pivot, Quaternion.Normalize(swing), looseTouched);
        }

        foreach(var i in looseTree) {
            var bone = BoneAt(pose, i, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) continue;
            body.Last[i] = new Written { Valid = true, Base = looseStarts[i], Result = *bone };
        }
        // (the face's, the hair's, a hat's skeleton: along with the bone each hangs on)
        if(looseTouched.Count > 0) MoveHungSkeletons(actor, pose, looseStarts);
        // (a weapon on a limb that moved: along with it)
        if(looseTouched.Count > 0) WeaponsFollow(actor, pose, looseStarts, rootAt, rootTurn, rootScale);
    }

    /// <summary>The loose parts, each ticked or not with how limp - in their window, and in the DPS one. Changed: true.</summary>
    internal bool DrawDangleParts(float column = 90f) {
        var changed = false;
        changed |= Part("Arms", LooseArms);
        changed |= Part("Legs", LooseLegs);
        changed |= Part("Torso", LooseTorso);
        changed |= Part("Hips", LooseHips);
        if(!SelfLalafell) changed |= Part("Penis", LoosePenis);
        return changed;

        bool Part(string label, int bit) {
            var scale = UiScale;
            var on = (config.DangleParts & bit) != 0;
            var slot = System.Numerics.BitOperations.TrailingZeroCount(bit);
            var strengths = DangleStrengths(config);
            var percent = strengths[slot] * 100f;
            var result = false;
            if(ImGui.Checkbox(label + "##dangle", ref on)) {
                config.DangleParts = on ? config.DangleParts | bit : config.DangleParts & ~bit;
                result = true;
            }
            ImGui.SameLine(column * scale);
            ImGui.SetNextItemWidth(160 * scale);
            if(ImGui.SliderFloat("##dangles" + label, ref percent, 0f, 200f, "%.0f%%")) {
                strengths[slot] = Math.Clamp(percent / 100f, 0f, 2f);
                result = true;
            }
            return result;
        }
    }

    private sealed class DangleWindow : ZoomWindow {

        public DangleWindow(Plugin plugin) : base(plugin, "Loose Limbs###GrabbySlappyDangle", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse) {
        }

        protected override void DrawBody() {
            if(plugin.DrawDangleParts()) plugin.Save();
        }
    }
}
