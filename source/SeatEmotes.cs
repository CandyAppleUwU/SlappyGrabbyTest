using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace GrabbySlappy;

/// <summary>Lets somebody who's held in a way of sitting do an emote. The game puts their base animation back over anything else as soon as it thinks they've moved, so for as long as it goes on the emote is their base animation itself.</summary>
internal sealed unsafe class SeatEmotes(Func<double> clock) {
    private delegate byte PlayEmoteDelegate(EmoteController* of, uint emote, void* how);
    private readonly GameHook<PlayEmoteDelegate> hook = new("an emote");
    private delegate byte AskEmoteDelegate(EmoteManager* of, ushort emote, void* how);
    private readonly GameHook<AskEmoteDelegate> asks = new("an emote of your own");
    // (asked and told on whatever thread the game begins one)
    private readonly ConcurrentDictionary<nint, ushort> held = ByAddress.Shared<ushort>();
    private readonly ConcurrentDictionary<nint, EmoteLoop> begun = ByAddress.Shared<EmoteLoop>();
    private readonly ConcurrentDictionary<nint, bool> changes = ByAddress.Shared<bool>();
    private const uint ChangePose = 90;                     // (the emote's number, /cpose)
    private volatile IReadOnlyDictionary<uint, EmoteLoop>? whole; private IReadOnlyDictionary<byte, EmoteLoop>? going;

    /// <summary>They're held in that now: their way of sitting, or an emote. 0: in none.</summary>
    internal void Holds(nint who, ushort loop) { if(loop != 0) held[who] = loop; else if(!held.IsEmpty) held.TryRemove(who, out _); }
    /// <summary>The emote with all of them they've begun since that was last asked. Null: none.</summary>
    internal EmoteLoop? Began(nint who) => !begun.IsEmpty && begun.TryRemove(who, out var one) ? one : null;

    /// <summary>(Every frame) A dance, or another that goes on till they stop: the game begins those by itself, never by the call above, and says so by the state they're in. was: the one it had them in when last asked.
    /// It's their base animation from then on, in place of loop. Null: nothing new.</summary>
    internal EmoteLoop? Went(nint who, ushort loop, ref byte was) {
        var now = HeldLoop.LoopOf(who); if(now == was) return null; if(now == 0 || going == null || !going.TryGetValue(now, out var one)) { was = now; return null; }
        if(!(loop == 0 ? HeldLoop.Takes(who, one.Plays) : HeldLoop.Instead(who, loop, one.Plays))) return null;   // (something else has them: asked again)
        was = now; if(LoggingOn) Log.Warning($"[seats] one that goes on: {now}, plays {one.Plays}"); return one;
    }

    /// <summary>They've asked the game for another pose since that was last asked.</summary>
    internal bool AnyChanges => !changes.IsEmpty;
    internal bool Changes(nint who) => changes.TryRemove(who, out _);

    /// <summary>(Every frame) Looks for emotes for as long as somebody's held.</summary>
    internal void Step() {
        if(held.IsEmpty) { if(hook.IsOn) hook.Rest(); if(asks.IsOn) asks.Rest(); return; }
        whole ??= EmoteLoop.All(); going ??= EmoteLoop.Going(whole);
        var now = clock(); if(!asks.Settled(now)) asks.Ready(now, static () => EmoteManager.Addresses.ExecuteEmote.Value is var at and not 0 ? at : throw new InvalidOperationException("the game's function isn't known"), Asked);
        if(hook.Settled(now)) return;
        hook.Ready(now, static () => EmoteController.Addresses.PlayEmote.Value is var at and not 0 ? at : throw new InvalidOperationException("the game's function isn't known"), Detour);
    }

    /// <summary>(The game's thread) You've asked for one: /mdance, the emote window, a hotbar. The game begins none for somebody who's held in a base animation - a dance it drops there and then, any other it only has written in the chat for everybody -,
    /// so for as long as it's asked they aren't held in any. It's begun as anywhere else then, and everybody sees it.</summary>
    private byte Asked(EmoteManager* of, ushort emote, void* how) {
        if(asks.Original is not { } game) return 0;
        nint you = 0; ushort had = 0; byte did;
        try { you = SelfActor()?.Address ?? 0; if(you != 0 && held.ContainsKey(you) && emote != ChangePose && !EmoteLoop.Settles(emote)) had = HeldLoop.Loosed(you); } catch(Exception ex) { Log.Warning(ex, "[seats] an emote of yours couldn't be let through"); }
        try { did = game(of, emote, how); } finally { HeldLoop.Again(you, had); }
        try {
            if(LoggingOn && had != 0) Log.Warning($"[seats] you've asked for emote {emote}: {(did != 0 ? "begun" : "refused")}, goes on as {HeldLoop.LoopOf(you)}");
            if(had != 0 && did != 0 && whole?.TryGetValue(emote, out var one) == true && (!one.GoesOn || HeldLoop.LoopOf(you) != 0) && HeldLoop.Instead(you, had, one.Plays)) { held[you] = one.Plays; begun[you] = one; }
        } catch(Exception ex) { Log.Warning(ex, "[seats] an emote of yours couldn't be taken up"); }
        return did;
    }

    private byte Detour(EmoteController* of, uint emote, void* how) {
        var did = hook.Original is { } game ? game(of, emote, how) : (byte)0;
        // (one that only moves their face or their arms goes over the way they sit by itself)
        try {
            if(emote == ChangePose) { if(of != null && (nint)of->OwnerObject is var sat and not 0 && held.ContainsKey(sat)) changes[sat] = true; return did; }
            if(of != null && (nint)of->OwnerObject is var who and not 0 && whole?.TryGetValue(emote, out var one) == true && held.TryGetValue(who, out var loop) && HeldLoop.Instead(who, loop, one.Plays)) { held[who] = one.Plays; begun[who] = one; }
        } catch(Exception ex) { Log.Warning(ex, "[seats] an emote couldn't be let through"); }
        return did;
    }

    /// <summary>One of them isn't there any more.</summary>
    internal void Forget(nint who) { held.TryRemove(who, out _); begun.TryRemove(who, out _); changes.TryRemove(who, out _); }
    internal void Dispose() { held.Clear(); changes.Clear(); hook.Off(); asks.Off(); }
}
