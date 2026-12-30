using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>The props' files on this computer: which of those on the list are here, each in a folder called after what's in it. No game in here
/// (tests/PropFetch).</summary>
/// <param name="root">Where they're kept: every version of the plugin, and every game running, has the same.</param>
/// <param name="beside">Where pieces may lie that needn't be downloaded: beside the plugin (one built to try things out, or put there by hand).</param>
internal sealed class PropShelf(string root, string beside, PropList list) {
    private const int OldIdLength = 12;                            // (0.2.26 and before: all of them in one folder, called by that much of its pack's hash)
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5), OthersKept = TimeSpan.FromDays(14);

    private readonly bool[] here = new bool[list.All.Count];
    private volatile bool opened;

    internal PropList List => list;
    /// <summary>It's known what's here.</summary>
    internal bool Opened => opened;
    internal bool Here(int which) => which >= 0 && Volatile.Read(ref here[which]);
    /// <summary>Where a prop's files are, or will be. In it: assets, its type, the files.</summary>
    internal string FolderOf(int which) => Path.Combine(Models, list.All[which].Name);
    /// <summary>Where a piece is while it's downloaded.</summary>
    internal string PartOf(int which) => Path.Combine(Parts, list.All[which].File + ".part");
    /// <summary>One that needn't be: null when it must.</summary>
    internal string? BesideOf(int which) => Path.Combine(beside, list.All[which].File) is var file && File.Exists(file) ? file : null;

    private string Models => Path.Combine(root, "models");
    private string Parts => Path.Combine(root, "parts");
    private string Lists => Path.Combine(root, "lists");

    /// <summary>(Off the game's thread, once) looked through, what an older version has unpacked taken over, and what nobody wants any more put away.</summary>
    internal void Open(CancellationToken stopping) {
        foreach(var folder in new[] { Models, Parts, Lists }) Directory.CreateDirectory(folder);
        // (said first: another version of the plugin that tidies up now leaves ours alone)
        var text = list.Text();
        File.WriteAllText(Path.Combine(Lists, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..PropPiece.IdLength].ToLowerInvariant() + ".list"), text);
        var olds = Directory.GetDirectories(root).Where(d => Path.GetFileName(d) is { Length: OldIdLength } name && name.All(Uri.IsHexDigit)).OrderByDescending(Directory.GetLastWriteTimeUtc).ToArray();
        for(var i = 0; i < here.Length; i++) {
            stopping.ThrowIfCancellationRequested();
            if(!All(i) && !olds.Any(old => TakeOver(old, i, stopping))) continue;
            Volatile.Write(ref here[i], true);
        }
        opened = true;
        foreach(var old in olds) PackFolder.Away(old);
        Tidy();
    }

    /// <summary>(Off the game's thread) one's piece, whole and held against the list, unpacked to where its files are used.</summary>
    internal void Put(int which, string piece, CancellationToken stopping) {
        using(var from = File.OpenRead(piece)) {
            if(from.Length != list.All[which].Size || !Right(from, list.All[which].Sha)) throw new InvalidDataException($"{list.All[which].Type} isn't what it should be");
            from.Position = 0;
            // (there, but not all of it any more - somebody's been at it: unpacked again)
            if(!All(which)) PackFolder.Away(FolderOf(which));
            PackFolder.Ready(from, Models, list.All[which].Name, Patience, stopping);
        }
        Volatile.Write(ref here[which], true);
    }

    /// <summary>(Off the game's thread) another game may have put it there in the meantime.</summary>
    internal bool Look(int which) {
        if(!Here(which) && All(which)) Volatile.Write(ref here[which], true);
        return Here(which);
    }

    /// <summary>A file of it is missing after all: it's to be had again.</summary>
    internal void Lost(int which) {
        if(which < 0 || !Here(which)) return;
        Volatile.Write(ref here[which], false);
        try { File.Delete(Path.Combine(FolderOf(which), PackFolder.Mark)); } catch(Exception) { }
    }

    internal static bool Right(Stream from, string sha) => Convert.ToHexString(SHA256.HashData(from)).Equals(sha, StringComparison.OrdinalIgnoreCase);

    // (all of it: as many bytes as there should be, not a look into every file at every start)
    private bool All(int which) {
        var folder = new DirectoryInfo(FolderOf(which));
        return PackFolder.Whole(folder.FullName) && folder.EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) == list.All[which].Loose;
    }

    /// <summary>Out of an older version's folder, if the files in there are the same. Its mark goes first: gone back to, that version unpacks its own again.</summary>
    private bool TakeOver(string old, int which, CancellationToken stopping) {
        var one = list.All[which];
        var from = Path.Combine(old, "assets", one.Type);
        try {
            if(!Directory.Exists(from) || new DirectoryInfo(from).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) != one.Loose || PropPiece.IdOf(old, from) != one.Id) return false;
            File.Delete(Path.Combine(old, PackFolder.Mark));
            PackFolder.Ready(own => { Directory.CreateDirectory(Path.Combine(own, "assets")); Directory.Move(from, Path.Combine(own, "assets", one.Type)); }, Models, one.Name, Patience, stopping);
            return All(which);
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { return false; }   // (in use: downloaded then)
    }

    /// <summary>What no version has wanted for two weeks, and what's left of downloads and unpacking that ended half way.</summary>
    private void Tidy() {
        var now = DateTime.UtcNow;
        var wanted = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var file in Directory.GetFiles(Lists, "*.list")) {
            try {
                if(now - File.GetLastWriteTimeUtc(file) > OthersKept) { File.Delete(file); continue; }
                foreach(var one in PropList.Read(File.ReadAllText(file)).All) wanted.Add(one.Name);
            } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException) { }
        }
        foreach(var folder in Directory.GetDirectories(Models)) {
            var name = Path.GetFileName(folder);
            if(!wanted.Contains(name) && (!name.Contains('.') || now - Directory.GetLastWriteTimeUtc(folder) > TimeSpan.FromDays(1))) PackFolder.Away(folder);
        }
        foreach(var file in Directory.GetFiles(Parts)) if(now - File.GetLastWriteTimeUtc(file) > TimeSpan.FromDays(7)) try { File.Delete(file); } catch(Exception) { }
    }
}
