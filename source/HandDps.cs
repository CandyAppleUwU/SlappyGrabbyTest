using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

// DPS into a hand (left hand / right hand spots): the hand's owner's game takes hold of the shaft with that hand - the
// arm reaching it, the fingers round it as any grip on a penis (Hands.cs) - and strokes it up and down on its own, as
// fast and as much of the shaft as the owner has set. Pairs see the hand as they see any hand of theirs; a stroke
// coming back down: the giver maybe moans, their face reacts.
public sealed partial class Plugin {
    // (each hand stroking: whose hands - yours, or in GPose anyone's - and which; whose shaft, the hold, how far into its stroke)
    private readonly Dictionary<(nint On, int Side), (nint From, HandHold Hold)> handDps = new();
    private readonly Dictionary<(nint On, int Side), double> handDpsPhase = new();

    /// <summary>The hands that hold for this one: yours; in GPose, another actor's kept set (GPose.cs).</summary>
    private HandHold?[]? HandSetOf(nint on, nint me) {
        if(on == me) return hands;
        if(!Client.IsGPosing) return null;
        if(!gposeHands.TryGetValue(on, out var set)) gposeHands[on] = set = new HandHold?[2];
        return set;
    }
    // (every hand on a shaft in a hand DPS - yours or a pair's: where along it last frame, and which way it went)
    private readonly Dictionary<(nint From, nint On, int Which), (float Grip, int Way, float Speed)> handStrokeSeen = new();
    // (every hand stroking a shaft now - the DPS here and pairs' strokes this game wasn't told of: moans and faces go by it)
    internal (nint From, nint On, int Which)[] handStrokesNow = Array.Empty<(nint, nint, int)>();

    /// <summary>Where along the shaft a stroke is (0 base .. 1 last joint): the top just under the tip, the bottom as
    /// far down as the amount set takes it.</summary>
    private HandStroke HandStrokeOf(int side) {
        if(config.HandStrokes is not { Length: 2 } || config.HandStrokes[0] == null || config.HandStrokes[1] == null)
            config.HandStrokes = new[] { config.HandStrokes is { Length: > 0 } a && a[0] != null ? a[0] : new HandStroke(), config.HandStrokes is { Length: > 1 } b && b[1] != null ? b[1] : new HandStroke() };
        return config.HandStrokes[side];
    }

    private static float HandStrokeGrip(double phase, float lowest, float amountSet) {
        const float top = 1.08f;   // (past the last joint: over the tip)
        var amount = Math.Clamp(amountSet, 0.1f, 1f);
        var bottom = MathF.Max(lowest, top - amount * 0.98f);
        return bottom + (top - bottom) * (0.5f - 0.5f * MathF.Cos((float)phase));
    }

    /// <summary>Every frame (UI): your hands in a hand DPS taken hold / stroking / let go; everyone's strokes counted.</summary>
    private void UpdateHandDps() {
        var me = SelfActor()?.Address ?? 0;
        var dt = Math.Clamp(ImGui.GetIO().DeltaTime, 0f, 0.1f);
        // whose hands on whose shaft: yours (from the DPS with you) - in GPose, anyone's picked there
        var wanted = new Dictionary<nint, nint[]>();
        if(me != 0 && config.Enabled && PenisZone >= 0)
            foreach(var (from, on, which, _) in dpsNow) {
                if(!DpsHand(which) || on == 0 || (on != me && !Client.IsGPosing)) continue;
                if(!wanted.TryGetValue(on, out var both)) wanted[on] = both = new nint[2];
                both[which == DpsLeftHand ? 0 : 1] = from;
            }
        // (the test toy in your hands: your own hands on it, as on a pair's - the one picked, or both)
        var toyActor = dpsPropHandActor;
        if(me != 0 && config.Enabled && PenisZone >= 0 && DpsPropInHands && toyActor != 0 && PropShaftOf(toyActor) != null && !Client.IsGPosing) {
            if(!wanted.TryGetValue(me, out var mine)) wanted[me] = mine = new nint[2];
            if(config.DpsToyHole != DpsPropRightHand && mine[0] == 0) mine[0] = toyActor;
            if(config.DpsToyHole != DpsPropLeftHand && mine[1] == 0) mine[1] = toyActor;
        }
        // (over - or someone else's now, or the hand's on something else: that hand lets go)
        foreach(var key in new List<(nint On, int Side)>(handDps.Keys)) {
            var was = handDps[key];
            var from = wanted.TryGetValue(key.On, out var w) ? w[key.Side] : 0;
            var set = ObjectAlive(key.On) ? HandSetOf(key.On, me) : null;
            if(was.From == from && set != null && set[key.Side] == was.Hold && !was.Hold.Releasing) continue;
            if(set != null && set[key.Side] == was.Hold && !was.Hold.Releasing) { was.Hold.Releasing = true; LetPartGo(was.Hold); }
            handDps.Remove(key);
            handDpsPhase.Remove(key);
        }
        foreach(var (on, both) in wanted) {
            var set = HandSetOf(on, me);
            if(set == null) continue;
            for(var side = 0; side < 2; side++) {
                var from = both[side];
                if(from == 0) continue;
                var key = (on, side);
                if(!handDps.ContainsKey(key)) {
                    Vector3 centre, outward, up;
                    float size;
                    if(PropShaftOf(from) is { } toy && toy.Points.Length >= 2) {
                        // (the test toy: taken round its middle)
                        centre = (toy.Points[0] + toy.Points[^1]) * 0.5f;
                        var along = SafeNormal(toy.Points[^1] - toy.Points[0], Vector3.UnitY);
                        up = Vector3.Transform(Vector3.UnitY, toy.Turn);
                        outward = SafeNormal(Vector3.Cross(along, Vector3.Transform(Vector3.UnitX, toy.Turn)), Vector3.UnitZ);
                        size = GripSize;
                    } else if(TargetFor(from, PenisZone, out var t)) {
                        centre = t.Centre;
                        outward = Vector3.Normalize(Vector3.Transform(t.Outward, t.RootRotation));
                        up = Vector3.Normalize(Vector3.Transform(t.BodyUp, t.RootRotation));
                        size = t.Size;
                    } else {
                        if(LoggingOn && renderFrame % 120 == 0) Log.Warning($"[hand dps] {NameOf(from)}'s penis not found for the {SideName[side]} hand");
                        continue;
                    }
                    if(set[side] is { } before && !before.Releasing) { before.Releasing = true; LetPartGo(before); }
                    var hold = new HandHold {
                        Side = side, Actor = from, Zone = PenisZone, SurfaceWorld = centre,
                        OutwardWorld = outward, HasTarget = true,
                        UpWorld = up, Weight = 0, Size = size,
                    };
                    StartGrip(hold, centre);
                    set[side] = hold;
                    handDps[key] = (from, hold);
                    // (the second hand on a shaft the first already strokes: a little behind it)
                    handDpsPhase[key] = handDps.TryGetValue((on, 1 - side), out var first) && first.From == from && handDpsPhase.TryGetValue((on, 1 - side), out var firstAt) ? firstAt - 0.9 : 0;
                    if(LoggingOn) Log.Warning($"[hand dps] {NameOf(on)}'s {SideName[side]} hand takes {NameOf(from)}'s penis");
                }
                var going = handDps[key];
                var stroke = HandStrokeOf(side);
                var phase = handDpsPhase.TryGetValue(key, out var p) ? p : 0;
                phase += dt * Math.Clamp(stroke.Speed, 10f, 240f) / 60.0 * Math.PI * 2;
                if(phase > Math.PI * 2) phase -= Math.PI * 2;
                handDpsPhase[key] = phase;
                var two = both[0] != 0 && both[0] == both[1];
                // (climaxing - your own hand on your own: down at the base, held there till it's over)
                var climaxHold = on == me && from == me && ClimaxHoldsHand;
                if(climaxHold) { phase = 0; handDpsPhase[key] = 0; }
                var gripWanted = StrokeGripAt(going.Hold, phase, stroke.Amount, two, side);
                going.Hold.GripT = climaxHold ? going.Hold.GripT + (gripWanted - going.Hold.GripT) * MathF.Min(1f, dt * 10f) : gripWanted;
                going.Hold.StrokeSpeed = Math.Clamp(stroke.Speed, 10f, 240f);
                going.Hold.StrokeAmount = Math.Clamp(stroke.Amount, 0.1f, 1f);
                going.Hold.StrokePhase = phase;
                going.Hold.StartT = going.Hold.GripT;
                going.Hold.GripGoal = float.NaN;
                going.Hold.GripFrom = Math.Clamp(stroke.From, 0, 2);
                going.Hold.StrokeNudge = new Vector2(Math.Clamp(stroke.Left, -0.1f, 0.1f), Math.Clamp(stroke.Up, -0.1f, 0.1f));
                going.Hold.StrokeThick = Math.Clamp(stroke.Thick, -0.02f, 0.04f);
                going.Hold.ThumbToBase = stroke.Thumb == 1;
            }
        }
        // pairs' strokes: run on this screen, frame by frame, from their speed, length and where in it they are - not glided
        // after the spot they send ~10 times a second (smooth at any speed)
        foreach(var remote in remotes.Values)
            for(var side = 0; side < 2; side++) {
                if(remote.Hands[side] is not { Stroking: true, StrokeRunHere: true, Releasing: false } h) continue;
                var fix = h.StrokePhaseFix * Math.Min(1.0, dt * 3);
                h.StrokePhaseFix -= fix;
                h.StrokePhase += dt * h.StrokeSpeed / 60.0 * Math.PI * 2 + fix;
                h.StrokePhase -= Math.Floor(h.StrokePhase / (Math.PI * 2)) * Math.PI * 2;
                var two = remote.Hands[1 - side] is { Stroking: true, Releasing: false } o && o.Actor == h.Actor;
                h.GripT = StrokeGripAt(h, h.StrokePhase, h.StrokeAmount, two, side);
                h.GripGoal = float.NaN;
            }
        // strokes - each one coming back down to the base end: the giver's moan, their face (whoever's hand it is)
        var seen = new HashSet<(nint, nint, int)>();
        // (the DPS here - and pairs' stroking hands this game doesn't know the DPS of: on themselves, say)
        var strokes = new List<(nint From, nint On, int Which)>();
        foreach(var (from, on, which, _) in dpsNow) if(DpsHand(which)) strokes.Add((from, on, which));
        foreach(var remote in remotes.Values) {
            if(remote.Owner == 0) continue;
            foreach(var h in remote.Hands)
                if(h is { Stroking: true, Releasing: false } && h.Zone == PenisZone && !strokes.Contains((h.Actor, remote.Owner, h.Side == 0 ? DpsLeftHand : DpsRightHand)))
                    strokes.Add((h.Actor, remote.Owner, h.Side == 0 ? DpsLeftHand : DpsRightHand));
        }
        handStrokesNow = strokes.ToArray();
        var toyTug = 0f;
        // (your hands on the test toy: stroking it too - but nobody moans for it, nothing's counted, no face for it)
        if(toyActor != 0 && me != 0)
            for(var side = 0; side < 2; side++)
                if(hands[side] is { Releasing: false } toyHold && toyHold.Actor == toyActor && toyHold.Zone == PenisZone) strokes.Add((toyActor, me, side == 0 ? DpsLeftHand : DpsRightHand));
        foreach(var (from, on, which) in strokes) {
            var key = (from, on, which);
            seen.Add(key);
            var side = which == DpsLeftHand ? 0 : 1;
            HandHold? hold = null;
            if(on == me) hold = hands[side];
            else if(Client.IsGPosing && gposeHands.TryGetValue(on, out var gposeSet)) hold = gposeSet[side];
            else if(RemoteFor(on) is { } remote) foreach(var h in remote.Hands) if(h is { Releasing: false } && h.Actor == from && h.Zone == PenisZone) { hold = h; break; }
            if(hold == null || hold.Actor != from || hold.Zone != PenisZone) continue;
            var grip = hold.GripT;
            hold.Stroking = true;
            if(from == toyActor && toyActor != 0) {
                // (the toy: tugged by the hand - as a body's shaft is - but nobody moans, nothing's counted)
                if(handStrokeSeen.TryGetValue(key, out var toyLast)) {
                    var toyMoving = dt > 0 ? (grip - toyLast.Grip) / dt : 0f;
                    var toyEased = toyLast.Speed + (toyMoving - toyLast.Speed) * (1f - MathF.Exp(-dt * 4f));
                    toyTug += Math.Clamp(toyEased * 0.015f, -0.03f, 0.03f);
                    handStrokeSeen[key] = (grip, 0, toyEased);
                } else handStrokeSeen[key] = (grip, 0, 0f);
                continue;
            }
            // (the shaft moves as animated - not stilled where the hand took it)
            var spring = SpringFor(BodyFor(from), PenisZone);
            spring.Held = false;
            if(handStrokeSeen.TryGetValue(key, out var last)) {
                var way = grip > last.Grip + 0.002f ? 1 : grip < last.Grip - 0.002f ? -1 : last.Way;
                if(last.Way < 0 && way > 0) {
                    var speed = 0.4f + Math.Clamp(MathF.Abs(last.Speed) / 3f, 0f, 1.5f) * 0.6f;
                    MoanImpact(from, speed);
                    // (strokes: given - your hand on someone else's; received - any hand on yours, your own too)
                    if(me != 0) {
                        if(from == me) { config.StatStrokesTaken++; statsUnsaved = true; }
                        else if(on == me) { config.StatStrokesGiven++; statsUnsaved = true; }
                    }
                }
                // the shaft tugged by the hand: bobbing with it, the harder the faster it goes
                var moving = dt > 0 ? (grip - last.Grip) / dt : 0f;
                var eased = last.Speed + (moving - last.Speed) * (1f - MathF.Exp(-dt * 4f));
                // (as a grab pulls it: its spring chases the pull - up as the hand goes to the tip, down as it comes back)
                if(spring != null && TargetFor(from, PenisZone, out var t)) {
                    var dir = hold.ShaftDirWorld.LengthSquared() > 1e-6f ? Vector3.Normalize(hold.ShaftDirWorld) : Vector3.UnitZ;
                    var up = hold.UpWorld - dir * Vector3.Dot(hold.UpWorld, dir);
                    up = up.LengthSquared() > 1e-6f ? Vector3.Normalize(up) : Vector3.UnitY;
                    var pull = up * Math.Clamp(eased * 0.015f, -0.03f, 0.03f) * MathF.Max(hold.ShaftScale, 0.5f);
                    var (offset, turn) = GrabRules.GrabTargets(spring.Zone, ToModel(pull, t), t.Outward, t.SpinAxis, t.Size, Strength * config.PullLimit);
                    spring.BendDir = t.Outward;
                    spring.BendUp = t.BodyUp;
                    GrabRules.ClampBend(ref turn, t.Outward, t.BodyUp);
                    spring.OffsetTarget = offset;
                    spring.TurnTarget = turn;
                }
                handStrokeSeen[key] = (grip, way, eased);
            } else handStrokeSeen[key] = (grip, 0, 0f);
        }
        dpsPropTug = toyTug;
        if(handStrokeSeen.Count > seen.Count) foreach(var k in new List<(nint, nint, int)>(handStrokeSeen.Keys)) if(!seen.Contains(k)) handStrokeSeen.Remove(k);
    }

    /// <summary>A point that far along a chain of joints (0 the first, 1 the last; past 1: on out along the end) - on a
    /// smooth curve through them, not straight from joint to joint - and which way the curve runs there.</summary>
    private static bool ShaftCurveAt(List<Vector3> points, float t, out Vector3 at, out Vector3 dir) {
        at = dir = default;
        var n = points.Count;
        if(n < 2) return false;
        var lengths = new float[n];
        for(var i = 1; i < n; i++) lengths[i] = lengths[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        var total = lengths[n - 1];
        if(total < 1e-5f) return false;
        var want = total * t;
        if(want >= total) {
            // (past the last joint: straight on, the way the curve ends)
            var endDir = SafeNormal(points[n - 1] - points[n - 2], Vector3.UnitZ);
            if(n >= 3) endDir = SafeNormal(endDir * 1.5f - SafeNormal(points[n - 2] - points[n - 3], endDir) * 0.5f, endDir);
            dir = endDir;
            at = points[n - 1] + endDir * (want - total);
            return true;
        }
        var seg = 0;
        while(seg < n - 2 && want > lengths[seg + 1]) seg++;
        var piece = MathF.Max(lengths[seg + 1] - lengths[seg], 1e-6f);
        var u = Math.Clamp((want - lengths[seg]) / piece, 0f, 1f);
        var p1 = points[seg];
        var p2 = points[seg + 1];
        var p0 = seg > 0 ? points[seg - 1] : 2 * p1 - p2;
        var p3 = seg + 2 < n ? points[seg + 2] : 2 * p2 - p1;
        var a = -p0 + 3 * p1 - 3 * p2 + p3;
        var b = 2 * p0 - 5 * p1 + 4 * p2 - p3;
        var c = -p0 + p2;
        at = 0.5f * (2 * p1 + c * u + b * u * u + a * u * u * u);
        dir = SafeNormal(0.5f * (c + 2 * b * u + 3 * a * u * u), SafeNormal(p2 - p1, Vector3.UnitZ));
        return float.IsFinite(at.X + at.Y + at.Z);
    }

    /// <summary>(The bone update, after the shaft's been posed this frame) where the hand holds it now and which way
    /// it runs there (world) - so a stroking hand rides the shaft as drawn this very frame, not as it was the last.</summary>
    private unsafe bool StrokeShaftNow(HandHold hold, out Vector3 at, out Vector3 dir) {
        at = dir = default;
        var chains = ZoneDef.All[hold.Zone].Chains;
        if(chains == null) return false;
        var pose = Pose(hold.Actor, out _);
        if(pose == null || pose->ModelInSync == 0 || !Root(hold.Actor, out var rootAt, out var rootTurn, out var rootScale)) return false;
        var body = HandBody(hold.Actor);
        for(var c = 0; c < chains.Length; c++) {
            if(hold.ChainIndex >= 0 && c != hold.ChainIndex) continue;
            var points = new List<Vector3>();
            foreach(var name in chains[c]) {
                if(!Read(pose, BoneIndex(body, pose, name), out var p, out _)) break;
                points.Add(rootAt + Vector3.Transform(p * rootScale, rootTurn));
            }
            if(ShaftCurveAt(points, hold.GripT, out at, out dir)) return true;
        }
        return false;
    }

    /// <summary>A stroking hand's spot on the shaft eased from one frame to the next - in the shaft owner's own frame, so
    /// it follows them walking or turning at once and only its own little hops along the shaft are smoothed out.</summary>
    private void SmoothStroke(HandHold hold, Vector3 at, Vector3 dir, float dt) {
        if(!Root(hold.Actor, out var rootAt, out var rootTurn, out var rootScale)) { hold.GripPointWorld = at; hold.ShaftDirWorld = dir; return; }
        var undo = Quaternion.Inverse(rootTurn);
        var size = MathF.Max(rootScale.Y, 0.01f);
        var localAt = Vector3.Transform(at - rootAt, undo) / size;
        var localDir = Vector3.Transform(dir, undo);
        // (only the way it runs is eased - lightly; where it is, never: the shaft moves with the animation, and an eased
        // spot trails behind it, off the shaft)
        if(!hold.StrokeKnown || Vector3.Dot(hold.StrokeDir, localDir) < 0.5f) hold.StrokeDir = localDir;
        else hold.StrokeDir = SafeNormal(hold.StrokeDir + (localDir - hold.StrokeDir) * (1f - MathF.Exp(-Math.Clamp(dt, 0f, 0.1f) * 30f)), localDir);
        hold.StrokeAt = localAt;
        hold.StrokeKnown = true;
        hold.GripPointWorld = rootAt + Vector3.Transform(hold.StrokeAt * size, rootTurn);
        hold.ShaftDirWorld = SafeNormal(Vector3.Transform(hold.StrokeDir, rootTurn), dir);
    }

    /// <summary>Where along the shaft a stroking hand is, that far into its stroke - the same sum on every screen.</summary>
    private static float StrokeGripAt(HandHold hold, double phase, float amount, bool two, int side) {
        // (never down against the body: the hand's middle half a hand and a bit from the base)
        var lowest = Math.Clamp(0.065f / MathF.Max(hold.ShaftLength, 0.05f), GripMin + 0.03f, 0.6f);
        // (both hands on the one shaft: the left one's strokes stop a hand's width short of the bottom, the right's a
        // hand's width short of the top - each its own speed and length, never on top of each other)
        var handWidth = Math.Clamp(0.09f / MathF.Max(hold.ShaftLength, 0.05f), 0.12f, 0.45f);
        if(two && side == 1) return MathF.Max(lowest, HandStrokeGrip(phase, lowest + handWidth, amount) - handWidth);
        return HandStrokeGrip(phase, two ? MathF.Min(lowest + handWidth, 0.9f) : lowest, amount);
    }

    private static readonly string[] HandThumbWays = { "The tip", "The base" };
    private static readonly string[] HandStrokeFroms = { "The side", "The top", "Underneath" };

    /// <summary>(The DPS window) your hand's strokes: how fast, how much of the shaft.</summary>
    private int handsPicked;   // (the Hands dropdown: which hand's settings - 0 left, 1 right)

    internal bool HandDpsSettings(Settings config, float scale) {
        var changed = false;
        // (one dropdown for both hands: Left | Right picked at its top - the ones stroking lit green)
        var used = new bool[2];
        foreach(var key in handDps.Keys) if(key.Side is 0 or 1) used[key.Side] = true;
        var green = new Vector4(0.18f, 0.55f, 0.25f, 1f);
        if(!optionsWindow.DpsSection(0, "Hands##handdpshead", used[0] || used[1], green)) return false;
        for(var pick = 0; pick < 2; pick++) {
            if(pick == 1) ImGui.SameLine(0, 0);
            var on = handsPicked == pick;
            var colour = used[pick] ? green : on ? new Vector4(0.75f, 0.25f, 0.55f, 0.85f) : new Vector4(0.25f, 0.25f, 0.28f, 1f);
            ImGui.PushStyleColor(ImGuiCol.Button, on ? colour : colour * new Vector4(0.7f, 0.7f, 0.7f, 1f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, colour * new Vector4(1.15f, 1.15f, 1.15f, 1f));
            if(ImGui.Button(pick == 0 ? "Left##handspick" : "Right##handspick", new Vector2(70 * scale, 0))) handsPicked = pick;
            ImGui.PopStyleColor(2);
        }
        {
            var side = handsPicked;
            var set = HandStrokeOf(side);
            ImGui.PushID(side == 0 ? "lefthand" : "righthand");
            var width = MathF.Min(200 * scale, ImGui.CalcItemWidth());   // (no wider than the pane it's in leaves room for the words)
            ImGui.SetNextItemWidth(width);
            changed |= ImGui.SliderFloat("Speed", ref set.Speed, 10f, 240f, "%.0f a minute");
            var amount = set.Amount * 100f;
            ImGui.SetNextItemWidth(width);
            if(ImGui.SliderFloat("Amount", ref amount, 10f, 100f, "%.0f%% of it")) { set.Amount = amount / 100f; changed = true; }
            ImGui.SetNextItemWidth(width);
            changed |= ImGui.Combo("Grip from", ref set.From, HandStrokeFroms, HandStrokeFroms.Length);
            ImGui.SetNextItemWidth(width);
            changed |= ImGui.Combo("Thumb toward", ref set.Thumb, HandThumbWays, HandThumbWays.Length);
            var left = set.Left * 100f;
            ImGui.SetNextItemWidth(width);
            if(ImGui.SliderFloat("Left / right", ref left, -10f, 10f, "%.1f cm")) { set.Left = left / 100f; changed = true; }
            var up = set.Up * 100f;
            ImGui.SetNextItemWidth(width);
            if(ImGui.SliderFloat("Up / down", ref up, -10f, 10f, "%.1f cm")) { set.Up = up / 100f; changed = true; }
            var thick = set.Thick * 100f;
            ImGui.SetNextItemWidth(width);
            if(ImGui.SliderFloat("Thickness", ref thick, -2f, 4f, "%+.1f cm")) { set.Thick = thick / 100f; changed = true; }
            ImGui.PopID();
        }
        return changed;
    }
}
