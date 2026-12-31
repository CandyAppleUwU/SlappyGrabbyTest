namespace GrabbySlappy;

/// <summary>One of the game's own loops somebody is held in for as long as something of ours has all of them, and let out of. had: the one that's ours already, 0 for none. What they give back is had from then on.</summary>
internal static unsafe class HeldLoop {
    /// <summary>Stood still, as far as the game knows: only if nothing else has them.</summary>
    internal static ushort Stands(nint who, ushort had, bool wants) {
        var c = CharacterAt(who); if(c == null) return had;
        if(had != 0 && !wants) return Still(who, had);
        if(!wants || had != 0 || c->Timeline.BaseOverride != 0) return had;
        c->Timeline.BaseOverride = LedAnimation.Idle; return LedAnimation.Idle;
    }
    internal static ushort Still(nint who, ushort had) {
        if(had == 0 || !ObjectAlive(who)) return had;
        var c = CharacterAt(who); if(c != null && c->Timeline.BaseOverride == had) c->Timeline.BaseOverride = 0;
        return 0;
    }
    /// <summary>Sat, by that one. Another one: over into that.</summary>
    internal static ushort Sits(nint who, ushort had, ushort want) {
        if(!ObjectAlive(who)) return had; var c = CharacterAt(who); if(c == null) return had;
        if(had != 0 && want != had) { if(want == 0) return Up(who, had); if(c->Timeline.BaseOverride != had) return 0; }
        if(want == 0 || had == want && c->Timeline.BaseOverride == want || had == 0 && c->Timeline.BaseOverride != 0) return had;
        c->Timeline.BaseOverride = want; c->Timeline.TimelineSequencer.PlayTimeline(want); return want;
    }
    /// <summary>Whoever's held in that one does something else over it, an emote: all of them, or from the hips up. (The loop's gone back to by itself)</summary>
    internal static bool Emotes(nint who, ushort had) {
        if(had == 0) return false; var c = CharacterAt(who); if(c == null || c->Timeline.BaseOverride != had) return false;
        var body = c->Timeline.TimelineSequencer.GetSlotTimeline(0); return body != 0 && body != had && body != LedAnimation.Idle || c->Timeline.TimelineSequencer.GetSlotTimeline(1) != 0;
    }
    /// <summary>Up from it: stood at once, not when the loop's over.</summary>
    internal static ushort Up(nint who, ushort had) {
        if(had == 0 || !ObjectAlive(who)) return had; var c = CharacterAt(who);
        if(c != null && c->Timeline.BaseOverride == had) { c->Timeline.BaseOverride = 0; if(c->Timeline.TimelineSequencer.GetSlotTimeline(0) == had) c->Timeline.TimelineSequencer.PlayTimeline(LedAnimation.Idle); }
        return 0;
    }
}
