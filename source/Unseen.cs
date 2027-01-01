using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;

namespace GrabbySlappy;

// Who's too far from the camera, or off the screen, to be worth posing. Used by name alone (Globals.cs).
internal static class Unseen {
    // (the screen, as the UI last had it)
    internal static Vector2 viewAt { get; private set; }
    internal static Vector2 viewSize { get; private set; }

    /// <summary>(UI, once a frame) Where the screen is and how big: for what the bone update leaves out when it's off it.</summary>
    internal static void Screen(Vector2 at, Vector2 size) => (viewAt, viewSize) = (at, size);

    /// <summary>Further than 16 m from the camera: faces, the mouth, the holes and the shaft aren't posed (too small to see).
    /// Never you, nor anyone within 5 m of you.</summary>
    internal const float PosedWithin = 16f;
    private const float PosedRoundYou = 5f;
    internal static bool FarFromCamera(nint actor) => FarFromCamera(actor, PosedWithin);
    /// <summary>Who sits or rides is posed as far as what they sit on is drawn: from further they'd stand in it.</summary>
    internal const float SatWithin = 60f;

    /// <summary>The same, this far from the camera (never you, nor anyone within 5 m of you).</summary>
    internal static bool FarFromCamera(nint actor, float within) => FarAway(actor, within) || OffScreen(actor);

    /// <summary>Only by how far from the camera - on the screen or not (what's heard, a rope whose ends are both off it).</summary>
    internal static bool FarAway(nint actor, float within) => LookAt(actor).Away > within;

    // (everybody looked at once a frame, whoever asks and how far they ask for: two dozen things do, of each of a crowd)
    private record struct Look(float Away, bool? Off);
    private static readonly Dictionary<nint, Look> looks = new();
    private static int looksFrame = -1;
    private const float OffScreenNeverWithin = 2f;   // (m from you: posed whether they're on the screen or not)

    private static ref Look LookAt(nint actor) {
        if(looksFrame != renderFrame) { looksFrame = renderFrame; looks.Clear(); }
        ref var look = ref CollectionsMarshal.GetValueRefOrAddDefault(looks, actor, out var known);
        if(!known) look = new(Distance(actor), null);
        return ref look;
    }

    // (from the camera. You, and whoever's right by you, are never far; nor is who nobody can tell of)
    private static float Distance(nint actor) {
        if(!Root(actor, out var at, out _, out _)) return -1;
        if(SelfActor() is { } self) {
            if(self.Address == actor) return -1;
            if(Root(self.Address, out var mine, out _, out _) && Vector3.Distance(mine, at) <= PosedRoundYou) return -1;
        }
        return CameraPosition(out var camera) ? Vector3.Distance(camera, at) : -1;
    }

    /// <summary>Not on the screen at all this frame - behind the camera, off to a side by more than their own size, or behind a wall:
    /// nothing of them to pose for. Never you, nor anyone right by you, nor in GPose (the camera's anywhere).</summary>
    internal static bool OffScreen(nint actor) {
        if(actor == 0 || Client.IsGPosing || viewSize.X < 1 || viewSize.Y < 1) return false;
        ref var look = ref LookAt(actor);
        if(look.Off is not { } off) look.Off = off = IsOff(actor) || behind(actor);
        return off;
    }

    /// <summary>Whoever's behind a wall, as far as the picture's told (HiddenLooks.cs). Nobody, till somebody says so.</summary>
    internal static void UseBehind(Func<nint, bool> told) => behind = told;
    private static Func<nint, bool> behind = _ => false;

    /// <summary>Not on the screen, whether there's something in front of them or not.</summary>
    internal static bool OutOfView(nint actor) => viewSize.X < 1 || viewSize.Y < 1 || IsOff(actor);

    private static bool IsOff(nint actor) {
        try {
            if(SelfActor() is not { } self || self.Address == actor || !Root(actor, out var at, out _, out var scale) || !CameraPosition(out var camera) ||
               Root(self.Address, out var mine, out _, out _) && Vector3.Distance(mine, at) <= OffScreenNeverWithin) return false;
            var size = MathF.Max(scale.Y, 0.3f);
            var middle = at + Vector3.UnitY * (0.9f * size);
            var around = 2.2f * size;
            if(Vector3.Distance(camera, middle) < around + 1f) return false;
            if(!GameGui.WorldToScreen(middle, out var screen, out _)) return true;   // (behind the camera)
            var sideways = SafeNormal(Vector3.Cross(SafeNormal(middle - camera, Vector3.UnitZ), Vector3.UnitY), Vector3.UnitX);
            if(!GameGui.WorldToScreen(middle + sideways * around, out var edge, out _) || !float.IsFinite(screen.X + screen.Y + edge.X + edge.Y)) return false;
            var wide = Vector2.Distance(screen, edge);
            return !(screen.X > viewAt.X - wide && screen.X < viewAt.X + viewSize.X + wide && screen.Y > viewAt.Y - wide && screen.Y < viewAt.Y + viewSize.Y + wide);
        } catch(Exception) { return false; }
    }

    /// <summary>Nothing of these two to pose for this frame: both far off or off the screen (never with you in it).</summary>
    internal static bool BothUnseen(nint a, nint b) => FarFromCamera(a) && FarFromCamera(b);

    /// <summary>Neither of these two on the screen, however far off. (Not asked whether they're behind a wall: who's carried can look over it)</summary>
    internal static bool BothOffScreen(nint a, nint b) => !Client.IsGPosing && viewSize.X >= 1 && viewSize.Y >= 1 && IsOff(a) && IsOff(b);
}
