using System;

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
    /// <summary>Turned that way (radians) at once, as if they'd stopped so: off something that had all of them.</summary>
    internal static void Faces(nint who, float yaw) {
        var c = CharacterAt(who); if(c == null || !float.IsFinite(yaw)) return; yaw = MathF.IEEERemainder(yaw, MathF.Tau);
        if(FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject.Addresses.SetRotation.Value != 0) c->SetRotation(yaw); else c->Rotation = yaw;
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
    /// <summary>Something else in place of the one they're held in, begun already or not. False: they aren't held in that any more.</summary>
    internal static bool Instead(nint who, ushort had, ushort now) { var c = CharacterAt(who); if(c == null || had == 0 || c->Timeline.BaseOverride != had) return false; c->Timeline.BaseOverride = now; return true; }
    /// <summary>...back in the way they sit (home), with that one over it: the game plays it on the part of them it's made for. Begun already: it goes on. False: they aren't held in had any more.</summary>
    internal static bool Over(nint who, ushort had, ushort home, in EmoteLoop does) {
        var c = CharacterAt(who); if(c == null || had == 0 || home == 0 || c->Timeline.BaseOverride != had) return false; c->Timeline.BaseOverride = home; ref var plays = ref c->Timeline.TimelineSequencer;
        if(plays.GetSlotTimeline(0) != home) plays.PlayTimeline(home); if(plays.GetSlotTimeline(does.Part) != does.Plays) plays.PlayTimeline(does.Plays); return true;
    }
    /// <summary>What the game plays on that part of them (EmoteSat). 0: nothing.</summary>
    internal static ushort On(nint who, byte part) { var c = CharacterAt(who); return c == null ? (ushort)0 : c->Timeline.TimelineSequencer.GetSlotTimeline(part); }
    /// <summary>Held in that, if nothing has them.</summary>
    internal static bool Takes(nint who, ushort one) { var c = CharacterAt(who); if(c == null || one == 0 || c->Timeline.BaseOverride != 0) return false; c->Timeline.BaseOverride = one; return true; }
    /// <summary>That once, over whatever they're held in: they're back in it by themselves after.</summary>
    internal static void Once(nint who, ushort one) { if(one == 0 || !ObjectAlive(who)) return; var c = CharacterAt(who); if(c != null) c->Timeline.TimelineSequencer.PlayTimeline(one); }
    /// <summary>They're still in that: played, if something else is. False: something else has them.</summary>
    internal static bool Keeps(nint who, ushort one) {
        var c = CharacterAt(who); if(c == null || c->Timeline.BaseOverride != one) return false;
        if(c->Timeline.TimelineSequencer.GetSlotTimeline(0) != one) c->Timeline.TimelineSequencer.PlayTimeline(one); return true;
    }
    /// <summary>How far what's played on all of them has got, and whether the game has them in an emote that goes on.</summary>
    internal static (float At, bool InLoop) Gets(nint who) {
        var c = CharacterAt(who); if(c == null) return default; var plays = c->Timeline.TimelineSequencer.GetSchedulerTimeline(0);
        return (plays == null ? 0 : plays->CurrentTimestamp, c->Mode == FFXIVClientStructs.FFXIV.Client.Game.Character.CharacterModes.EmoteLoop);
    }
    /// <summary>What the game plays on all of them; on them from the hips up. 0: nothing.</summary>
    internal static (ushort All, ushort Upper) Plays(nint who) { var c = CharacterAt(who); return c == null ? default : (c->Timeline.TimelineSequencer.GetSlotTimeline(0), c->Timeline.TimelineSequencer.GetSlotTimeline(1)); }
    /// <summary>Which going-on emote the game has them in, by its row of EmoteMode. 0: none.</summary>
    internal static byte LoopOf(nint who) { var c = CharacterAt(who); return c != null && c->Mode == FFXIVClientStructs.FFXIV.Client.Game.Character.CharacterModes.EmoteLoop ? c->ModeParam : (byte)0; }
    /// <summary>Held in nothing for as long as the game's asked something, and in what they were after that, if it hasn't put them in another. What it was: 0 for nothing.</summary>
    internal static ushort Loosed(nint who) { var c = CharacterAt(who); if(c == null) return 0; var had = c->Timeline.BaseOverride; c->Timeline.BaseOverride = 0; return had; }
    internal static void Again(nint who, ushort had) { var c = CharacterAt(who); if(c != null && had != 0 && c->Timeline.BaseOverride == 0) c->Timeline.BaseOverride = had; }
    /// <summary>What they're held in, by whoever. 0: nothing.</summary>
    internal static ushort KeptIn(nint who) { var c = CharacterAt(who); return c == null ? (ushort)0 : c->Timeline.BaseOverride; }
    /// <summary>Up from it: stood at once, not when the loop's over.</summary>
    internal static ushort Up(nint who, ushort had) {
        if(had == 0 || !ObjectAlive(who)) return had; var c = CharacterAt(who);
        if(c != null && c->Timeline.BaseOverride == had) { c->Timeline.BaseOverride = 0; if(c->Timeline.TimelineSequencer.GetSlotTimeline(0) == had) c->Timeline.TimelineSequencer.PlayTimeline(LedAnimation.Idle); }
        return 0;
    }
}
