using System;

namespace GrabbySlappy;

/// <summary>Somebody's two hands and what each of them has. The same two slots follow an actor into the list of hands to pose.</summary>
internal sealed class HandSlots {
    private readonly HandHold?[] items = new HandHold?[2];
    internal int PairDetail { get; set; }   // (decided before the first hand reaches)
    internal HandHold? this[int side] => items[side];
    internal int Length => items.Length;
    public ReadOnlySpan<HandHold?>.Enumerator GetEnumerator() => ((ReadOnlySpan<HandHold?>)items).GetEnumerator();
    internal bool Exists(Predicate<HandHold?> match) => Array.Exists(items, match);

    /// <summary>Pose the supporting arm first, so the second hand sees its skin where it will be drawn.</summary>
    internal static bool RightFirst(nint actor, HandHold? left, HandHold? right) {
        if(left == null || right == null) return false;
        if(OnArm(left, 1)) return true;
        if(OnArm(right, 0)) return false;
        // For two ordinary touches the earlier hand stays under the later one, in either placement order.
        return left.Zone == ZoneDef.SkinZone && right.Zone == ZoneDef.SkinZone && left.Actor == right.Actor &&
            !left.Slap && !right.Slap && !left.Pat && !right.Pat && right.PlacedAt < left.PlacedAt;

        bool OnArm(HandHold hold, int side) => !hold.Releasing && hold.Actor == actor && hold.Zone == ZoneDef.SkinZone &&
            hold.Spot.ClickedCloud is { } cloud && (uint)hold.Spot.ClickedVertex < (uint)cloud.Vertices.Count &&
            Sided.ArmOrHandSide(cloud.Vertices[hold.Spot.ClickedVertex].PartBone) == side;
    }

    internal void Take(int side, HandHold? hold) => items[side] = hold;
    internal void Drop(int side) => items[side] = null;
    internal void Clear() => items[0] = items[1] = null;

    internal void CopyFrom(HandSlots other) => other.items.CopyTo(items, 0);
    internal HandSlots Copy() {
        var copy = new HandSlots();
        copy.CopyFrom(this);
        return copy;
    }
}
