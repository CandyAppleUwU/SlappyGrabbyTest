using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace GrabbySlappy;

/// <summary>The words of the message being read, each found at once.</summary>
// (A pair's state has some thirty words, and what could be in one is asked for some hundred and eighty times. Each was looked for through all of
// them, from the last one back - two fifths of what it takes to read a message. What's found is the very same)
internal static class MessageWords {
    private const int Places = 256, Most = 128;
    private struct Place { public uint Hash; public JsonProperty Word; public bool Taken; }
    private static readonly Place[] places = new Place[Places];
    private static readonly int[] used = new int[Most];
    private static int count, at;
    private static object? message;

    // (which message an element is of, and where in it: what it's made of. Should that ever be made of something else, each word's looked for as before)
    private struct Inside { public object? Message; public int At; }
    private static Inside Of(JsonElement e) => Unsafe.As<JsonElement, Inside>(ref e);
    private static readonly bool known = Known();
    private static bool Known() {
        if(Unsafe.SizeOf<JsonElement>() != Unsafe.SizeOf<Inside>() || !RuntimeHelpers.IsReferenceOrContainsReferences<JsonElement>()) return false;
        if(typeof(JsonElement).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) is not { Length: 2 } parts || parts[0].FieldType != typeof(JsonDocument) || parts[1].FieldType != typeof(int)) return false;
        using var one = JsonDocument.Parse("{\"a\":{\"b\":1}}");
        var (outer, inner) = (Of(one.RootElement), Of(one.RootElement.GetProperty("a")));
        return ReferenceEquals(outer.Message, one) && ReferenceEquals(inner.Message, one) && outer.At == 0 && inner.At > 0;
    }

    private static uint Start => 2166136261;
    private static uint Next(uint hash, int letter) => (hash ^ (uint)letter) * 16777619;

    /// <summary>(The one thread that reads them) this one's words, till it's let go of.</summary>
    internal static Reading Read(JsonElement state) {
        Forget();
        if(!known || state.ValueKind != JsonValueKind.Object) return default;
        foreach(var word in state.EnumerateObject()) {
            var name = JsonMarshal.GetRawUtf8PropertyName(word);
            var hash = Start;
            foreach(var letter in name) { hash = Next(hash, letter); if(letter is (byte)'\\' or > 126) { Forget(); return default; } }   // (written some other way: looked for as before)
            var place = (int)(hash % Places);
            while(places[place].Taken && !(places[place].Hash == hash && JsonMarshal.GetRawUtf8PropertyName(places[place].Word).SequenceEqual(name))) place = (place + 1) % Places;
            if(!places[place].Taken) {
                if(count == Most) { Forget(); return default; }
                used[count++] = place;
            }
            places[place] = new() { Hash = hash, Word = word, Taken = true };   // (said twice: the last one counts)
        }
        (at, message) = (Of(state).At, Of(state).Message);
        return default;
    }

    private static void Forget() {
        message = null;
        for(var i = 0; i < count; i++) places[used[i]] = default;
        count = 0;
    }

    internal readonly ref struct Reading { public void Dispose() => Forget(); }

    /// <summary>What it says of that. False: nothing.</summary>
    internal static bool Says(this JsonElement state, string name, out JsonElement value) {
        var inside = Of(state);
        if(message == null || !ReferenceEquals(inside.Message, message) || inside.At != at) return state.TryGetProperty(name, out value);
        var hash = Start;
        foreach(var letter in name) hash = Next(hash, letter);
        for(var place = (int)(hash % Places); places[place].Taken; place = (place + 1) % Places)
            if(places[place].Hash == hash && places[place].Word.NameEquals(name)) { value = places[place].Word.Value; return true; }
        value = default;
        return false;
    }
}
