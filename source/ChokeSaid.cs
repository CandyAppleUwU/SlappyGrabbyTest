using System;
using System.Collections.Generic;
using System.Text.Json;

namespace GrabbySlappy;

/// <summary>What a pair says of being choked: whose squeezing hand they take, whose they've just refused, how much breath they've left.</summary>
internal sealed class ChokeSaid {
    internal const int Most = 16;   // (codes in a list)

    private readonly HashSet<string> takes = new(), refuses = new();
    private float breath = 1;

    internal bool Takes(string uid) => takes.Contains(uid);
    internal bool Refuses(string uid) => refuses.Contains(uid);
    /// <summary>How much breath they've left as it's seen here, 1 all of it: gone over to what they say.</summary>
    internal float Breath { get; private set; } = 1;

    internal void Step(float dt) => Breath += (breath - Breath) * (1 - MathF.Exp(-dt * 5));

    internal void Hear(JsonElement d) {
        Codes(d, "chk", takes);
        Codes(d, "chn", refuses);
        breath = Math.Clamp(Num(d, "brt", 1), 0, 1);
    }

    private static void Codes(JsonElement d, string word, HashSet<string> into) {
        into.Clear();
        if(!d.TryGetProperty(word, out var list) || list.ValueKind != JsonValueKind.Array) return;
        foreach(var one in list.EnumerateArray()) if(into.Count < Most && one.ValueKind == JsonValueKind.String && one.GetString() is { Length: > 0 and <= 32 } uid) into.Add(uid);
    }
}
