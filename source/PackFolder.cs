using System;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace GrabbySlappy;

/// <summary>A pack unpacked into a folder. No game in here (tests/FilesAhead).</summary>
internal static class PackFolder {
    internal const string Mark = "unpacked";                       // (in a folder that has all of it)

    /// <summary>The folder of that name in <paramref name="root"/>, with all of the pack in it: unpacked now, if it isn't there yet.
    /// Two games at once share it: each unpacks into a folder of its own, and that's renamed once it's whole - the first one's is
    /// both's, and nobody ever sees half of one. <paramref name="patience"/>: for how long a rename that's refused is tried again (a virus scanner
    /// has a file open for a moment), and no longer than <paramref name="stopping"/>. It throws when there's no way: nothing of this try is left then.</summary>
    internal static string Ready(Stream pack, string root, string name, TimeSpan patience, CancellationToken stopping = default) =>
        Ready(own => { if(SlappyProps.PackedProps.Is(pack)) SlappyProps.PackedProps.Unpack(pack, own); else using(var zip = new ZipArchive(pack, ZipArchiveMode.Read, true)) RpUnpack(zip, own); }, root, name, patience, stopping);

    /// <summary>...filled some other way: into the folder it's handed.</summary>
    internal static string Ready(Action<string> fill, string root, string name, TimeSpan patience, CancellationToken stopping = default) {
        var folder = Path.Combine(root, name);
        if(Whole(folder)) return folder;
        var own = Own(root, name);
        try {
            Directory.CreateDirectory(own);
            fill(own);
            File.WriteAllText(Path.Combine(own, Mark), string.Empty);
            Rename(own, folder, root, name, patience, stopping);
        } finally { Away(own); }
        return folder;
    }

    internal static bool Whole(string folder) => File.Exists(Path.Combine(folder, Mark));
    internal static void Away(string folder) { try { if(Directory.Exists(folder)) Directory.Delete(folder, true); } catch(Exception) { } }
    private static string Own(string root, string name) => Path.Combine(root, $"{name}.{Guid.NewGuid().ToString("N")[..8]}");

    private static void Rename(string own, string folder, string root, string name, TimeSpan patience, CancellationToken stopping) {
        for(var till = Environment.TickCount64 + (long)patience.TotalMilliseconds;; stopping.WaitHandle.WaitOne(100)) {
            if(Whole(folder)) return;                              // (another game was quicker: its is as good)
            try {
                // (half of one, from a version that unpacked it in place: out of the way in one go, not file by file)
                if(Directory.Exists(folder)) {
                    var half = Own(root, name);
                    Directory.Move(folder, half);
                    if(Whole(half)) { Directory.Move(half, folder); return; }   // (another game's, put there just now: back with it)
                    Away(half);
                }
                Directory.Move(own, folder);
                return;
            } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException && Environment.TickCount64 < till && !stopping.IsCancellationRequested) { }
        }
    }

    private static void RpUnpack(ZipArchive zip, string folder) {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        foreach(var entry in zip.Entries) {
            var name = entry.FullName.Replace('\\', '/');
            if(name.EndsWith('/')) continue;
            var to = Path.GetFullPath(Path.Combine(folder, name));
            if(!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(name);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            entry.ExtractToFile(to, true);
        }
    }
}
