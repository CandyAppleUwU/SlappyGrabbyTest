using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.Havok.Animation.Rig;

namespace GrabbySlappy;

// A sign's or a toy's elbow taken hold of: a band round it lit up as the hand is (HandleGhost.cs), dragged round the line from
// the shoulder to the hand - the hand stays. Kept as an angle on top of where the elbow goes by itself, so it still follows the
// hand moved after. Pairs are told the angle; an older plugin, about where that has the elbow.
public sealed partial class Plugin {
    /// <summary>An arm as posed (model space), and its elbow's way off the line from the shoulder to the wrist (the chest's frame).</summary>
    private readonly record struct ArmJoints(Vector3 Shoulder, Vector3 Elbow, Vector3 Wrist, Vector3 Way, int Frame);

    private (nint Who, int Side, string Of)? elbowDrag;   // (the one in hand: whose, which, the sign's or the toy's)
    private Vector2 elbowGrabbed;                         // (the mouse off the elbow as it was taken)
    private readonly ElbowPulls elbowPulls = new();

    /// <summary>An elbow being dragged: where it's asked to be, by itself. The one that's drawn comes after it, bit by bit - gone by that one, what
    /// was still to go was asked for again every frame, and it went far past, over to the other side and back.</summary>
    private sealed class ElbowPulls {
        internal Vector3 Way, Line; internal float From, Round; internal int Facing;   // (off the arm's line, that line - as posed, the model's; the angle it was taken at, how far round since; its half: 1 the camera's)
    }
    private static void ElbowTake(ElbowPulls p, in ArmJoints arm, float angle) {
        p.Line = SafeNormal(arm.Wrist - arm.Shoulder, Vector3.UnitZ);
        var off = arm.Elbow - arm.Shoulder;
        (p.Way, p.From, p.Round, p.Facing) = (SafeNormal(off - p.Line * Vector3.Dot(off, p.Line), Vector3.Zero), angle, 0, 0);
    }
    /// <summary>The mouse has moved: the angle it's to have now. sign: which way round counts up, on that side. (eye: the camera, the model's axes)</summary>
    private static float ElbowPulled(ElbowPulls p, in ArmJoints arm, float sign, Vector2 goal, Func<Vector3, Vector2?> toScreen, Vector3? eye) {
        var line = SafeNormal(arm.Wrist - arm.Shoulder, Vector3.UnitZ);
        var off = arm.Elbow - arm.Shoulder;
        var middle = arm.Shoulder + line * Vector3.Dot(off, line);
        var wide = Vector3.Distance(arm.Elbow, middle);
        // (nearly straight: no way of its own to go by)
        if(wide < 1e-3f) return SwingWrap(p.From + p.Round * sign);
        // (the arm's gone on meanwhile: as far round it as it was)
        var way = p.Way == Vector3.Zero ? arm.Elbow - middle : Vector3.Transform(p.Way, FromTo(p.Line, line));
        way = SafeNormal(way - line * Vector3.Dot(way, line), (arm.Elbow - middle) / wide);
        var sees = eye is { } from ? SafeNormal(from - middle, Vector3.Zero) : Vector3.Zero;
        var facing = Vector3.Dot(way, sees);
        if(MathF.Abs(facing) > .22f) p.Facing = MathF.Sign(facing);
        var by = ElbowToward(arm.Shoulder, middle + way * wide, arm.Wrist, goal, toScreen, sees * p.Facing);
        // (nowhere near the mouse where it's come to rest, and there's a much nearer spot further round: on to that, the short way, not in one go)
        float Off(float a) => toScreen(middle + Vector3.Transform(way, Quaternion.CreateFromAxisAngle(line, a)) * wide) is { } at ? Vector2.Distance(at, goal) : 1e6f;
        float here = Off(by), best = here, to = by;
        for(var k = 1; k < 24; k++) { var a = SwingWrap(k * MathF.Tau / 24); if(Off(a) is var off_ && off_ < best) (best, to) = (off_, a); }
        if(here - best > 32) { by = Math.Clamp(to, -.20f, .20f); p.Facing = 0; }
        way = Vector3.Transform(way, Quaternion.CreateFromAxisAngle(line, by));
        (p.Way, p.Line, p.Round) = (way, line, p.Round + by);
        return SwingWrap(p.From + p.Round * sign);
    }

    private static float SwingWrap(float a) => float.IsFinite(a) ? a - MathF.Tau * MathF.Round(a / MathF.Tau) : 0;
    /// <summary>One angle on its way to another, the short way round.</summary>
    internal static float SwingBetween(float a, float b, float t) => SwingWrap(a + SwingWrap(b - a) * t);

    /// <summary>The elbow's way swung round the arm's line (the same angle: outward on either side).</summary>
    private static Vector3 ElbowSwung(Vector3 pole, Vector3 reach, float swing, float outward) =>
        swing == 0 ? pole : Vector3.Transform(pole, Quaternion.CreateFromAxisAngle(SafeNormal(reach, Vector3.UnitZ), swing * outward));

    private unsafe ArmJoints ArmJointsOf(hkaPose* pose, int upper, int fore, int hand, Quaternion heading) {
        if(!Read(pose, upper, out var a, out _) || !Read(pose, fore, out var b, out _) || !Read(pose, hand, out var c, out _)) return default;
        var dir = SafeNormal(c - a, Vector3.UnitZ);
        var off = b - a;
        return new ArmJoints(a, b, c, Vector3.Transform(SafeNormal(off - dir * Vector3.Dot(off, dir), -Vector3.UnitY), Quaternion.Inverse(heading)), renderFrame);
    }

    /// <summary>What an older plugin's told: a pull strong enough to have the elbow about there (it only knows pulls) - in steps,
    /// not another word of it for every sway of the arm.</summary>
    private static Vector3 ElbowPull(Vector3 way) {
        var steps = new Vector3(MathF.Round(way.X * 8), MathF.Round(way.Y * 8), MathF.Round(way.Z * 8));
        return SafeNormal(steps, -Vector3.UnitY) * 2.9f;
    }

    /// <summary>How far round the elbow has to go to be nearest a spot on the screen: looked for near where it is, so it never
    /// jumps to the far side. (Radians, round the line from the shoulder to the wrist.)</summary>
    /// <param name="half">Seen from the side, there are two of it for every spot, one behind the other: the half it's on, unless the other's clearly nearer.</param>
    private static float ElbowToward(Vector3 shoulder, Vector3 elbow, Vector3 wrist, Vector2 goal, Func<Vector3, Vector2?> toScreen, Vector3 half = default) {
        var dir = SafeNormal(wrist - shoulder, Vector3.UnitZ);
        var middle = shoulder + dir * Vector3.Dot(elbow - shoulder, dir);
        var off = elbow - middle;
        if(off.LengthSquared() < 1e-6f) return 0;
        var across = Vector3.Cross(dir, off);
        var wide = off.Length();
        float Miss(float a) {
            var to = off * MathF.Cos(a) + across * MathF.Sin(a);
            if(toScreen(middle + to) is not { } at) return float.MaxValue;
            var wrong = 12 * MathF.Max(0, -Vector3.Dot(to, half) / wide);
            return Vector2.DistanceSquared(at, goal) + wrong * wrong;
        }
        const float step = 6 * MathF.PI / 180;
        float best = 0, least = Miss(0);
        for(var way = -1; way <= 1; way += 2) {
            // (downhill from here, one way and the other)
            var from = Miss(0);
            for(var k = 1; k <= 7; k++) {
                var miss = Miss(way * k * step);
                if(miss >= from) break;
                from = miss;
                if(miss < least) { least = miss; best = way * k * step; }
            }
        }
        for(var fine = step / 2; fine > .002f; fine /= 2)
            for(var way = -1; way <= 1; way += 2) {
                var miss = Miss(best + way * fine);
                if(miss >= least) continue;
                least = miss;
                best += way * fine;
                break;
            }
        return best;
    }

    /// <summary>How far the mouse is off an elbow (pixels; 0 or less: on it) - the band round it if that can be lit, else its circle.</summary>
    private bool MouseOffElbow(nint who, int side, Vector3 shoulder, Vector3 elbow, Vector3 wrist, Vector2 mouse, float radius, Func<Vector3, Vector2?> toScreen, out Vector2 screen, out float off, out bool lit, PosePart part = PosePart.Elbow) {
        screen = default;
        off = float.MaxValue;
        lit = false;
        if(toScreen(elbow) is not { } at) return false;
        screen = at;
        off = Vector2.Distance(mouse, at) - radius;
        if(!HandleReady(who, side, part) || !ScreenWays(elbow, out var ways, out _) ||
           toScreen(Vector3.Lerp(elbow, shoulder, ElbowBand)) is not { } above || toScreen(Vector3.Lerp(elbow, wrist, ElbowBand)) is not { } below) return true;
        lit = true;
        off = MathF.Min(DistanceToSegment(mouse, at, above), DistanceToSegment(mouse, at, below)) - ways.Length() * .17f * Vector3.Distance(shoulder, elbow);
        return true;
    }

    /// <summary>An elbow's handle: lit under the mouse, dragged round - a double click: back to by itself. True: changed, the
    /// new angle out. A hand under the mouse has it first. <paramref name="shown"/>: the angle it's got to, as drawn.</summary>
    private bool ElbowHandle(string of, nint who, int side, in ArmJoints arm, float swing, float shown, bool mirrors, out float now, PosePart part = PosePart.Elbow) {
        now = swing;
        var mine = elbowDrag == (who, side, of);
        if(renderFrame - arm.Frame > 3 || (signGizmoBusy || signGizmoDrag >= 0 || toyGizmoDrag >= 0 || elbowDrag != null) && !mine) return false;
        if(!Root(who, out var rootAt, out var rootTurn, out var rootScale)) return false;
        Vector3 World(Vector3 model) => rootAt + Vector3.Transform(model * rootScale, rootTurn);
        Vector2? Screen(Vector3 world) => GameGui.WorldToScreen(world, out var at) || PhoneHandleProjection(world, out at, out _, out _) ? at : null;
        Vector3 shoulderW = World(arm.Shoulder), elbowW = World(arm.Elbow), wristW = World(arm.Wrist);
        var io = ImGui.GetIO();
        var scale = UiScale;
        var radius = 17 * scale;
        if(!MouseOffElbow(who, side, shoulderW, elbowW, wristW, io.MousePos, radius, Screen, out var screen, out var off, out var lit, part)) return false;
        var circle = !lit || !HandleSeen(who, side, part);
        var over = off <= 0;
        if(!mine && off > 50 * scale) return false;
        if(lit) {
            LightHandle(who, side, part, off, over, mine);
            if(!mine && !over && !circle) return false;
        }
        ImGui.SetNextWindowPos((lit && (mine || over) ? io.MousePos : screen) - new Vector2(radius), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(radius * 2), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        bool held = false, hovered = false, changed = false;
        if(ImGui.Begin($"##elbow{of}{side}", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollWithMouse)) {
            ImGui.InvisibleButton("##handle", new Vector2(radius * 2));
            hovered = ImGui.IsItemHovered();
            if(ImGui.IsItemActivated()) { elbowDrag = (who, side, of); elbowGrabbed = io.MousePos - screen; mine = true; ElbowTake(elbowPulls, arm, shown); }
            held = ImGui.IsItemActive() && mine;
            if(hovered || held) {
                signGizmoBusy = true;
                if(part == PosePart.Knee) PluginTip.Show("Knee", "The foot stays.", ("Swing", "LMB + drag"), ("Back to automatic", "Double-click"), ("Mirror other leg", "Ctrl"));
                else if(mirrors) PluginTip.Show("Elbow", "The hand stays.", ("Swing", "LMB + drag"), ("Back to automatic", "Double-click"), ("Mirror other elbow", "Ctrl"));
                else PluginTip.Show("Elbow", "The hand stays.", ("Swing", "LMB + drag"), ("Back to automatic", "Double-click"));
            }
            if(hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) { changed = swing != 0 || part == PosePart.Knee; now = 0; }
            else if(held && io.MouseDelta != Vector2.Zero) {
                now = ElbowPulled(elbowPulls, arm, side == 0 ? 1 : -1, io.MousePos - elbowGrabbed, at => Screen(World(at)), CameraPosition(out var camera) ? Vector3.Transform(camera - rootAt, Quaternion.Inverse(rootTurn)) / rootScale : null);
                // (0 is "by itself": swung right back to it, a hair off)
                if(now == 0) now = 1e-3f;
                changed = now != swing;
            }
        }
        ImGui.End();
        ImGui.PopStyleVar();
        if(mine && !held) elbowDrag = null;
        if(circle) {
            var draw = ImGui.GetForegroundDrawList();
            draw.AddCircleFilled(screen, radius, held ? 0x7040B0FFu : hovered ? 0x50FFFFFFu : 0x30FFFFFFu);
            draw.AddCircle(screen, radius, held || hovered ? 0xFF40B0FFu : 0xE0FFFFFFu, 0, 2.5f * scale);
        }
        return changed;
    }

    // ---- the band: the piece of whatever's worn there, or of the skin, round the elbow

    private const float ElbowBand = .3f;   // (each way from the elbow, of the way to the shoulder / the wrist)

    private static bool ElbowBone(string bone, string side) => bone.EndsWith("_" + side, StringComparison.Ordinal) &&
        (bone.StartsWith("j_ude_", StringComparison.Ordinal) || bone.StartsWith("n_hhiji", StringComparison.Ordinal) || bone.StartsWith("iv_nitoukin", StringComparison.Ordinal));
    private static bool ElbowBone(string bone) => ElbowBone(bone, "l") || ElbowBone(bone, "r");

    private static GhostHandMesh? CollectGhostElbow(SkinCloud cloud, MdlReader.MeshData mesh, int side, Func<string, RaceDeformer.Affine>? reshape) {
        var s = SideName[side];
        if(!cloud.Rest.TryGetValue($"j_ude_a_{s}", out var shoulder) || !cloud.Rest.TryGetValue($"j_ude_b_{s}", out var elbow) || !cloud.Rest.TryGetValue($"j_te_{s}", out var wrist)) return null;
        Vector3 up = shoulder.At - elbow.At, down = wrist.At - elbow.At;
        float upper = up.Length(), fore = down.Length();
        if(upper < .02f || fore < .02f) return null;
        up /= upper;
        down /= fore;
        var band = ElbowBand * MathF.Min(upper, fore);
        // (off the arm as far as this - a cape, a loose hem hung on its bones - isn't round the elbow)
        var most = .6f * upper;
        return CollectGhostPart(cloud, mesh, bone => ElbowBone(bone, s), reshape, 1.5f, at => {
            var off = at - elbow.At;
            float a = Vector3.Dot(off, up), b = Vector3.Dot(off, down);
            var along = MathF.Max(a, b);
            return (off - (a > b ? up : down) * along).Length() > most ? float.NaN : (a > b ? -a : b) / band;
        }, band: true);
    }

    // ---- told

    /// <summary>Each hand's angle, if there's any (",\"key\":[left,right]").</summary>
    private static void SwingState(StringBuilder text, string key, float left, float right) {
        if(left == 0 && right == 0) return;
        text.Append(",\"").Append(key).Append("\":[").Append(left.ToString("0.###", CultureInfo.InvariantCulture)).Append(',').Append(right.ToString("0.###", CultureInfo.InvariantCulture)).Append(']');
    }

    private static (float Left, float Right) ReceiveSwing(JsonElement d, string key) {
        if(!d.TryGetProperty(key, out var a) || a.ValueKind != JsonValueKind.Array || a.GetArrayLength() != 2 || !a[0].NumSingle(out var left) || !a[1].NumSingle(out var right)) return default;
        return (SwingWrap(left), SwingWrap(right));
    }
}
