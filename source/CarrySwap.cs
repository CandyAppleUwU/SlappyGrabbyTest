using System;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace GrabbySlappy;

/// <summary>Who carries whom, turned round: asked with a click of either, done by whoever's carried taking the other up.</summary>
// Told as "cyw": [whom it's for, how many of them you've asked for]. From whoever carries: their own click is their yes to being carried. From
// whoever's carried: it's the other one that would be carried, so they're asked as for any carry, and their plugin then sends its own.
internal sealed class CarrySwap(Carrying carrying, Pairs pairs, Consents consents) {
    private const double Pause = 1, Answers = 5, Asks = 30;   // (s: between two clicks, for their plugin to do it, for them to say yes)
    private sealed class Heard { internal int Count = -1; internal double AskedAt = -Asks; }
    private readonly ConditionalWeakTable<RemotePlayer, Heard> heard = new();
    private string uid = string.Empty, ident = string.Empty;   // (whom you've asked, and their character)
    private bool carried;                                       // (...as the one who's carried)
    private double askedAt = -Asks, toldTill;
    private int count;

    private static double Now => clock.Elapsed.TotalSeconds;
    internal bool Waiting => uid.Length > 0;

    /// <summary>Whether it can be turned round with them: a pair, and the carry's agreed.</summary>
    internal bool Can(nint who) => pairs.For(who) is { } remote && (carrying.CarriesMe(remote) || carrying.ICarry(remote));

    internal void Ask(nint who) {
        if(pairs.For(who) is not { } remote || !Can(who) || Now - askedAt < Pause || pairs.IdentOf(who) is not { Length: > 0 } them) return;
        (uid, ident, askedAt, toldTill, carried) = (remote.Uid, them, Now, Now + Answers, carrying.CarriesMe(remote));
        if(carried) toldTill = Now + Asks;
        count++;
        if(carried) Say($"[Slappy & Grabby] Asked {pairs.NameOf(who)} to let you carry them.");
    }

    /// <summary>(Every frame, before it's seen who carries whom)</summary>
    internal void Step() {
        foreach(var remote in pairs.All) {
            if(remote.Owner == 0 || !heard.TryGetValue(remote, out var one) || Now - one.AskedAt >= Asks) continue;
            // (one you carry wants to carry you: your yes to that, as to anybody's)
            if(!carrying.ICarry(remote) || consents.CarryToldNo(remote.Uid, DateTime.UtcNow)) one.AskedAt = -Asks;
            else if(consents.CarryAccepted(remote.Uid)) { one.AskedAt = -Asks; askedAt = -Asks; Ask(remote.Owner); }
            else carrying.AskToo(remote.Uid);
        }
        if(uid.Length == 0) return;
        if(!pairs.ByCode.TryGetValue(uid, out var other) || other.Owner == 0) { Done(); return; }
        if(!carried && carrying.CarryInvolves(other.Owner) && other.Carry.Has(Presence.MyIdent())) {
            // (they've taken you up)
            consents.AgreeToCarry(uid);
            carrying.PutDown(other.Owner);
            Done();
        } else if(!Can(other.Owner)) Done();
        else if(Now - askedAt > (carried ? Asks : Answers)) {
            Say(carried ? $"[Slappy & Grabby] {pairs.NameOf(other.Owner)} hasn't said yes to being carried." : $"[Slappy & Grabby] {pairs.NameOf(other.Owner)} can't swap. They may need the newest version.");
            Done();
        }
    }
    private void Done() => uid = string.Empty;

    // (said a little longer than it takes them: a state of yours that's lost is followed by another)
    internal string State() => ident.Length > 0 && Now < toldTill ? $",\"cyw\":[\"{ident}\",{count}]" : string.Empty;

    internal void Receive(RemotePlayer remote, JsonElement d) {
        if(!d.Says("cyw", out var said) || said.ValueKind != JsonValueKind.Array || said.GetArrayLength() != 2 || said[0].ValueKind != JsonValueKind.String || !said[1].NumInt32(out var nth)) return;
        var one = heard.GetOrCreateValue(remote);
        if(nth == one.Count || said[0].GetString() != Presence.MyIdent()) return;
        one.Count = nth;
        if(remote.Owner == 0) return;
        if(carrying.CarriesMe(remote)) { if(carrying.TakeUp(remote)) Done(); }
        else if(carrying.ICarry(remote) && !(Waiting && uid == remote.Uid)) one.AskedAt = Now;
    }
}
