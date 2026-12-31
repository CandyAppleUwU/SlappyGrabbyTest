using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Keeps what somebody in a tub has in their hands out of the water: where they hold it, and while they do something with it.</summary>
internal sealed class DryHands(Props props) {
    private const float Clear = .035f;                   // (metres, for somebody of usual size: so far over the water)
    private readonly Dictionary<nint, float> raised = ByAddress.Map<float>();
    private readonly Dictionary<nint, Vector2> higher = ByAddress.Map<Vector2>();   // (arm's lengths, the left hand and the right)
    private readonly Dictionary<long, (SlappyProps.Pose Grip, SlappyProps.Pose? Goes, float By)> lifted = new();
    private static SlappyProps.Pose Up(in SlappyProps.Pose at, float by) => at with { At = at.At + Vector3.UnitY * by };

    /// <summary>No hand of theirs goes lower, to hold something or to take it out of a pocket (the world's height).</summary>
    internal float Lowest(nint who, float scale) => props.Games.Water(who) is { } wet ? wet + .14f * scale : -1e9f;

    internal void Pockets(Span<Vector3> at, float over) { if(over > -1e8f && at[0] != default) foreach(ref var one in at) one.Y = MathF.Max(one.Y, over); }

    /// <summary>How they have it moved in that hand, and up out of the water. Told anew only when it's really another: it went along with every breath, and
    /// the arm was worked out over and over in the middle of a puff.</summary>
    /// <param name="byItself">Where the wrist is for that prop, on land (HandPlace's own space).</param>
    /// <param name="chest">Their shoulder on that side, and the way their chest is turned. moves: it's on its way to the lips or back.</param>
    internal SignEditData Held(in SignEditData edit, nint who, Prop p, Vector3 byItself, float outward, float arm, float scale, in SlappyProps.Pose chest, bool moves) {
        if(props.Games.Water(who) is not { } wet) { if(higher.Count > 0) higher.Remove(who); return edit; }
        var both = higher.GetValueOrDefault(who); var side = outward > 0 ? 0 : 1; var had = both[side];
        if(!moves) {
            var wrist = PlacedHands.OwnSide(byItself - HandPlace.Shoulder, outward) * (arm * scale / HandPlace.Arm);
            var under = p.Rig.Kind == "drink" ? MathF.Min(p.Rig.Anchor.Z * p.Size, .3f * scale) : .05f * scale;
            var needs = Math.Clamp((wet + under + Clear * scale - chest.At.Y - Vector3.Transform(wrist, chest.Turn).Y) / MathF.Max(arm * scale, .05f), 0, .7f);
            if(needs > had || needs < had - .12f) { both[side] = had = MathF.Min(needs + (needs > 0 ? .05f : 0), .7f); higher[who] = both; }
        }
        return had > 0 ? edit with { Move = edit.Move + Vector3.UnitY * had } : edit;
    }

    /// <summary>(After the scene, before the arms) pouring, cutting, taking one out: whatever of it would be under water is up over it, both hands alike.</summary>
    internal void Work(float dt) {
        if(props.Count == 0) { raised.Clear(); lifted.Clear(); return; }
        using var lent = Spare.Map(out Dictionary<nint, float> needs);
        // (one of the two does it, a bottle; what's in the other hand, the glass under it, goes along)
        foreach(var item in props.All) if(InHand(item) && item.P.Busy && props.Games.Water((nint)item.P.Owner) != null) needs[(nint)item.P.Owner] = 0;
        foreach(var item in props.All) if(InHand(item) && needs.TryGetValue((nint)item.P.Owner, out var had) && props.Games.Water((nint)item.P.Owner) is { } wet) needs[(nint)item.P.Owner] = MathF.Max(had, wet + Clear * MathF.Max(item.P.Size, .5f) - Bottom(item.P, lifted.GetValueOrDefault(item.P.Id)));
        if(needs.Count == 0 && raised.Count == 0) return;
        foreach(var (who, much) in needs) raised.TryAdd(who, 0);
        using var lent2 = Spare.List(raised.Keys, out List<nint> all);
        foreach(var who in all) { var to = Math.Clamp(needs.GetValueOrDefault(who), 0, .8f); var now = raised[who] + (to - raised[who]) * (1 - MathF.Exp(-dt * 10)); if(to <= 0 && now < .002f) raised.Remove(who); else raised[who] = now; }
        foreach(var item in props.All) {
            if(!InHand(item) || !raised.TryGetValue((nint)item.P.Owner, out var up)) { if(lifted.Count > 0) lifted.Remove(item.P.Id); continue; }
            // (where it is, and where its hand's on the way to. One the scene hasn't put anywhere new since: from where that had it, not higher and higher)
            var p = item.P; var had = lifted.GetValueOrDefault(p.Id); var grip = p.Grip; var goes = p.ToBe;
            if(grip == had.Grip) grip = Up(grip, -had.By); if(goes is { } same && same == had.Goes) goes = Up(same, -had.By);
            p.Grip = Up(grip, up); if(goes is { } to) p.ToBe = Up(to, up); lifted[p.Id] = (p.Grip, p.ToBe, up);
        }
    }
    private static bool InHand(RpItem item) => item.P is { Placed: false, Mouth: false, Side: not null } && item.P.Worn <= 0;
    private static float Bottom(Prop p, in (SlappyProps.Pose Grip, SlappyProps.Pose? Goes, float By) had) {
        var low = Ends(p, p.Grip) - (p.Grip == had.Grip ? had.By : 0); if(p.ToBe is { } goes) low = MathF.Min(low, Ends(p, goes) - (goes == had.Goes ? had.By : 0));
        return low;
        static float Ends(Prop p, in SlappyProps.Pose at) {
            if(p.Rig.Box.Length != 6) return at.At.Y - .03f; var least = at.At.Y - .03f;   // (the hand round it too)
            foreach(var end in (ReadOnlySpan<float>)[p.Rig.Box[2], p.Rig.Box[5]]) least = MathF.Min(least, at.At.Y + Vector3.Transform((new Vector3(0, 0, end) - p.Rig.Anchor) * p.Size, at.Turn).Y);
            return least;
        }
    }
}
