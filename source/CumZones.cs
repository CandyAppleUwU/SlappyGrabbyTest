using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

// It's kept by where it sits on you, not by where you are, so it can come along. A strand that partly lies on the floor and a stranger's stay behind, as when
// you walk away from them. Another world is another zone too: maybe the same city, but another game id.
/// <summary>What's on your own body, while you're on the way to another zone or world with it (Cum settings: Stays on you through zone changes).</summary>
internal sealed class CumZones(Settings config, KeptOwners keptOwners, CumEyes cumEyes) {
    private const float EyeNear = 0.04f;   // (m at rest: what may have shut that eye)

    private (uint Owner, ulong Character, CumEyes.Eyes? Eyes) me;   // (as last seen: by the time you're there none of it can be looked up)
    private readonly Vector3?[] eyesAt = new Vector3?[2];           // (at rest)
    private List<KeptPiece>? coming;
    private (float Left, float Right) shut;

    /// <summary>On the way, or there and not known yet who you are.</summary>
    internal bool Coming => coming != null;

    /// <summary>The same zone in another world: you have another game id there.</summary>
    internal bool Elsewhere() => coming == null && me.Owner != 0 && !Client.IsGPosing && Objects.LocalPlayer is { } self &&
        keptOwners.KeptOwnBody(self.Address) && keptOwners.KeptOwnerOf(self.Address) != me.Owner;

    internal void Note() {
        if(!config.CumThroughZones) { me = default; return; }
        if(coming != null || Client.IsGPosing || Objects.LocalPlayer is not { } self || !keptOwners.KeptOwnBody(self.Address)) return;
        var (owner, character) = (keptOwners.KeptOwnerOf(self.Address), LocalCharacterId());
        if(character == 0 && owner == me.Owner) character = me.Character;   // (not known just now: still you)
        me = (owner, character, cumEyes.EyesShut(self.Address));
        if(me.Eyes == null || Skin(self.Address) is not { } cloud) return;
        for(var side = 0; side < 2; side++) if(cloud.Rest.TryGetValue(EyeBones[side], out var eye)) eyesAt[side] = eye.At;
    }

    /// <summary>What's on you is taken along, before all of it is cleaned.</summary>
    internal void Leaves(KeptStore store) {
        if(!config.CumThroughZones) { StaysBehind(); return; }
        var mine = store.LandedAfter(KeptGroup.On(me.Owner), double.NegativeInfinity);
        mine.RemoveAll(static p => p.ExpireAt < double.MaxValue || p is KeptStrand s && Array.Exists(s.P, static at => at.State == 3));
        if(coming != null) { coming.AddRange(mine); return; }   // (through that zone before you were known there)
        if(mine.Count == 0) return;
        coming = mine;
        shut = me.Eyes is { } eyes ? (By(0) ? eyes.Left : 0, By(1) ? eyes.Right : 0) : default;

        bool By(int side) => eyesAt[side] is { } eye && mine.Exists(p => p is KeptBlob b ? Near(b.Anchor, eye) : Array.Exists(((KeptStrand)p).P, at => at.State == 2 && Near(at.Anchor, eye)));
        static bool Near(KeptAnchor anchor, Vector3 eye) => anchor.Known && Vector3.Distance(anchor.Rest, eye) < EyeNear;
    }

    internal void StaysBehind() => (coming, me) = (null, default);

    /// <summary>There, and known: on you again.</summary>
    internal void Arrives(KeptStore store) {
        if(coming is not { } mine || Objects.LocalPlayer is not { } self || !keptOwners.KeptOwnBody(self.Address) || LocalCharacterId() is not (not 0 and var character)) return;
        coming = null;
        if(character != me.Character) return;   // (somebody else logged in)
        var owner = keptOwners.KeptOwnerOf(self.Address);
        var key = KeptGroup.On(owner);
        mine.AddRange(store.LandedAfter(key, double.NegativeInfinity));   // (landed on you there already: the newest)
        store.TakeGroup(key);
        foreach(var piece in mine) store.Add(key, owner, self.Position, piece);
        if(me.Eyes is { } eyes && shut != default) cumEyes.StillShut(self.Address, eyes with { Left = shut.Left, Right = shut.Right });
        Log.Event("kept", $"another zone: {mine.Count} on you there");
    }
}
