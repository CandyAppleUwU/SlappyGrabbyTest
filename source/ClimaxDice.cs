using System;

namespace GrabbySlappy;

/// <summary>What a climax's shots are rolled with: the same on every screen that shows it, so they go about where they do on the shooter's own.</summary>
internal static class ClimaxDice {
    private const int Numbered = 1_000_000;   // (lower: an older version's, which counts from 1 and rolls its own)

    /// <summary>Your next climax's number. From anywhere: pairs who come later get it too, it shouldn't say when it was.</summary>
    internal static int Next(int last) => last is >= Numbered and < int.MaxValue ? last + 1 : Random.Shared.Next(Numbered, int.MaxValue / 2);

    /// <summary>Another climax than the last one heard of: lower too, if their plugin started anew.</summary>
    internal static bool Another(int number, int last) => number > last || number >= Numbered && number != last;

    /// <summary>One throb's dice.</summary>
    /// <param name="who">Whose, by their game id: two may have the same number.</param>
    internal static Random Of(int climax, int throb, uint who) {
        if(climax < Numbered) return new Random();
        // (seeds next to each other roll alike)
        var seed = unchecked((uint)climax * 31 + (uint)throb + who * 0x9E3779B1);
        seed = unchecked((seed ^ seed >> 16) * 0x45D9F3B);
        seed = unchecked((seed ^ seed >> 16) * 0x45D9F3B);
        return new Random((int)(seed ^ seed >> 16));
    }
}
