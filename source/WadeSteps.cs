using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>The steps of whoever walks about in a pool: the game has them on the ground under it, so it's told there's shallow water there, as wherever it has some. Theirs back once they're out.</summary>
internal sealed unsafe class WadeSteps(Func<string> version) {
    private const uint Shallow = 0x3C0D;                    // (what's under who stands in the game's own: FloorWords)
    private readonly Dictionary<nint, (uint Ground, uint High, uint Wet)> had = ByAddress.Map<(uint, uint, uint)>();

    /// <summary>water: how high it stands (the world's).</summary>
    internal void In(nint who, float water) {
        if(!FloorWords.Known(version) || !ObjectAlive(who)) return; var (a, b, c) = FloorWords.At(who); uint* ground = (uint*)a, high = (uint*)b, wet = (uint*)c;
        if(*ground != Shallow) had[who] = (*ground, *high, *wet); else if(!had.ContainsKey(who)) return;   // (in the game's own already)
        *ground = Shallow; *(float*)high = water; *wet = 1;
    }
    internal void Out(nint who) {
        if(!had.Remove(who, out var was) || !ObjectAlive(who)) return; var (a, b, c) = FloorWords.At(who); uint* ground = (uint*)a, high = (uint*)b, wet = (uint*)c; if(*ground == Shallow) (*ground, *high, *wet) = was;
    }
    internal void Off() { if(had.Count == 0) return; foreach(var who in new List<nint>(had.Keys)) Out(who); }
}
