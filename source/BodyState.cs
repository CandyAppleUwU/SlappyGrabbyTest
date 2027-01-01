using System.Numerics;

namespace GrabbySlappy;

/// <summary>What the game says somebody is doing with all of them: swimming, jumping, running fast, stood in high shoes.</summary>
internal static unsafe class BodyState {
    /// <summary>Whoever we've put up on a prop's floor (PropFloors), and how far: that's none of their shoes' doing.</summary>
    internal static System.Collections.Generic.Dictionary<nint, float> Raised { get; } = ByAddress.Map<float>();
    /// <summary>How high they're drawn over where they stand, metres: what a heels plugin does for their shoes. More than shoes do: somebody put up on something, that's none.</summary>
    internal static float Lift(nint who) {
        var lift = Off(who).Y; return lift is > .002f and <= .2f ? lift : 0;
    }
    /// <summary>...and all of it, to any side: as that plugin lets them move themselves about.</summary>
    internal static Vector3 Off(nint who) {
        if(who == 0 || !Presence.Has(who)) return default; var at = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)who; if(at->DrawObject == null) return default;
        var off = new Vector3(at->DrawObject->Object.Position.X - at->Position.X, at->DrawObject->Object.Position.Y - at->Position.Y - (Raised.TryGetValue(who, out var up) ? up : 0), at->DrawObject->Object.Position.Z - at->Position.Z);
        return float.IsFinite(off.LengthSquared()) && off.LengthSquared() < 4 ? off : default;
    }
    internal static bool Swims(nint who) { var c = CharacterAt(who); return c != null && c->IsSwimming; }
    internal static bool Jumps(nint who) { var c = CharacterAt(who); return c != null && c->IsJumping(); }
    /// <summary>How wet they're drawn whatever the weather: somebody else's plugin may have set that. NaN: they aren't drawn.</summary>
    internal static float Soaked(nint who) => Drawn(who) is var body && body != null ? body->ForcedWetness : float.NaN;
    /// <summary>So wet, as the game draws rain and sea on them.</summary>
    internal static void Soak(nint who, float much) { var body = Drawn(who); if(body != null) body->ForcedWetness = much; }
    private static FFXIVClientStructs.FFXIV.Client.Graphics.Scene.CharacterBase* Drawn(nint who) {
        var c = CharacterAt(who); if(c == null || c->DrawObject == null || c->DrawObject->GetObjectType() != FFXIVClientStructs.FFXIV.Client.Graphics.Scene.ObjectType.CharacterBase) return null;
        return (FFXIVClientStructs.FFXIV.Client.Graphics.Scene.CharacterBase*)c->DrawObject;
    }
    /// <summary>Sprint, or the faster walk of the sanctuaries.</summary>
    internal static bool Sprints(nint who) {
        var c = CharacterAt(who); if(c == null) return false;
        var all = c->GetStatusManager(); if(all == null) return false;
        foreach(ref var s in all->Status) if(s.StatusId is 50 or 4209) return true;
        return false;
    }
}
