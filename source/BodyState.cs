namespace GrabbySlappy;

/// <summary>What the game says somebody is doing with all of them: swimming, jumping, running fast, which pose they stand in.</summary>
internal static unsafe class BodyState {
    internal static bool Swims(nint who) { var c = CharacterAt(who); return c != null && c->IsSwimming; }
    internal static bool Jumps(nint who) { var c = CharacterAt(who); return c != null && c->IsJumping(); }
    /// <summary>Sprint, or the faster walk of the sanctuaries.</summary>
    internal static bool Sprints(nint who) {
        var c = CharacterAt(who); if(c == null) return false;
        var all = c->GetStatusManager(); if(all == null) return false;
        foreach(ref var s in all->Status) if(s.StatusId is 50 or 4209) return true;
        return false;
    }
    /// <summary>Which of the ways to stand Change pose has them at. Below 0: nobody's there.</summary>
    internal static int ChangePose(nint who) { var c = CharacterAt(who); return c == null ? -1 : c->EmoteController.CPoseState; }
}
