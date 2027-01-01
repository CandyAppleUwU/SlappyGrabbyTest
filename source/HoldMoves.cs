using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Ape.Posing;

namespace GrabbySlappy;

/// <summary>Where two joined hands meet, moved off how they're held: both hands go together, and either of the two can move them. Whoever did last has it. A hand that's on the other one's body goes by itself.</summary>
// (Kept as whoever moved it sees it: toward the other one, up, and off to the front or the side, in arm lengths. So it's the same for both, whichever
// of them holds the other's hand and however tall they are - and for either hand: the other side of you, it's the mirror of this one)
internal sealed class HoldMoves(Settings config, Pairs pairs, Func<nint, nint> gposeOriginalOf, Action save) {
    private const float Most = 1.5f;    // (arm lengths: no arm goes further. What's in reach of both is APE's to say)
    private const float Straight = .98f; // (of an arm's length, to the wrist: as far as a moved hand goes)
    private const float Palm = .11f;     // (arm lengths: from the wrist to the middle of the palm)
    private const double Kept = 1;      // (when it was moved, for one from another day: before anything done since)
    private sealed class Told { internal readonly (Vector3 Off, double At)[] Hands = new (Vector3, double)[2]; }

    /// <summary>An arm to a spot its palm is near to.</summary>
    /// <param name="off">Where the palm goes, off that spot.</param>
    /// <param name="fingers">Which way the fingers point there.</param>
    internal readonly struct Arm(Vector3 shoulder, float length, Vector3 off, Vector3 fingers) {
        internal float Length => length;
        /// <summary>The shoulder, for the spot instead of the wrist: that's a hand's length short of it, and off to its own side.</summary>
        internal Vector3 Root => shoulder - off + fingers * (Palm * length);
        internal float Most => length * Straight;
    }

    /// <summary>One pair of joined hands, or a hand by itself.</summary>
    internal sealed class Joined(nint first) {
        private Vector3 shown, toOther = Vector3.UnitX;   // (as the first of the two sees it)
        private bool known;
        private int stepped = -9, met = -9, side;
        private Vector3 went;                              // (how far off it got, in the world, in arm lengths)
        private float arm = 1;

        internal int OthersSide { get; private set; }
        internal bool Moved => shown != default;
        internal bool Fresh => renderFrame - met is >= 0 and <= 3;

        internal void Aim(Vector3 to, int firstSide, int othersSide, bool atOnce) {
            OthersSide = othersSide;
            if(stepped == renderFrame) return;
            shown = !known || atOnce || stepped < renderFrame - 30 ? to : Vector3.Lerp(shown, to, 1 - MathF.Exp(-10 * lastDt));
            if(Vector3.DistanceSquared(shown, to) < 1e-8f) shown = to;
            (known, stepped, side) = (true, renderFrame, firstSide);
        }

        private Vector3 Off(nint me, Vector3 meToOther, float arms) {
            (toOther, arm, met) = (me == first ? meToOther : -meToOther, arms, renderFrame);
            return Out(shown, toOther, side) * arms;
        }

        /// <summary>A hand on the other one's body: moved, as far as its arm goes.</summary>
        internal Vector3 Alone(Vector3 palm, nint me, Vector3 meToOther, in Arm of) {
            var off = Off(me, meToOther, of.Length);
            var at = BodyReach.SharedPoint(palm + off, of.Root, of.Most, of.Root, of.Most, ordered: true);
            went = at - palm;   // (not moved yet: from where the arm gets to, if that's short of it)
            return Moved ? at : palm;
        }

        /// <summary>The spot they meet at: moved, and as near to that as both reach. (Till both arms are straight, as it's asked for: how they're held stops well before that)</summary>
        internal Vector3 Meet(Vector3 usual, nint me, Vector3 meToOther, in Arm a, in Arm b) {
            var off = Off(me, meToOther, (a.Length + b.Length) / 2);
            var at = Moved ? BodyReach.SharedPoint(usual + off, a.Root, a.Most, b.Root, b.Most, ordered: false) : usual;
            went = at - usual;
            return at;
        }

        /// <summary>Dragged on from where it is, as this one of them sees it.</summary>
        internal Vector3 Dragged(nint me, int mySide, Vector3 move) => In((went + move) / MathF.Max(arm, .05f), me == first ? toOther : -toOther, mySide);
    }

    private static Vector3 Aside(Vector3 toOther, int side) => Vector3.Cross(Vector3.UnitY, toOther) * (side == 0 ? 1 : -1);
    private static Vector3 Out(Vector3 off, Vector3 toOther, int side) => toOther * off.X + Vector3.UnitY * off.Y + Aside(toOther, side) * off.Z;
    private static Vector3 In(Vector3 world, Vector3 toOther, int side) => new(Vector3.Dot(world, toOther), world.Y, Vector3.Dot(world, Aside(toOther, side)));
    /// <summary>As the other one of them sees it.</summary>
    internal static Vector3 Turned(Vector3 off, int side, int otherSide) => new(-off.X, off.Y, side == otherSide ? -off.Z : off.Z);
    private static Vector3 Within(Vector3 off) => off.LengthSquared() is var l && l > Most * Most ? off * (Most / MathF.Sqrt(l)) : off;

    private readonly Dictionary<(nint First, (nint Who, int Side) Other), Joined> joined = ByAddress.Map<(nint, (nint, int)), Joined>(k => k.Item1, k => k.Item2.Item1);
    private readonly Dictionary<(nint Who, int Side), Joined> single = ByAddress.Map<(nint, int), Joined>(k => k.Item1);
    private readonly ConditionalWeakTable<RemotePlayer, Told> told = new();
    private readonly Dictionary<string, double> movedAt = new();

    private static readonly string[] ways = new string[8 * (HoldPoseData.HoldKinds.Length + 1)];
    /// <summary>What a way of holding is kept by. Joined hands: the same for either hand. One on the other's body: by whose end of it that is, and with both hands each has its own.</summary>
    internal static string Way(int kind, bool facing, int side, bool alone, bool lead) {
        var hand = alone && facing ? side : 0;
        return ways[(kind + 1) * 8 + (facing ? 4 : 0) + hand * 2 + (alone && lead ? 1 : 0)] ??= FormattableString.Invariant($"{kind}{(facing ? "f" : "s")}{hand}{(alone ? lead ? "a" : "b" : "")}");
    }

    private (Vector3 Off, double At) Mine(string key) {
        var at = movedAt.GetValueOrDefault(key);
        return config.HandMoves is { } all && all.TryGetValue(key, out var v) && v is { Length: 3 } && new Vector3(v[0], v[1], v[2]) is var off && float.IsFinite(off.LengthSquared()) ? (Within(off), Math.Max(at, Kept)) : (default, at);
    }

    private (Vector3 Off, double At) Of(nint who, int side, string way, out bool mine) {
        if(mine = SelfActor()?.Address == who || Objects.LocalPlayer?.Address == who) return Mine(way);
        var real = Client.IsGPosing ? gposeOriginalOf(who) : who;
        return pairs.For(pairs.RealOf(real) is var r and not 0 ? r : real) is { } remote && told.TryGetValue(remote, out var has) ? has.Hands[side] : default;
    }

    /// <summary>These two hands, and how far off they're wanted by now.</summary>
    /// <param name="alone">Just the first one's hand: nothing of what the other makes of theirs.</param>
    internal Joined Between(nint a, int sideA, nint b, int sideB, string way, bool alone) {
        var (offA, atA) = Of(a, sideA, way, out var mineA);
        if(alone) {
            if(!single.TryGetValue((a, sideA), out var hand)) { ByAddress.MakeRoom(single, 64, (a, sideA)); single[(a, sideA)] = hand = new(a); }
            hand.Aim(offA, sideA, sideA, atOnce: mineA && offA != default);
            return hand;
        }
        var (offB, atB) = Of(b, sideB, way, out var mineB);
        // (both from another day: the same one of them, on either's screen)
        var byA = atA != atB ? atA > atB : string.CompareOrdinal(pairs.IdentOf(a), pairs.IdentOf(b)) > 0;
        var (first, other, side, otherSide) = a < b ? (a, b, sideA, sideB) : (b, a, sideB, sideA);
        var key = (first, (other, side));
        if(!joined.TryGetValue(key, out var one)) { ByAddress.MakeRoom(joined, 64, key); joined[key] = one = new(first); }
        var off = byA ? offA : offB;
        one.Aim(byA == (a < b) ? off : Turned(off, otherSide, side), side, otherSide, atOnce: (byA ? mineA : mineB) && off != default);
        return one;
    }

    /// <summary>The joined hands this one of yours is in, drawn just now.</summary>
    internal Joined? Seen(nint me, int side) {
        if(single.TryGetValue((me, side), out var hand) && hand.Fresh) return hand;
        foreach(var (key, one) in joined) if(one.Fresh && key.First == me && key.Other.Side == side) return one;
        foreach(var (key, one) in joined) if(one.Fresh && key.Other.Who == me && one.OthersSide == side) return one;
        return null;
    }

    internal void Set(string key, Vector3 off) {
        movedAt[key] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        off = Within(off);
        if(off == default) config.HandMoves?.Remove(key); else (config.HandMoves ??= new())[key] = [off.X, off.Y, off.Z];
    }
    internal void Save() => save();

    // ---- told ("hnm"): [hand, toward you, up, aside, when] for each hand somebody has

    internal void Tell(StringBuilder text, ReadOnlySpan<string?> hands) {
        var from = text.Length;
        for(var side = 0; side < 2; side++) {
            if(hands[side] is not { } way || Mine(way) is not { At: > 0 } m) continue;
            text.Append(text.Length == from ? ",\"hnm\":[" : ",").Append(CultureInfo.InvariantCulture, $"[{side},{m.Off.X:0.###},{m.Off.Y:0.###},{m.Off.Z:0.###},{m.At:0.###}]");
        }
        if(text.Length != from) text.Append(']');
    }

    internal void Receive(RemotePlayer remote, JsonElement d) {
        told.Remove(remote);
        if(!d.Says("hnm", out var list) || list.ValueKind != JsonValueKind.Array) return;
        var (has, read) = (new Told(), 0);
        foreach(var one in list.EnumerateArray()) {
            if(++read > 2 || one.ValueKind != JsonValueKind.Array || one.GetArrayLength() != 5 || !one[0].NumInt32(out var side) || side is not (0 or 1)) continue;
            if(!one[1].NumSingle(out var x) || !one[2].NumSingle(out var y) || !one[3].NumSingle(out var z) || !one[4].NumDouble(out var at) || !float.IsFinite(x + y + z) || !double.IsFinite(at) || at <= 0) continue;
            has.Hands[side] = (Within(new(x, y, z)), at <= Kept ? Kept : remote.Holding.PickedAt(side == 0 ? "hnm0" : "hnm1", at));
        }
        told.Add(remote, has);
    }
}
