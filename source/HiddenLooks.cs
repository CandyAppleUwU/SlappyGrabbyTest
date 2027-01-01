using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace GrabbySlappy;

/// <summary>What's to be looked at in the next picture: one of whoever may be hidden (HiddenPeople).</summary>
/// <param name="Saw">Told what was seen there, a few pictures later - maybe with another wish than the one that asked.</param>
internal sealed record SightWish(HiddenPeople.Look Look, Action<SurfaceSeen> Saw, Vector3 Near, long At, Matrix4x4? Through) : IOverlayFrame {
    IOverlayFrame IOverlayFrame.Seen(Matrix4x4 through, Vector3 eye) => this with { Through = through };
}

/// <summary>Has whoever's round you looked at in the picture, one at a time, for who's behind a wall.</summary>
internal sealed class HiddenLooks(Settings config, Overlay overlay, Pairs pairs) {
    private const int Few = 4;                     // (fewer than that on the screen: what they take isn't worth a look)
    private readonly HiddenPeople hidden = new();
    private readonly List<HiddenPeople.Person> people = new();
    private SurfaceSeen? seen;                     // (said as the picture's drawn, and not heard yet)
    private Action<SurfaceSeen>? saw;

    /// <summary>So many of them are left out now.</summary>
    internal int Count => hidden.Count;

    /// <summary>(The UI, as the frame starts)</summary>
    internal void Step() {
        UseBehind(Is);
        if(!config.Enabled || !config.SkipHidden || Client.IsGPosing || viewSize.X < 1 || viewSize.Y < 1 || !CameraPosition(out var eye)) { Stop(); return; }
        if(Interlocked.Exchange(ref seen, null) is { } said) hidden.Saw(said.Patch.Centre, Aftertouch.Render.DepthProbe.Side, (x, y) => said.Patch[x, y]);
        people.Clear();
        foreach(var remote in pairs.All) if(remote.Owner != 0 && Presence.Has(remote.Owner) && Root(remote.Owner, out var at, out _, out var scale) && !OutOfView(remote.Owner)) people.Add(new(remote.Owner, at, MathF.Max(scale.Y, .3f)));
        var now = Environment.TickCount64;
        if(people.Count < Few) { Stop(); return; }
        if(hidden.Step(people, eye, viewSize.X / viewSize.Y, now, OnScreen) is { } look) overlay.Show(OverlayLayer.Sight, new SightWish(look, saw ??= there => Volatile.Write(ref seen, there), look.At, now, OverlayView()));
    }

    private static Vector2? OnScreen(Vector3 world) => GameGui.WorldToScreen(world, out var at, out _) ? (at - viewAt) / viewSize : null;

    private void Stop() {
        if(overlay.Has(OverlayLayer.Sight)) overlay.Hide(OverlayLayer.Sight);
        hidden.Forget();
    }

    /// <summary>They're behind something. (Nobody the picture hasn't told of is)</summary>
    private bool Is(nint one) => config.SkipHidden && hidden.Count > 0 && Root(one, out var at, out _, out _) && CameraPosition(out var eye) && hidden.Is(one, at, eye);
}
