using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using GrabbySlappy;

// A message's words found at once (source/MessageWords.cs): always what JsonElement finds by itself, whatever is in the message.
internal static class Program {
    private static int bad;
    private static void Check(bool good, string what) { if(good) return; if(bad++ < 10) Console.WriteLine("BAD  " + what); }

    private static int Main() {
        var random = new Random(3); var words = Enumerable.Range(0, 400).Select(i => new string(Enumerable.Range(0, 1 + random.Next(5)).Select(_ => (char)('a' + random.Next(26))).ToArray())).Distinct().ToArray(); var asked = 0;
        string Value(int deep) => random.Next(6) switch { 0 => "1", 1 => "\"x\"", 2 => "[1,2,3]", 3 when deep < 2 => One(random.Next(5), deep + 1, false), 4 => "null", _ => random.NextDouble().ToString(System.Globalization.CultureInfo.InvariantCulture) };
        string One(int many, int deep, bool odd) { var t = new StringBuilder("{"); for(var i = 0; i < many; i++) { var name = words[random.Next(words.Length)]; if(odd && random.Next(12) == 0) name = random.Next(3) switch { 0 => "\\u0061b", 1 => "é", _ => "a\\\"b" }; t.Append(i > 0 ? "," : "").Append('"').Append(name).Append("\":").Append(Value(deep)); } return t.Append('}').ToString(); }
        for(var round = 0; round < 4000; round++) {
            var text = "{\"t\":\"state\",\"d\":" + One(round % 50 == 7 ? 150 : random.Next(60), 0, round % 3 == 0) + "}"; using var doc = JsonDocument.Parse(text); using var other = JsonDocument.Parse(text); var d = doc.RootElement.GetProperty("d"); var same = other.RootElement.GetProperty("d");
            void Ask(string when) { foreach(var (e, which) in new[] { (d, "it"), (same, "the same in another message"), (doc.RootElement, "what it's in") }) foreach(var word in words.Append("ab").Append("é").Append("a\"b").Append("")) { asked++; var found = e.Says(word, out var a); var has = e.TryGetProperty(word, out var b); Check(found == has && (!found || a.GetRawText() == b.GetRawText()), $"{when}, {which}: {word}"); } }
            if(round % 10 == 0) Ask("nobody's reading"); using(MessageWords.Read(d)) { Ask("reading"); foreach(var inner in d.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Object).Take(2)) foreach(var word in words.Take(40)) { var found = inner.Value.Says(word, out var a); var has = inner.Value.TryGetProperty(word, out var b); Check(found == has && (!found || a.GetRawText() == b.GetRawText()), "inside it: " + word); } } if(round % 10 == 0) Ask("read");
        }
        using(MessageWords.Read(default)) Check(true, "");
        Console.WriteLine(bad == 0 ? $"all ok ({asked} asked)" : $"{bad} bad"); return bad;
    }
}
