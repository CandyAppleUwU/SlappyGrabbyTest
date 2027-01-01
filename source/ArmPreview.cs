using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using Ape;

namespace GrabbySlappy;

// The hover preview of a hand that'd go the rebuilt way (ArmHold.cs): the arm the click will bring, not the plain way's. A
// search is tens of milliseconds, so it's done in the background, and the ghost made of what it found. Clicked there, the
// hold takes that arm over instead of looking again.
// Who owns what:
//  - the bone update: all the fields below, and an ArmLook's bodies (the live ones' mesh, rig and rest, which never change,
//    with poses of their own: what the hands read this frame isn't touched). The ghost and the click both run there;
//  - the search: an ArmLook's scene and slides, nobody else's. One search at a time - each waits for the one before it to be
//    out - so they're never used by two;
//  - an ArmSearch goes to the background whole, with copies of the poses, and is only read from then on (Seen and Taken: the
//    bone update's alone). What it found comes back as its task's result.
internal sealed partial class Arms {
    /// <summary>What the preview needs for hands on one person's skin.</summary>
    private sealed class ArmLook(ArmScene of) {
        public readonly ArmScene Of = of;                  // the live hands' (never touched: only to know it's still the one there)
        public readonly ArmBody Mine = of.Mine.Apart();
        public readonly ArmBody? Theirs = of.Theirs?.Apart();
        public PoseInput Them;
        public volatile bool Broken;                       // (a search threw: the plain ghost from then on, not an error every frame)
        // the search's:
        private ArmScene? scene;
        private readonly ArmSlide?[] slides = new ArmSlide?[2];
        private readonly ArmFound?[] held = new ArmFound?[2];   // (what each of them found last, while it still holds just that)

        /// <summary>In the background, in the hold's own order (LeanFor): the palm close by as you stand, leant for it, your fingertips, then the nearest
        /// skin further round. Stopped short of that, the ghost was a hand the click never brought. Null: stopped, or these poses are of no use.</summary>
        public ArmFound? Find(ArmSearch what) {
            if(what.Stop.IsCancellationRequested) return null;
            scene ??= new(Mine, Of.On, Theirs);
            if(!scene.Frame.Bind(what.Poses)) return null;
            scene.Surface.Rebind(what.Own);
            var (rig, view) = (Mine.Rigs[what.Side], scene);
            var slide = slides[what.Side] ??= new(rig);
            var stop = what.Stop.Token;
            var mine = what.Poses[0];
            var leant = what.Now;   // (as the pose is now)
            var refused = new ArmFound(false, default, null);
            if(what.From is { } from) {
                if(!Lean(from.Lean ?? what.Now)) return null;
                if((from.Tips is { } kept ? Tips(kept) : Palm(from.Wide ? ArmFar : what.Reach, from)) is { } same) return same;
                if(stop.IsCancellationRequested || !Lean(what.Now)) return null;
            }
            var palm = Palm(what.Reach);
            if(stop.IsCancellationRequested) return null;
            var beside = Beside();
            if(what.CanLean && (palm == null || slide.AtEdge && beside > ArmTrunkEdge)) {
                if(view.Lean == null) view.MakeLean();
                var upright = (PoseInput[])what.Poses.Clone();
                upright[0] = mine with { Model = (Matrix4x4[])mine.Model.Clone() };
                Mine.Spine.Undo(what.Now, upright[0].Model, Mine.Hung);
                TrunkLean? lean = null;
                if(!what.Leaning.TipsOnly) try {
                    using var most = CancellationTokenSource.CreateLinkedTokenSource(stop);
                    most.CancelAfter(ArmTrunkFor);
                    lean = view.Lean!.Find(upright, what.Leaning.Hands, what.Now, Mine.Hung, most.Token);
                } catch(OperationCanceledException) when(!stop.IsCancellationRequested) { }
                if(lean is { } to) {
                    if(!Lean(to)) return null;
                    if(Palm(ArmNear) is { } there) return there;
                    if(stop.IsCancellationRequested) return null;
                } else if(palm == null && !what.Leaning.PalmOnly && view.Lean!.Toward(upright, what.Leaning.Hands[0], what.Now, what.Leaning.Stays, Mine.Hung, stop) is { Short: < ArmTipsMost } tips) {
                    if(!Lean(tips.Lean)) return null;
                    if(Tips(tips.How) is { } reaching) return reaching;
                }
                if(palm != null) return palm;
                if(!Lean(what.Leaning.Stays ? what.Now : default)) return null;
            }
            if(palm == null && what.Reach < ArmFar) {
                palm = Palm(ArmFar);
                if(stop.IsCancellationRequested) return null;
                beside = Beside();
            }
            var frame = Frame();
            return !what.Leaning.PalmOnly && beside > ArmTipsFrom && rig.Toward(frame, what.Ask, view.Surface, what.Own, palm != null ? ArmTipsFrom : TipsMost(frame.Length, what.Leaning.Past, false), out _) is { } how
                ? Tips(how) : palm ?? refused;

            ArmFrame Frame() => rig.Read(mine.Model, Matrix4x4.CreateScale(mine.RootScale));

            // (as ArmWork has it)
            float Beside() => palm == null ? float.PositiveInfinity
                : Vector3.Distance(slide.Spot, what.Ask.Spot) - MathF.Max(view.Surface.Query(Sweep.Ball(what.Ask.Spot, 0.001f), what.Own).Gap, 0);

            bool Lean(TrunkLean to) {
                if(to == leant) return true;
                Mine.Spine.Undo(leant, mine.Model, Mine.Hung);
                Mine.Spine.Apply(leant = to, mine.Model, Mine.Hung);
                if(!view.Frame.Bind(what.Poses)) return false;
                view.Surface.Rebind(what.Own);
                return true;
            }

            ArmFound? Tips(ArmReach way) {
                var from = Frame();
                var arm = rig.Toward(from, what.Ask, way, out _);
                return rig.Free(from, arm, view.Surface, what.Own, ArmTipsGive)
                    ? new(true, arm.Tell(from), null) { Tips = way, Lean = leant == what.Now ? null : leant } : null;
            }

            // Null: none, or stopped. With one shown before: that one or none.
            ArmFound? Palm(float reach, ArmFound? shown = null) {
                var from = Frame();
                slide.Reach = reach;
                // (the one shown: gone on with, as a held hand is, so it can give way a little where the body's come into it. Else taken
                // up where it was, and only then looked for anew: another arm is a jump to see)
                var again = shown != null && (held[what.Side] == shown && slide.Update(from, what.Ask, view.Surface, what.Own, ArmLookGoesOn) == ArmState.Held ||
                    shown.Start is { } start && slide.Begin(start, from, what.Ask, view.Surface, what.Own, ArmLookTick));
                held[what.Side] = null;
                if(!again) slide.Release();
                if(shown != null && !again) return null;
                var state = again ? ArmState.Held : ArmState.Searching;
                while(state == ArmState.Searching) {
                    if(stop.IsCancellationRequested) return null;
                    state = slide.Update(from, what.Ask, view.Surface, what.Own, ArmLookTick);
                }
                // (just taken, its fingers are still straight and its palm up: as it'll lie a moment later. And a held hand that isn't at its spot
                // goes on looking for an arm that's nearer, as far round as ArmFar: the ghost where that ends. One shown before is that already)
                if(!again && state == ArmState.Held) {
                    slide.Reach = ArmFar;
                    state = slide.Settle(from, what.Ask, view.Surface, what.Own, ArmSettles, ArmSettleMost);
                }
                for(var n = again ? 0 : ArmLookSettles; n > 0 && state == ArmState.Held; n--) {
                    state = slide.Update(from, what.Ask, view.Surface, what.Own, ArmLookTick);
                    do if(stop.IsCancellationRequested) return null;
                    while(slide.Further(from, what.Ask, view.Surface, what.Own));
                }
                return state == ArmState.Held ? held[what.Side] = new(true, slide.Solver.Pose.Tell(from), slide.Start) { Wide = reach > ArmNear, Lean = leant == what.Now ? null : leant } : null;
            }
        }
    }

    /// <summary>What a lean has to do for, as the hold asks it (LeanFor): this hand first, and your other one if it's on skin that stays.</summary>
    /// <param name="Stays">That one's there: no upright, nor a lean for the fingertips alone.</param>
    /// <param name="TipsOnly">...and reaches out: none for the palm.</param>
    /// <param name="PalmOnly">As ArmQuestion has it, as Past is.</param>
    private readonly record struct ArmLeaning(ArmLean.Hand[] Hands, bool Stays, bool TipsOnly, bool PalmOnly, float Past);

    /// <summary>An arm looked for: for whose skin and which hand, where on it (at rest: it's the same spot however they move)
    /// and where that was, what's asked. All in metres round your root, turned as you are.</summary>
    private sealed class ArmSearch(ArmLook look, int side, Vector3 rest, Vector3 contact, PoseInput[] poses, Ape.ArmAsk ask, Part[] own, float reach, ArmFound? from) {
        public bool CanLean { get; init; }
        public ArmLeaning Leaning { get; init; }
        public TrunkLean Now { get; init; }
        public readonly ArmLook Look = look;
        public readonly int Side = side;
        public readonly Vector3 Rest = rest, Contact = contact;
        public readonly PoseInput[] Poses = poses;
        public readonly Ape.ArmAsk Ask = ask;
        public readonly Part[] Own = own;
        public readonly float Reach = reach;
        public readonly ArmFound? From = from;             // the arm shown there already: kept if it still passes
        public readonly long At = Environment.TickCount64;
        public readonly CancellationTokenSource Stop = new();
        public Task<ArmFound?> Found = null!;
        public bool Seen;                                  // (the ghost's been made since it was found, or it's not hurried for it)
        public bool Taken;                                 // (what it found has been looked at: TakeArmFound)
        public ArmFound? Answer => Found.IsCompletedSuccessfully ? Found.Result : null;
        public bool For(ArmLook who, int hand, Vector3 spot, float within) => Look == who && Side == hand && Vector3.Distance(Rest, spot) <= within;
    }

    /// <summary>Held: the arm, and where to begin with it. Else no arm holds it there.</summary>
    internal sealed class ArmFound(bool held, ArmTold arm, ArmStart? start) {
        public bool Held { get; } = held;
        public ArmTold Arm { get; } = arm;
        public ArmStart? Start { get; } = start;
        public TrunkLean? Lean { get; init; }
        public ArmReach? Tips { get; init; }                 // (it reaches out so, as ArmHand.Tips...
        public bool Wide { get; init; }                      // ...or lies on the nearest skin further round)
        public long At { get; } = Environment.TickCount64;   // (when the search was through, not when it was asked for)
    }

    internal const float PreviewSameSpot = 0.008f;   // (m: the mouse as good as still - as Near has it)
    private readonly ArmLook?[] armLooks = new ArmLook?[2];   // your own skin, and the one of the others the mouse was on last
    private readonly ArmSearch?[] armAsked = new ArmSearch?[2], armSeen = new ArmSearch?[2];   // each hand's newest search; its last one that found something out: what the ghost goes by
    private Task armSearching = Task.CompletedTask;
    private readonly long[] armLookingSince = new long[2];   // each hand, with nothing to show for it (0: there is)
    private long armWantedAt;                  // when a ghost last asked for the newest search
    private readonly bool[] armRefusedOnce = new bool[2];   // the arm shown wasn't held any more, nor was there another: shown till that's so twice in a row
    /// <summary>The ghost just made: none yet, it's still looked for (Waits); the plain one, but nothing holds it there (Far); it's of where the mouse
    /// was a moment ago: there, world (At).</summary>
    internal readonly record struct ArmGhost(bool Waits, bool Far, Vector3? At) {
        public GhostArm? OnArm { get; init; }

        /// <summary>What its hand is put into the world by: your root, or - on your other arm, which only comes to meet the hand once you click - that
        /// taken along to where the arm is now.</summary>
        internal (Vector3 At, Quaternion Turn) Root(Vector3 rootAt, Quaternion rootTurn, Vector3 rootScale) => OnArm is not { } on ? (rootAt, rootTurn)
            : (rootAt + Vector3.Transform((on.Seen - Vector3.Transform(on.Made, on.Turn)) * rootScale, rootTurn), Quaternion.Normalize(rootTurn * on.Turn));
    }
    /// <summary>A ghost on your other arm: that spot of it where the ghost's made, where it's seen, and how it's turned from the one to the other.</summary>
    internal readonly record struct GhostArm(Vector3 Made, Vector3 Seen, Quaternion Turn);
    internal ArmGhost GhostNow { get; private set; }
    /// <summary>Another one's made.</summary>
    internal void BeginArmGhost() => GhostNow = default;
    private const float ArmLookTick = 1 / 30f, ArmLookGoesOn = 0.1f, ArmLookGone = 0.025f, ArmLookStays = 0.1f, ArmShownNear = 0.01f;   // s, a tick and what a shown one's gone on by (the most a slide takes at once); m the mouse goes on for: a search to be stopped, a ghost not to stay behind; and a click to be where it was shown
    private const int ArmLookSettles = 30;     // so many ticks of holding it
    private const long ArmLookWait = 250, ArmLookAgain = 150, ArmRefusedFor = 2000, ArmShownWithin = 600, ArmUnwanted = 300;   // ms: till the plain ghost's shown; till an arm shown is made sure of again, one refused looked for again; how old one may be that's taken over by a click (which waits 180 before it's a grab); till a search no ghost asks for any more is stopped

    /// <summary>Every frame, after the ghost: what was made for bodies that are gone let go of. And a search
    /// no ghost asks for any more (the mouse off them, on a breast) - but not so soon that a press turning into a grab couldn't take it over.</summary>
    /// <param name="clickTime">What of a press isn't a grab yet, seconds.</param>
    internal void DropArmLooks(float clickTime) {
        for(var i = 0; i < 2; i++) {
            if(armLooks[i] is not { } look || armScenes.TryGetValue(look.Of.On, out var scene) && scene == look.Of) continue;
            armLooks[i] = null;
            if(OfLook(look)) ForgetArmFound();
        }
        if(Environment.TickCount64 - armWantedAt <= MathF.Max(ArmUnwanted, clickTime * 1000 + 100)) return;
        foreach(var asked in armAsked) if(asked is { Found.IsCompleted: false }) asked.Stop.Cancel();
    }

    private bool OfLook(ArmLook look) => armSeen[0]?.Look == look || armSeen[1]?.Look == look || armAsked[0]?.Look == look || armAsked[1]?.Look == look;

    /// <summary>The hover begins anew: what was found before is of a body that's moved on since.</summary>
    internal void ForgetArmFound() {
        foreach(var asked in armAsked) asked?.Stop.Cancel();
        Array.Clear(armAsked);
        Array.Clear(armSeen);
        Array.Clear(armRefusedOnce);
        Array.Clear(armLookingSince);
    }

    /// <summary>What's been found is what the ghost goes by from now on. But not at once that there's no arm any more where one's
    /// shown: a body that sways may be back out of its way a moment later.</summary>
    private void TakeArmFound(int side) {
        if(armAsked[side] is not { Taken: false, Answer: { } found } done) return;
        done.Taken = true;
        if(armRefusedOnce[side] = !found.Held && done.From != null && !armRefusedOnce[side]) return;
        armSeen[side] = done;
    }

    /// <summary>The arm for where the mouse is has just been found, or the first one: the ghost's made now, once for each,
    /// not when its turn comes.</summary>
    /// <param name="shown">There's a ghost already.</param>
    internal bool ArmGhostDue(Vector3 contact, bool shown) {
        var due = false;
        foreach(var search in armAsked) {
            if(search is not { Seen: false, Found.IsCompleted: true } asked) continue;
            asked.Seen = true;
            due |= asked.From == null && (!shown || Vector3.Distance(asked.Contact, contact) < PreviewSameSpot);
        }
        return due;
    }

    /// <summary>Where on the skin at rest a hold is.</summary>
    private static Vector3? RestSpot(HandHold hold) =>
        hold.Spot.SurfMesh is { } mesh && (uint)hold.Spot.SurfTri < (uint)mesh.TriCount ? mesh.RestAt(hold.Spot.SurfTri, hold.Spot.SurfBary)
            : hold.Spot.ClickedCloud is { } cloud && (uint)hold.Spot.ClickedVertex < (uint)cloud.Vertices.Count ? cloud.Vertices[hold.Spot.ClickedVertex].Rest : null;

    /// <summary>The arm the ghost showed for this very click: what was shown is what comes.</summary>
    private ArmFound? ArmShownFor(HandHold hold, int side, ArmScene scene) {
        TakeArmFound(side);
        if(RestSpot(hold) is not { } rest) return null;
        return armSeen[side] is { Answer: { Held: true } found } shown && shown.Look.Of == scene && Environment.TickCount64 - found.At < ArmShownWithin &&
            // (one found by a lean, or beside the spot, does as well for a spot close by - and a body that sways takes that from under a still mouse)
            shown.For(shown.Look, side, rest, found.Lean != null || found.Tips != null || found.Wide ? ArmLeantFor : ArmShownNear) ? found : null;
    }

    /// <summary>
    /// The ghost of a hand that goes the rebuilt way: asked for as <see cref="PoseNewArm"/> will (spot, outward and fingers as
    /// there), and the last arm found put on the preview's own pose. True: that's done, or it's still being looked
    /// for (GhostNow.Waits). False: the plain ghost - none holds it there (Far), or it takes too long:
    /// a spot under the mouse with no ghost at all looks broken.
    /// </summary>
    /// <param name="other">Your other hand.</param>
    /// <param name="posed">It's the first: the hand's there to be captured.</param>
    internal unsafe bool PreviewNewArm(HandHold hold, int side, HandHold? other, nint actor, Body body, PoseView pose, Vector3 spot, Vector3 outward, Vector3 fingers,
        Vector3 rootAt, Quaternion rootTurn, Vector3 rootScale, Dictionary<int, hkQsTransformf> blendFrom, out bool posed) {
        posed = false;
        if(outward == Vector3.Zero || RestSpot(hold) is not { } rest || SceneFor(hold, actor, pose) is not { } scene) return false;
        var mineToo = scene.Theirs == null;
        var leans = needs.MayLean(actor) && ArmStays(hold, actor, scene.Mine);
        ref var kept = ref armLooks[mineToo ? 0 : 1];
        if(kept?.Of != scene) {
            if(kept != null && OfLook(kept)) ForgetArmFound();
            kept = new(scene);
        }
        var look = kept;
        if(look.Broken) return false;

        var tree = Subtree(body, pose, ArmRoot(body, pose, side));
        foreach(var index in tree)
            if(blendFrom.TryGetValue(index, out var from) && BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate) is var bone && bone != null) *bone = from;
        var made = look.Mine;
        ReadArmBody(made, actor, body, pose);
        if(look.Theirs is { } theirs && !ReadThem(hold.Actor, theirs, actor, ref look.Them)) return false;
        var metres = Matrix4x4.CreateScale(rootScale);
        var rig = made.Rigs[side];
        // (your other hand: where it's held, and not minded if it's posed after this one - as it'll be with the click)
        if(other != null && armHands[1 - side] is { Pose: not null, Weight: > 0 } held && held.Frame >= renderFrame - 2 && held.Scene.Mine == scene.Mine && held.Shown.Reaches)
            held.Shown.Write(made.Rigs[1 - side], made.Rigs[1 - side].Read(made.Model, metres), made.Model, metres);
        var leftLast = HandSlots.RightFirst(actor, side == 0 ? hold : other, side == 1 ? hold : other);
        var frame = rig.Read(made.Model, metres);
        if(!frame.IsValid) return false;

        TakeArmFound(side);
        var now = Environment.TickCount64;
        var ask = ArmAskFor(hold, false, spot * rootScale, outward, fingers);
        // (the mouse gone on: it stays till there's another - not a hand's width behind for long, though)
        var shown = armSeen[side] is { } seen && seen.For(look, side, rest, seen.Answer!.Held && now - seen.At < ArmLookWait ? float.PositiveInfinity : ArmLookStays) ? seen : null;
        var here = shown != null && shown.For(look, side, rest, PreviewSameSpot);
        var found = shown?.Answer;
        if(armAsked[side] is { Found.IsCompleted: false } going && !going.For(look, side, rest, ArmLookGone)) going.Stop.Cancel();
        if(armAsked[side] is not { Found.IsCompleted: false, Stop.IsCancellationRequested: false } && !(here && (found!.Held ? now - shown!.At < ArmLookAgain : now - found.At < ArmRefusedFor))) {
            var me = new PoseInput(0, (Matrix4x4[])made.Model.Clone(), rootScale, Matrix4x4.Identity);
            var with = LeansWith(side, actor, scene.Mine);
            var search = new ArmSearch(look, side, rest, hold.Ghost.PreviewFrom, mineToo ? [me] : [me, look.Them with { Model = (Matrix4x4[])look.Them.Model.Clone() }], ask,
                other != null && side == 1 == leftLast ? [new(0, 0, side + 1), new(0, 0, 2 - side)] : [new(0, 0, side + 1)],
                leans ? ArmNear : ArmFar, here && found!.Held ? found : null) {
                CanLean = leans && scene.Lean != null, Now = armTrunk.Now,
                Leaning = new(LeanHands(new(side, ask), with, scene.Mine), with != null, with?.Tips != null, hold.PalmOnly, needs.HoldsPast())
            };
            armSearching = search.Found = Background.Run("arm preview", stopping => {
                using var on = stopping.Register(search.Stop.Cancel);
                try { return look.Find(search); }
                catch(OperationCanceledException) when(search.Stop.IsCancellationRequested) { return null; }
                catch(Exception ex) {
                    look.Broken = true;
                    Log.Warning(ex, "[arm] couldn't look for the preview's arm");
                    return null;
                }
            }, armSearching);
            armAsked[side] = search;
        }
        armWantedAt = now;

        if(found == null) return LooksOn();
        if(!found.Held) {
            armLookingSince[side] = 0;
            GhostNow = GhostNow with { Far = true };
            return false;
        }
        if(found.Lean is { } lean) {
            made.Spine.Undo(armTrunk.Now, made.Model, made.Hung);
            made.Spine.Apply(lean, made.Model, made.Hung);
            frame = rig.Read(made.Model, metres);
        }
        // (made again on the body as it is now, along with the skin it's on)
        Ape.ArmPose arm;
        if(found.Tips is { } how) {
            arm = rig.Toward(frame, here ? ask : shown!.Ask, how, out _);
            if(!arm.Reaches) return false;
        } else {
            arm = rig.Build(frame, here ? found.Arm with { Wrist = found.Arm.Wrist + ask.Spot - shown!.Ask.Spot } : found.Arm, out _);
            if(!arm.Reaches) return false;
        }
        armLookingSince[side] = 0;
        arm.Write(rig, frame, made.Model, metres);
        // (as drawn, Customize+'s changes in it: the preview's pose is only looked at)
        foreach(var index in tree) {
            var bone = BoneAt(pose, index, hkaPose.PropagateOrNot.DontPropagate);
            if(bone == null) continue;
            var (at, turn, size) = (made.Model[index].Translation, RigidTurn(made.Model[index]), SizeOf(made.Model[index]));
            bone->Translation.X = at.X; bone->Translation.Y = at.Y; bone->Translation.Z = at.Z;
            bone->Rotation.X = turn.X; bone->Rotation.Y = turn.Y; bone->Rotation.Z = turn.Z; bone->Rotation.W = turn.W;
            bone->Scale.X = size.X; bone->Scale.Y = size.Y; bone->Scale.Z = size.Z;
        }
        if(PalmOf(body, pose, side, out _, out _, out var palm)) hold.Arm.IntendedPalm = rootAt + Vector3.Transform(palm * rootScale, rootTurn);
        if(!here) GhostNow = GhostNow with { At = hold.Ghost.PreviewFrom + Vector3.Transform(shown!.Ask.Spot - ask.Spot, rootTurn) };   // (on from where the mouse is: the spot itself may be on your other arm, come forward)
        return posed = true;

        // The last ghost for a moment, or none. Then the plain one till there's an arm.
        bool LooksOn() {
            if(armLookingSince[side] == 0) armLookingSince[side] = now;
            var waits = now - armLookingSince[side] < ArmLookWait;
            if(waits) GhostNow = GhostNow with { Waits = true };
            return waits;
        }
    }
}
