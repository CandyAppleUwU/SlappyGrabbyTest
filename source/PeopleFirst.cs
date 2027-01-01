using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;

namespace GrabbySlappy;

/// <summary>Somebody under the mouse where something of ours is too, that's big enough to be all round them: they come first, the click is for them.</summary>
/// <param name="holds">The left button's down, in the game's window.</param>
internal sealed class PeopleFirst(Func<bool> holds) {
    private const float Slack = 1.3f, Furthest = 50, Round = 1.7f;   // (body thicknesses; metres, how far off somebody can be, how far from their hips all of them is)
    private nint pressed;
    private Vector2 pressedAt;
    private bool down;
    private int frame;

    /// <summary>Who that is. 0: nobody.</summary>
    /// <param name="way">Where the mouse points from the camera.</param>
    /// <param name="before">Only those nearer to the camera than this.</param>
    internal static nint Under(Vector2 mouse, Vector3 camera, Vector3 way, nint you, float before) {
        before = MathF.Min(before, Furthest);
        // (the game has found them there itself: by their name plate too)
        if(Targets.MouseOverTarget is ICharacter { Address: var over } && over != you && ObjectAlive(over) && Vector3.Distance(Hips(over), camera) < before) return over;
        // (it looks where they stand, though: on a float, a lap, a ride they're drawn elsewhere)
        nint best = 0; var near = before;
        foreach(var one in Objects) {
            if(one is not ICharacter || one.Address == you || !one.IsTargetable) continue;
            var at = Hips(one.Address); var along = Vector3.Dot(at - camera, way);
            if(along < .3f || along >= near || !Root(one.Address, out _, out _, out var scale) || Vector3.Distance(camera + way * along, at) > Round * MathF.Max(scale.Y, .3f)) continue;
            if(LeashPoints.BodyUnderMouse(one.Address, mouse) < Slack && !PropHandles.RpBehindWall(camera, at)) (best, near) = (one.Address, along);
        }
        return best;
    }

    /// <summary>(Every frame the mouse is on them) clicked, and the game didn't find them there: your target all the same.</summary>
    internal void Clicks(nint who, Vector2 mouse, int now) {
        var held = holds();
        if(now - frame > 1) (down, pressed) = (held, 0);       // (come over them with the button down already: that press was for something else)
        frame = now;
        if(held && !down) (pressed, pressedAt) = (who, mouse);
        else if(!held && down && pressed == who && Vector2.Distance(mouse, pressedAt) < 6 * UiScale && Targets.MouseOverTarget?.Address != who) Takes(who);
        if(!held) pressed = 0;
        down = held;
    }

    private static void Takes(nint who) {
        foreach(var one in Objects) if(one.Address == who) { if(Client.IsGPosing) Targets.GPoseTarget = one; else if(Targets.Target?.Address != who) Targets.Target = one; return; }
    }

    private static unsafe Vector3 Hips(nint who) {
        if(!Root(who, out var at, out var turn, out var scale)) return new(float.MaxValue);
        var pose = Pose(who, out _);
        return pose != null && Read(pose, BoneIndex(HandBody(who), pose, "j_kosi"), out var hips, out _) ? at + Vector3.Transform(hips * scale, turn) : at + Vector3.UnitY * scale.Y;
    }
}
