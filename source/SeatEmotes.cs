using System;
using System.Collections.Concurrent;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace GrabbySlappy;

/// <summary>Lets somebody who's held in a way of sitting do an emote: the game puts the loop they're held in over any other animation, a frame after that's begun.</summary>
internal sealed unsafe class SeatEmotes(Func<double> clock) {
    private delegate byte PlayEmoteDelegate(EmoteController* of, uint emote, void* how);
    private readonly GameHook<PlayEmoteDelegate> hook = new("an emote");
    // (asked and told on whatever thread the game begins one)
    private readonly ConcurrentDictionary<nint, ushort> held = ByAddress.Shared<ushort>();
    private readonly ConcurrentDictionary<nint, byte> begun = ByAddress.Shared<byte>();

    /// <summary>They're held in that loop now. 0: in none.</summary>
    internal void Holds(nint who, ushort loop) { if(loop != 0) held[who] = loop; else if(!held.IsEmpty) held.TryRemove(who, out _); }
    /// <summary>Whether they've begun an emote since that was last asked: they've been let out of their loop for it.</summary>
    internal bool Began(nint who) => !begun.IsEmpty && begun.TryRemove(who, out _);

    /// <summary>(Every frame) Looks for emotes for as long as somebody's held.</summary>
    internal void Step() {
        if(held.IsEmpty) { if(hook.IsOn) hook.Rest(); return; }
        var now = clock(); if(hook.Settled(now)) return;
        hook.Ready(now, static () => EmoteController.Addresses.PlayEmote.Value is var at and not 0 ? at : throw new InvalidOperationException("the game's function isn't known"), Detour);
    }

    private byte Detour(EmoteController* of, uint emote, void* how) {
        try {
            if(of != null && of->OwnerObject != null && held.TryGetValue((nint)of->OwnerObject, out var loop)) { HeldLoop.LetsGo((nint)of->OwnerObject, loop); begun[(nint)of->OwnerObject] = 1; }
        } catch(Exception ex) { Log.Warning(ex, "[seats] an emote couldn't be let through"); }
        return hook.Original is { } game ? game(of, emote, how) : (byte)0;
    }

    /// <summary>One of them isn't there any more.</summary>
    internal void Forget(nint who) { held.TryRemove(who, out _); begun.TryRemove(who, out _); }
    internal void Dispose() { held.Clear(); hook.Off(); }
}
