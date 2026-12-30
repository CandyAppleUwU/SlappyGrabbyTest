using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SlappyProps;

/// <summary>A name for one prop's files out of what's in them: the same files have the same one on every computer, however they were packed.</summary>
internal static class PropPiece {
    internal const int IdLength = 16;

    internal static string Id(IEnumerable<(string Name, Func<Stream> Open)> files) {
        using var sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var some = new byte[1 << 16];
        foreach(var (name, open) in files.OrderBy(f => f.Name, StringComparer.Ordinal)) {
            using var from = open();
            sum.AppendData(Encoding.UTF8.GetBytes(name + "\0"));
            sum.AppendData(BitConverter.GetBytes(from.Length));
            for(int n; (n = from.Read(some)) > 0;) sum.AppendData(some, 0, n);
        }
        return Convert.ToHexString(sum.GetHashAndReset())[..IdLength].ToLowerInvariant();
    }

    /// <summary>...of what's in a folder, by the names it has from <paramref name="root"/> on.</summary>
    internal static string IdOf(string root, string folder) =>
        Id(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(root, f).Replace('\\', '/'), (Func<Stream>)(() => File.OpenRead(f)))));
}
