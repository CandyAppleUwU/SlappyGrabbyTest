namespace GrabbySlappy;

/// <summary>What the game says somebody is doing with all of them: swimming, jumping, running fast, stood in high shoes.</summary>
internal static unsafe class BodyState {
    /// <summary>How high they're drawn over where they stand, metres: what a heels plugin does for their shoes. More than shoes do: somebody put up on something, that's none.</summary>
    internal static float Lift(nint who) {
        if(who == 0 || !Presence.Has(who)) return 0; var at = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)who; if(at->DrawObject == null) return 0;
        var lift = at->DrawObject->Object.Position.Y - at->Position.Y; return float.IsFinite(lift) && lift is > .002f and <= .2f ? lift : 0;
    }
    internal static bool Swims(nint who) { var c = CharacterAt(who); return c != null && c->IsSwimming; }
    internal static bool Jumps(nint who) { var c = CharacterAt(who); return c != null && c->IsJumping(); }
    /// <summary>Sprint, or the faster walk of the sanctuaries.</summary>
    internal static bool Sprints(nint who) {
        var c = CharacterAt(who); if(c == null) return false;
        var all = c->GetStatusManager(); if(all == null) return false;
        foreach(ref var s in all->Status) if(s.StatusId is 50 or 4209) return true;
        return false;
    }
}
