using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Tracks prop placement, sliding, distance timeouts, and rest expiry for props set down in the world.</summary>
internal sealed class PlacedProps(Props props, Func<long> lifted, Func<long, bool> moving) {
    private const float RpPlacedWithin = 60, RpPlacedGrace = 15;     // (metres from whose it is, seconds: further, longer, and it's gone)
    internal const float RpPlacedFar = 2 * RpPlacedWithin;            // (...at once)
    internal const float RpSetUpFar = 12;
    private readonly Dictionary<long, float> left = new();   // (seconds away, only for those out of reach)
    private long rpPlacing;                     // (the one being put down: the next click's where)
    private float rpPlaceYaw;
    private long rpSliding;

    internal bool AnyPlaced { get { foreach(var item in props.All) if(item.P.Placed) return true; return false; } }
    internal bool IsPlacing => rpPlacing != 0;
    internal bool Placing(long id) => rpPlacing == id;
    internal void StartPlacing(long id) => (rpPlacing, rpPlaceYaw) = (id, 0);
    internal void TogglePlacing(long id) => StartPlacing(Placing(id) ? 0 : id);
    internal void StopPlacing(long? id = null) { if(id == null || rpPlacing == id) rpPlacing = 0; }
    internal void Forget(long id) { StopPlacing(id); left.Remove(id); }
    internal Prop? PuttingDown(PropScene scene) => scene.Props.GetValueOrDefault(rpPlacing);
    internal float TurnBy(float radians) => rpPlaceYaw += radians;

    internal bool Lifting => lifted() != 0;
    internal bool IsSliding => rpSliding != 0;
    internal bool Sliding(long id) => rpSliding == id;
    internal RpItem? Slid => props.Find(rpSliding, out var item) ? item : null;
    internal void StartSliding(RpItem item) => rpSliding = item.P.Id;
    internal void StopSliding() => rpSliding = 0;

    private int ghosted = -9;                                // (the last frame the ghost of what's slid was there)
    /// <summary>(Every frame, a game slid) its ghost's there for it.</summary>
    internal void Ghosted() => ghosted = renderFrame;
    /// <summary>A game that's being slid, and its ghost's there: it isn't drawn itself, or what's under the mouse would be itself.</summary>
    internal bool OnlyGhost(long id) => rpSliding == id && renderFrame - ghosted < 3;

    /// <summary>(The UI, every frame) yours that you've walked away from.</summary>
    internal void RpPlacedLeft(float dt) {
        if(SelfActor() is not { } me || !Root(me.Address, out var here, out _, out _)) return;
        using var lent = Spare.List(out List<RpItem> mine);
        foreach(var item in props.All) if(item.From.Length == 0 && item.P.Placed) mine.Add(item);
        foreach(var item in mine) {
            if(item.Test) continue;
            var id = item.P.Id;
            var (flew, thrown) = props.Flights.Status(id);
            if(thrown && RpLeftLying(item)) { props.Remove(id); continue; }
            var far = Vector3.Distance(here, item.P.PutAt);
            var within = flew ? PropRoom.FlewSeen : RpPlacedWithin;
            var was = left.GetValueOrDefault(id);
            var seconds = far > (was > 0 ? within - 2 : within) ? was + dt : 0;
            if(seconds > RpPlacedGrace || far > RpPlacedFar) props.Remove(id);
            else if(seconds > 0) left[id] = seconds;
            else if(was > 0) left.Remove(id);
        }
    }

    private const double RpLiesFor = 15;                    // (seconds)
    private const double RpInBoard = 10;                    // (seconds one stays in the board)
    /// <summary>One that was thrown and nobody's touched since, for so long: it goes. Drunk from, moved, knocked about - from the start again.</summary>
    private bool RpLeftLying(RpItem item) {
        var now = RpClock; var id = item.P.Id;
        var (lain, inBoard) = props.Flights.UpdateRest(id, item.Touched, item.P.Busy || lifted() == id || rpSliding == id || moving(id), now);
        // (in a board: not that long)
        return inBoard > 0 && lifted() != id ? now - inBoard > RpInBoard : now - lain > RpLiesFor;
    }
}
