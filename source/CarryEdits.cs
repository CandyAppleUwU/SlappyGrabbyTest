using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace GrabbySlappy;

/// <summary>What everybody in a carry has made of their own hands and feet in it: yours by the way of carrying, in your settings; a pair's as they say.</summary>
internal sealed class CarryEdits(Settings config, Scene scene, Pairs pairs, Func<nint, bool> localOne, Action save) {
    /// <summary>Which end of a carry somebody is: carried, carrying, or carried by you and nobody's own (an NPC, a copy).</summary>
    internal enum Role { Carried, Carrier, Yours }
    /// <summary>The hands, then the feet: left, right.</summary>
    internal const int Parts = 4;
    private const int Told = 2 * Parts, Each = 12;
    private static readonly string[] keys = new string[CarryData.Poses.Length * 3 * Parts];
    private readonly ConditionalWeakTable<RemotePlayer, CarryLimbsTold> told = new();
    private bool dirty;

    private static string Key(int kind, Role role, int part) {
        var at = (kind * 3 + (int)role) * Parts + part;
        return keys[at] ??= FormattableString.Invariant($"{kind}:{(int)role * Parts + part}");
    }

    /// <summary>Whose they are to move on this screen. Null: somebody else's.</summary>
    internal Role? Mine(in CarryPair c, bool carrier) {
        var me = SelfActor()?.Address ?? 0;
        if(me == 0) return null;
        if((carrier ? c.Carrier : c.Carried) == me) return carrier ? Role.Carrier : Role.Carried;
        return !carrier && c.Carrier == me && (localOne(c.Carried) || pairs.For(c.Carried) == null) ? Role.Yours : null;
    }

    internal SignEditData Of(in CarryPair c, bool carrier, int part) {
        if(Mine(c, carrier) is { } role) return Kept(c.Kind, role, part);
        return pairs.For(carrier ? c.Carrier : c.Carried) is { } remote && told.TryGetValue(remote, out var its) && its.Kind == c.Kind ? its.Edits[(carrier ? Parts : 0) + part] : SignEditData.None;
    }

    private SignEditData Kept(int kind, Role role, int part) =>
        config.CarryLimbs is { } all && all.TryGetValue(Key(kind, role, part), out var kept) && SignEditRead(kept) is { } e ? e : SignEditData.None;

    internal void Set(int kind, Role role, int part, SignEditData edit) {
        if(SignEditClamp(edit) is not { } e) return;
        config.CarryLimbs ??= new();
        if(e.Nothing) config.CarryLimbs.Remove(Key(kind, role, part)); else config.CarryLimbs[Key(kind, role, part)] = SignEditKept(e);
        dirty = true;
    }

    internal bool Any(int kind, Role role) {
        if(config.CarryLimbs is { Count: > 0 } all) for(var part = 0; part < Parts; part++) if(all.ContainsKey(Key(kind, role, part))) return true;
        return false;
    }
    internal void Reset(int kind, Role role) {
        for(var part = 0; part < Parts; part++) config.CarryLimbs?.Remove(Key(kind, role, part));
        save();
    }
    /// <summary>(Nothing in hand any more) what was dragged is saved.</summary>
    internal void Settle() { if(!dirty) return; dirty = false; save(); }

    // ---- told ("cyl"): [way of carrying, part, move, turn, swing], as long as you're in one

    internal string State() {
        StringBuilder? text = null;
        var me = SelfActor()?.Address ?? 0;
        if(me == 0 || config.CarryLimbs is not { Count: > 0 }) return string.Empty;
        foreach(var c in scene.Carries) {
            var carrier = c.Carrier == me;
            if(!carrier && c.Carried != me) continue;
            for(var part = 0; part < Parts; part++) {
                var e = Kept(c.Kind, carrier ? Role.Carrier : Role.Carried, part);
                if(e.Nothing) continue;
                text = (text ?? new StringBuilder(",\"cyl\":[")).Append(text == null ? "[" : ",[").Append(c.Kind).Append(',').Append((carrier ? Parts : 0) + part);
                foreach(var v in (ReadOnlySpan<float>)[e.Move.X, e.Move.Y, e.Move.Z, e.Turn.X, e.Turn.Y, e.Turn.Z, e.Turn.W, e.Swing]) text.Append(',').Append(v.ToString("0.####", CultureInfo.InvariantCulture));
                text.Append(']');
            }
            if(carrier) break;   // (the first one they carry has their arms)
        }
        return text?.Append(']').ToString() ?? string.Empty;
    }

    internal void Receive(RemotePlayer remote, JsonElement d) {
        told.Remove(remote);
        if(!d.Says("cyl", out var list) || list.ValueKind != JsonValueKind.Array) return;
        var edits = new SignEditData[Told];
        Array.Fill(edits, SignEditData.None);
        var (kind, read) = (-1, 0);
        foreach(var one in list.EnumerateArray()) {
            if(++read > Each || one.ValueKind != JsonValueKind.Array || one.GetArrayLength() != 10 || !one[0].NumInt32(out var of) || !one[1].NumInt32(out var part) || part is < 0 or >= Told || of < 0 || of >= CarryData.Poses.Length) continue;
            var v = new float[11];
            var ok = true;
            for(var i = 0; i < 7; i++) ok &= one[i + 2].NumSingle(out v[i]);
            if(!(ok && one[9].NumSingle(out v[10])) || SignEditRead(v) is not { } e) continue;
            (kind, edits[part]) = (of, e);
        }
        if(kind >= 0) told.Add(remote, new(kind, edits));
    }
}

/// <summary>A pair's hands and feet in the carry they're in, as they told them: which way of carrying that was for.</summary>
internal sealed record CarryLimbsTold(int Kind, SignEditData[] Edits);
