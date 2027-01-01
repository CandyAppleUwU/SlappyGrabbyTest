using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>A hand or a foot taken hold of with the mouse: lit itself, or a circle on it. Dragged, turned, pushed away with the wheel, put back with a double click.</summary>
internal sealed class LimbHandle(MouseOwner mouseOwner, HandleScreen handleScreen, HandleGhost handleGhost, Func<float> uiScale, Grabbing.ShowTip showTip) {
    /// <summary>A foot's other ends, for where the mouse is on it: its toes, the knee above it, how big they are.</summary>
    internal readonly record struct Foot(Vector3 Toe, Vector3 Knee, float Size);
    internal static readonly (string Label, string Key)[] Ways = [("Move", "LMB + drag"), ("Rotate", "RMB + drag"), ("Roll", "Shift + RMB"), ("Closer or further", "Wheel"), ("Reset", "Double-click")];
    internal readonly record struct Tip(string Title, string? Detail, (string Label, string Key)[] Actions);

    /// <summary>The handle of one of them there. True: it was moved, turned or put back.</summary>
    /// <param name="held">It's in hand.</param>
    internal bool Draw(MouseOwner.Handle handle, Vector3 world, PosePart part, in Tip tip, out MovedLimb.Done done, out bool held, Foot? foot = null) {
        (done, held) = (new(Vector3.Zero, Quaternion.Identity, false), false);
        if(!GameGui.WorldToScreen(world, out var screen)) return false;
        var (who, side) = (handle.Who, handle.Side);
        var mine = mouseOwner.Owns(handle);
        var io = ImGui.GetIO();
        var scale = uiScale();
        var radius = 22 * scale;
        var own = Off(who, side, world, screen, part, foot, io.MousePos, radius, out var off);
        var circle = !own || !handleGhost.HandleSeen(who, side, part);
        var over = off <= 3 * scale;
        if(!mine && (off > 50 * scale || mouseOwner.BlocksGrab)) return false;
        if(own) {
            handleGhost.LightHandle(who, side, part, off, over, mine);
            if(!mine && !over && !circle) return false;
        }
        ImGui.SetNextWindowPos((own && (mine || over) ? io.MousePos : screen) - new Vector2(radius), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(radius * 2), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        bool hovered = false, changed = false;
        if(ImGui.Begin($"##limb{(int)handle.Kind}{handle.Of}{(int)part}{side}", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollWithMouse)) {
            ImGui.InvisibleButton("##handle", new Vector2(radius * 2), ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
            hovered = ImGui.IsItemHovered();
            if(ImGui.IsItemActivated() && mouseOwner.TryTake(handle, right: !ImGui.IsMouseClicked(ImGuiMouseButton.Left))) mine = true;
            held = ImGui.IsItemActive() && mine;
            if(hovered || held) {
                mouseOwner.BlockGrab();
                showTip(tip.Title, tip.Detail!, tip.Actions);
            }
            if(hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) (done, changed) = (done with { Back = true }, true);
            else if(held && io.MouseDelta != Vector2.Zero) changed = Dragged(world, io, ref done);
            else if(hovered && io.MouseWheel != 0 && CameraPosition(out var camera) && (world - camera).LengthSquared() > 1e-6f)
                (done, changed) = (done with { Move = Vector3.Normalize(world - camera) * (io.MouseWheel * .02f) }, true);
        }
        ImGui.End();
        ImGui.PopStyleVar();
        if(circle) {
            var draw = ImGui.GetForegroundDrawList();
            draw.AddCircleFilled(screen, radius, held ? 0x70FFD840u : hovered ? 0x50FFFFFFu : 0x30FFFFFFu);
            draw.AddCircle(screen, radius, held || hovered ? 0xFF40D8FFu : 0xE0FFFFFFu, 0, 2.5f * scale);
        }
        return changed;
    }

    /// <summary>...of a hand or foot that's kept where it's been moved to. True: that's changed.</summary>
    internal bool Move(MouseOwner.Handle handle, MovedLimb limb, bool foot, in Tip tip, SignEditData edit, out SignEditData next) {
        next = edit;
        if(!Root(handle.Who, out var at, out var turn, out var size)) return false;
        Vector3 World(Vector3 model) => at + Vector3.Transform(model * size, turn);
        var changed = Draw(handle, World(limb.At), foot ? PosePart.Foot : PosePart.Hand, tip, out var done, out var held, foot ? new(World(limb.Past), World(limb.Joints.Elbow), size.Y) : null);
        if(changed) next = limb.Dragged(edit, done, turn, size);
        if(mouseOwner.Owns(handle) && !held) mouseOwner.End(handle);
        return changed;
    }

    private bool Dragged(Vector3 world, ImGuiIOPtr io, ref MovedLimb.Done done) {
        if(!mouseOwner.Right) {
            var moved = handleScreen.ScreenMove(world, io.MouseDelta, out var move);
            done = done with { Move = move };
            return moved;
        }
        if(!handleScreen.ScreenWays(world, out var right, out var down)) return false;
        const float degrees = MathF.PI / 180 * .45f;
        var across = Vector3.Normalize(right);
        done = done with { Turn = io.KeyShift ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(right, down)), io.MouseDelta.X * degrees)
            : Quaternion.CreateFromAxisAngle(Vector3.UnitY, io.MouseDelta.X * degrees) * Quaternion.CreateFromAxisAngle(across, io.MouseDelta.Y * degrees) };
        return true;
    }

    /// <summary>How far the mouse is off it (pixels; 0 or less: on it) - by its shape if it can be lit itself, else by its circle. True: it can be.</summary>
    private bool Off(nint who, int side, Vector3 world, Vector2 screen, PosePart part, Foot? foot, Vector2 mouse, float radius, out float off) {
        off = Vector2.Distance(mouse, screen) - radius;
        if(!handleGhost.HandleReady(who, side, part)) return false;
        if(foot is not { } f) return handleGhost.MouseOffHand(who, side, mouse, out off);
        // (a toe's length on from its joint, a hand's breadth up the shin: as the feet that stand somewhere, LegHandle.cs)
        if(!handleScreen.ScreenWays(world, out var ways, out _) || !GameGui.WorldToScreen(f.Toe + (f.Toe - world) * .45f, out var tip) ||
           !GameGui.WorldToScreen(Vector3.Lerp(world, f.Knee, GhostSkins.FootBand), out var shin)) return false;
        off = MathF.Min(DistanceToSegment(mouse, screen, tip), DistanceToSegment(mouse, screen, shin)) - ways.Length() * .055f * f.Size;
        return true;
    }
}
