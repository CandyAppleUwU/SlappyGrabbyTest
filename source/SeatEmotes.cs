using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace GrabbySlappy;

/// <summary>Lets somebody who's held in a way of sitting do an emote. The game puts their base animation back over anything else as soon as it thinks they've moved, so for as long as it goes on the emote is their base animation itself.</summary>
internal sealed unsafe class SeatEmotes(Func<double> clock) {
    private delegate byte PlayEmoteDelegate(EmoteController* of, uint emote, void* how);
    private readonly GameHook<PlayEmoteDelegate> hook = new("an emote");
    // (asked and told on whatever thread the game begins one)
    private readonly ConcurrentDictionary<nint, ushort> held = ByAddress.Shared<ushort>();
    private readonly ConcurrentDictionary<nint, EmoteLoop> begun = ByAddress.Shared<EmoteLoop>();
    private readonly ConcurrentDictionary<nint, bool> changes = ByAddress.Shared<bool>();
    private const uint ChangePose = 90;                     // (the emote's number, /cpose)
    private volatile IReadOnlyDictionary<uint, EmoteLoop>? whole;

    /// <summary>They're held in that now: their way of sitting, or an emote. 0: in none.</summary>
    internal void Holds(nint who, ushort loop) { if(loop != 0) held[who] = loop; else if(!held.IsEmpty) held.TryRemove(who, out _); }
    /// <summary>The emote with all of them they've begun since that was last asked. Null: none.</summary>
    internal EmoteLoop? Began(nint who) => !begun.IsEmpty && begun.TryRemove(who, out var one) ? one : null;

    /// <summary>They've asked the game for another pose since that was last asked.</summary>
    internal bool AnyChanges => !changes.IsEmpty;
    internal bool Changes(nint who) => changes.TryRemove(who, out _);

    /// <summary>(Every frame) Looks for emotes for as long as somebody's held.</summary>
    internal void Step() {
        if(held.IsEmpty) { if(hook.IsOn) hook.Rest(); return; }
        whole ??= EmoteLoop.All();
        var now = clock(); if(hook.Settled(now)) return;
        hook.Ready(now, static () => EmoteController.Addresses.PlayEmote.Value is var at and not 0 ? at : throw new InvalidOperationException("the game's function isn't known"), Detour);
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
    internal void Dispose() { held.Clear(); changes.Clear(); hook.Off(); }
}
