using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using FFXIVClientStructs.Havok.Animation.Rig;

namespace GrabbySlappy;

/// <summary>The hand a leash is held in, moved off where the animation has it, and its elbow: yours in your settings, a pair's as they say.</summary>
internal sealed class LeashHands(Settings config, Pairs pairs, List<LeashLine> lines, Action save) {
    private readonly Dictionary<(nint Who, int Side), MovedLimb> limbs = ByAddress.Map<(nint, int), MovedLimb>(k => k.Item1);
    private readonly ConditionalWeakTable<RemotePlayer, SignEditData[]> told = new();
    private bool dirty;

    internal SignEditData Kept(int side) => config.LeashHands is { } all && all.TryGetValue(side == 0 ? "l" : "r", out var kept) && SignEditRead(kept) is { } e ? e : SignEditData.None;
    internal void Set(int side, SignEditData edit) {
        if(SignEditClamp(edit) is not { } e) return;
        var key = side == 0 ? "l" : "r";
        if(e.Nothing) config.LeashHands?.Remove(key); else (config.LeashHands ??= new())[key] = SignEditKept(e);
        dirty = true;
    }
    /// <summary>(Nothing in hand any more) what was dragged is saved.</summary>
    internal void Settle() { if(!dirty) return; dirty = false; save(); }
    internal bool Any => config.LeashHands is { Count: > 0 };
    internal void Reset() { config.LeashHands?.Clear(); save(); }

    private static bool IsMe(nint who) => SelfActor()?.Address == who;
    private SignEditData Of(nint who, int side) => IsMe(who) ? Kept(side) : pairs.For(who) is { } remote && told.TryGetValue(remote, out var has) ? has[side] : SignEditData.None;

    /// <summary>That hand of yours as it was last posed, holding a leash: for its handle.</summary>
    internal MovedLimb? Mine(nint me, int side) => limbs.TryGetValue((me, side), out var limb) && limb.Fresh ? limb : null;
    /// <summary>Something of theirs is moved, or on its way back.</summary>
    internal bool Moves(nint who, int side) => !Of(who, side).Nothing || limbs.TryGetValue((who, side), out var limb) && limb.Moved;

    /// <summary>(The bone update, the arm as the leash has it)</summary>
    internal unsafe void Pose(nint who, Body body, hkaPose* pose, int side, HashSet<int> touched) {
        var (key, want, mine) = ((who, side), Of(who, side), IsMe(who));
        if(!limbs.TryGetValue(key, out var limb)) {
            if(want.Nothing && !mine) return;
            ByAddress.MakeRoom(limbs, 64, key);
            limbs[key] = limb = new();
        }
        limb.Pose(body, pose, side, false, want, mine, 1, touched);
    }

    // ---- told ("lhe"): [hand, move, turn, swing], while a leash is in it

    private bool Holds(int side) { foreach(var line in lines) if(line.Side == side) return true; return false; }

    internal string State() {
        if(config.LeashHands is not { Count: > 0 } || lines.Count == 0) return string.Empty;
        StringBuilder? text = null;
        for(var side = 0; side < 2; side++) {
            var e = Kept(side);
            if(e.Nothing || !Holds(side)) continue;
            (text = (text ?? new StringBuilder(",\"lhe\":[")).Append(text == null ? "[" : ",[")).Append(side);
            foreach(var v in (ReadOnlySpan<float>)[e.Move.X, e.Move.Y, e.Move.Z, e.Turn.X, e.Turn.Y, e.Turn.Z, e.Turn.W, e.Swing]) text.Append(',').Append(v.ToString("0.####", CultureInfo.InvariantCulture));
            text.Append(']');
        }
        return text?.Append(']').ToString() ?? string.Empty;
    }

    internal void Receive(RemotePlayer remote, JsonElement d) {
        told.Remove(remote);
        if(!d.Says("lhe", out var list) || list.ValueKind != JsonValueKind.Array) return;
        SignEditData[] has = [SignEditData.None, SignEditData.None];
        var read = 0;
        foreach(var one in list.EnumerateArray()) {
            if(++read > 2 || one.ValueKind != JsonValueKind.Array || one.GetArrayLength() != 9 || !one[0].NumInt32(out var side) || side is not (0 or 1)) continue;
            var v = new float[11];
            var ok = one[8].NumSingle(out v[10]);
            for(var i = 0; i < 7; i++) ok &= one[i + 1].NumSingle(out v[i]);
            if(ok && SignEditRead(v) is { } e) has[side] = e;
        }
        told.Add(remote, has);
    }
}
