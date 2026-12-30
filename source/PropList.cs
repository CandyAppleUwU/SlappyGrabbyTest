using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SlappyProps;

/// <summary>One prop's files, as this version wants them.</summary>
/// <param name="Id">Out of what's in them (PropPiece.cs).</param>
/// <param name="Size">Packed: what's downloaded.</param>
/// <param name="Loose">Unpacked, all of them together.</param>
/// <param name="Sha">What the packed one hashes to.</param>
internal sealed record PropListed(string Type, string Id, long Size, long Loose, string Sha) {
    internal string Name { get; } = $"{Type}_{Id}";
    internal string File => Name + ".prop";
}

/// <summary>Which props' files this version of the plugin wants. It comes with the plugin, so whatever's downloaded is held against what the plugin came with.</summary>
internal sealed class PropList {
    private const string First = "slappy props 1";
    private const long Biggest = 64 << 20, BiggestLoose = 512 << 20;   // (one prop: far more than any has)

    private readonly Dictionary<string, int> at = new(StringComparer.Ordinal);

    /// <summary>The release they're in.</summary>
    internal string Release { get; }
    internal IReadOnlyList<PropListed> All { get; }

    internal PropList(string release, IEnumerable<PropListed> all) {
        (Release, All) = (release, all.OrderBy(p => p.Type, StringComparer.Ordinal).ToArray());
        if(!Regex.IsMatch(release, @"\A[a-z0-9-]{1,40}\z")) throw new InvalidDataException($"not a release: {release}");
        for(var i = 0; i < All.Count; i++) {
            var p = All[i];
            if(!Regex.IsMatch(p.Type, @"\A[a-z0-9_]{1,60}\z") || !Hex(p.Id, PropPiece.IdLength) || !Hex(p.Sha, 64) || p.Size is < 1 or > Biggest || p.Loose is < 1 or > BiggestLoose || !at.TryAdd(p.Type, i))
                throw new InvalidDataException($"not a prop: {p}");
        }
    }

    /// <summary>-1: not one of these.</summary>
    internal int IndexOf(string type) => at.GetValueOrDefault(type, -1);

    internal static PropList Read(string text) {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if(lines.Length < 2 || lines[0] != First || !lines[1].StartsWith("release ", StringComparison.Ordinal)) throw new InvalidDataException("not a list of props");
        static long Number(string s) => long.Parse(s, NumberStyles.None, CultureInfo.InvariantCulture);
        return new(lines[1]["release ".Length..], lines.Skip(2).Select(line => line.Split(' ') is { Length: 5 } w ? new PropListed(w[0], w[1], Number(w[2]), Number(w[3]), w[4]) : throw new InvalidDataException(line)));
    }

    internal string Text() {
        var to = new StringBuilder().Append(First).Append('\n').Append("release ").Append(Release).Append('\n');
        foreach(var p in All) to.Append(CultureInfo.InvariantCulture, $"{p.Type} {p.Id} {p.Size} {p.Loose} {p.Sha}\n");
        return to.ToString();
    }

    private static bool Hex(string s, int length) => s.Length == length && s.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
}
