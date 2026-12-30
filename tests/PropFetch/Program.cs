using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using SlappyProps;

namespace GrabbySlappy.Tests;

// The props' models fetched while the game runs: from a server that's slow, drops the line, hasn't got one, sends rubbish. No game needed.
internal static class Program {
    private static int failed, ran;
    private static readonly string Temp = Directory.CreateTempSubdirectory("slappy-fetch-").FullName;

    private static void Check(string what, bool ok, object? saw = null) {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}{(saw == null ? "" : $": {saw}")}");
        ran++; if(!ok) failed++;
    }

    // ---- props made up: some files, packed and listed as the real ones

    private sealed record Made(PropListed Listed, byte[] Piece, Dictionary<string, byte[]> Files);
    private static Made Prop(string type, int size, int seed) {
        var random = new Random(seed);
        var files = new Dictionary<string, byte[]>();
        foreach(var (name, share) in new[] { ($"m8146b0001_{type}.mdl", .3), ($"rp_{type}_n.tex", .4), ($"rp_{type}_id.tex", .3) }) { var b = new byte[(int)(size * share)]; random.NextBytes(b); files[$"assets/{type}/{name}"] = b; }
        var zipped = new MemoryStream();
        using(var zip = new ZipArchive(zipped, ZipArchiveMode.Create, true)) foreach(var (name, b) in files) { using var to = zip.CreateEntry(name).Open(); to.Write(b); }
        using var read = new ZipArchive(zipped, ZipArchiveMode.Read);
        var piece = new MemoryStream();
        PackedProps.Write(read, piece, 1, 1);
        var all = piece.ToArray();
        return new(new(type, PropPiece.Id(files.Select(f => (f.Key, (Func<Stream>)(() => new MemoryStream(f.Value))))), all.Length, files.Values.Sum(b => (long)b.Length), Convert.ToHexString(SHA256.HashData(all)).ToLowerInvariant()), all, files);
    }

    /// <summary>One game: its plugin's list, its folder, what it asks of whom.</summary>
    private sealed class Game : IDisposable {
        public readonly PropShelf Shelf; public readonly PropFetch Fetch; public readonly List<string> Said = [];
        public volatile bool Ahead = true, Quiet;
        private readonly PropDownload download;
        public Game(string root, Server server, IEnumerable<Made> props, double silence = 5, string? beside = null) {
            Shelf = new(root, beside ?? Path.Combine(root, "none"), PropList.Read(new PropList("props", props.Select(p => p.Listed)).Text()));
            download = new(new SocketsHttpHandler(), "1.0", TimeSpan.FromSeconds(silence));
            Fetch = new(Shelf, download, server.At, () => Ahead, (said, _) => { lock(Said) Said.Add(said); });
            Shelf.Open(default);
        }
        public bool Has(string type) => Shelf.Here(Shelf.List.IndexOf(type));
        public void Want(string type, PropFetch.For who = PropFetch.For.You) => Fetch.Want(Shelf.List.IndexOf(type), who);
        public bool All => Enumerable.Range(0, Shelf.List.All.Count).All(Shelf.Here);
        /// <summary>Ticked as every frame does, till that's so.</summary>
        public bool Till(Func<bool> so, double most = 20) { for(var from = Stopwatch.StartNew(); from.Elapsed.TotalSeconds < most; Thread.Sleep(5)) { Fetch.Tick(Quiet); if(so()) return true; } return so(); }
        public bool Right(Made p) => p.Files.All(f => Path.Combine(Shelf.FolderOf(Shelf.List.IndexOf(p.Listed.Type)), f.Key) is var file && File.Exists(file) && File.ReadAllBytes(file).AsSpan().SequenceEqual(f.Value));
        public void Dispose() => download.Dispose();
    }

    private static string Root(string name) => Path.Combine(Temp, name);
    private static Server Has(params Made[] props) { var s = new Server(); foreach(var p in props) s.Files[p.Listed.File] = p.Piece; return s; }
    private static int Folders(string root) => Directory.GetDirectories(Path.Combine(root, "models")).Length;

    private static int Main() {
        Made cup = Prop("rp_cup", 60_000, 1), taco = Prop("rp_taco", 300_000, 2), race = Prop("rp_race", 900_000, 3), pipe = Prop("rp_pipe", 120_000, 4);
        Made[] four = [race, cup, taco, pipe];

        {
            using var server = Has(four); using var game = new Game(Root("new"), server, four);
            Check("nothing here at first, and that's known", game.Shelf.Opened && !game.Has("rp_cup") && game.Fetch.Share(game.Shelf.List.IndexOf("rp_cup")) < 0);
            Check("all of them come by themselves", game.Till(() => game.All) && four.All(game.Right));
            Check("...the small ones first", server.Asked.Select(a => a.File).SequenceEqual(new[] { cup, pipe, taco, race }.Select(p => p.Listed.File)), string.Join(" ", server.Asked.Select(a => a.File[..7])));
            Check("...nothing half done left", Directory.GetFiles(Path.Combine(Root("new"), "parts")).Length == 0 && Folders(Root("new")) == 4);
            var s = game.Fetch.Seen();
            Check("...counted", s is { Doing: PropFetch.Doing.Nothing, Done: 4, Of: 4 } && s.Got == s.Size, s);
            using var again = new Game(Root("new"), server, four);
            Check("started again: all here, nobody asked", again.All && !again.Till(() => server.Asked.Count > 4, .6));
        }
        {
            // (an update: the race track is another one, a pizza is new)
            Made race2 = Prop("rp_race", 950_000, 5), pizza = Prop("rp_pizza", 80_000, 6);
            Made[] five = [race2, cup, taco, pipe, pizza];
            using var server = Has(five); using var game = new Game(Root("new"), server, five);
            Check("an update: what hasn't changed is here at once", game.Has("rp_cup") && game.Has("rp_taco") && game.Has("rp_pipe") && !game.Has("rp_race") && !game.Has("rp_pizza"));
            Check("...only what's new or different is downloaded", game.Till(() => game.All) && server.Asked.Count == 2 && game.Right(race2) && game.Right(pizza), string.Join(" ", server.Asked.Select(a => a.File)));
            Check("...and the version before still has its own", Folders(Root("new")) == 6, Folders(Root("new")));
            foreach(var list in Directory.GetFiles(Path.Combine(Root("new"), "lists"))) if(!File.ReadAllText(list).Contains("rp_pizza")) File.SetLastWriteTimeUtc(list, DateTime.UtcNow.AddDays(-15));
            using var later = new Game(Root("new"), server, five);
            Check("...not wanted for two weeks: gone", later.All && Folders(Root("new")) == 5, Folders(Root("new")));
        }
        {
            using var server = Has(four); server.Pace = 400_000;
            using var game = new Game(Root("wanted"), server, four);
            game.Till(() => server.Asked.Count > 1);
            game.Want("rp_race");
            Check("one that's needed doesn't wait for the others", game.Till(() => server.Asked.Any(a => a.File == race.Listed.File), .5) && !game.Has("rp_taco"));
            Check("...how far it is can be seen", game.Till(() => game.Fetch.Share(game.Shelf.List.IndexOf("rp_race")) is > .1f and < .9f), game.Fetch.Share(game.Shelf.List.IndexOf("rp_race")));
            Check("...and the rest comes too", game.Till(() => game.All) && four.All(game.Right));
        }
        {
            using var server = Has(four); using var game = new Game(Root("asked"), server, four) { Ahead = false };
            Check("not ahead: nothing by itself", !game.Till(() => server.Asked.Count > 0, .7));
            game.Want("rp_taco", PropFetch.For.Someone);
            Check("...only what's used", game.Till(() => game.Has("rp_taco")) && !game.Till(() => server.Asked.Count > 1, .6), server.Asked.Count);
            game.Ahead = true; game.Quiet = true;
            Check("in a duty: nothing by itself", !game.Till(() => server.Asked.Count > 1, .7) && game.Fetch.Seen().Doing == PropFetch.Doing.Waiting, game.Fetch.Seen().Doing);
            game.Want("rp_cup", PropFetch.For.Someone);
            Check("...what's used comes all the same", game.Till(() => game.Has("rp_cup")) && server.Asked.Count == 2);
            game.Quiet = false; game.Fetch.Paused = true;
            Check("paused: the same", !game.Till(() => server.Asked.Count > 2, .7) && game.Fetch.Seen().Doing == PropFetch.Doing.Paused, game.Fetch.Seen().Doing);
            game.Fetch.Paused = false;
            Check("...and on again", game.Till(() => game.All));
        }
        {
            // (a line so slow that it takes many times longer than it may be silent)
            using var server = Has(race); server.Pace = 180_000;
            using var game = new Game(Root("slow"), server, [race], silence: 1);
            var took = Stopwatch.StartNew();
            Check("however slow: as long as something comes, it's not given up", game.Till(() => game.All, 30) && server.Asked.Count == 1 && game.Right(race), $"{took.Elapsed.TotalSeconds:0.0} s with a second's silence allowed");
        }
        {
            using var server = Has(race); server.Goes = (_, n) => n < 4 ? new(CutAfter: 200_000) : null;
            using var game = new Game(Root("cut"), server, [race]);
            Check("the line drops: it says so, and tries again by itself", game.Till(() => game.Fetch.Seen().Doing == PropFetch.Doing.Stuck) && game.Fetch.Seen() is { Again: > 3 and <= 5, Why: "Can't reach GitHub." }, game.Fetch.Seen());
            Check("...the bytes that came are kept", game.Fetch.Seen().Got is > 0 and <= 200_000, game.Fetch.Seen().Got);
            Check("...told to: at once, again and again", Hurry(game) && game.Right(race));
            Check("...each time from where it stopped", server.Asked.Select(a => a.From).ToArray() is [0, > 0, > 0, > 0] f && f[1] < f[2] && f[2] < f[3] && server.Sent < race.Piece.Length + 400_000, $"{string.Join(", ", server.Asked.Select(a => a.From))}; {server.Sent} sent of {race.Piece.Length}");
        }
        {
            using var server = Has(race); server.Goes = (_, n) => n == 1 ? new(CutAfter: 200_000) : null; server.Parts = false;
            using var game = new Game(Root("whole"), server, [race]);
            Check("a server that doesn't do parts: all of it again", Hurry(game) && game.Right(race) && server.Asked.Count == 2);
        }
        {
            using var server = Has(race); server.Goes = (_, n) => n == 1 ? new(SilentAfter: 300_000) : null;
            using var game = new Game(Root("silent"), server, [race], silence: .6);
            Check("nothing comes any more: cut, and gone on with", Hurry(game) && game.Right(race) && server.Asked.Last().From >= 200_000, server.Asked.Last().From);
        }
        {
            using var server = Has(cup, taco); server.Goes = (file, n) => file == cup.Listed.File && n < 3 ? new(Rubbish: true) : null;
            using var game = new Game(Root("rubbish"), server, [cup, taco]);
            Check("one comes broken: never used, the others go on", game.Till(() => game.Has("rp_taco")) && !game.Has("rp_cup") && !Directory.Exists(game.Shelf.FolderOf(0)) && Directory.GetFiles(Path.Combine(Root("rubbish"), "parts")).Length == 0);
            Check("...had again from the start", Hurry(game) && game.Right(cup) && server.Asked.Where(a => a.File == cup.Listed.File).All(a => a.From == 0));
        }
        {
            using var server = Has(taco); using var game = new Game(Root("missing"), server, [cup, taco]);
            Check("one isn't there: the others are", game.Till(() => game.Has("rp_taco")) && game.Till(() => game.Fetch.Seen().Doing == PropFetch.Doing.Stuck) && !game.Till(() => server.Asked.Count(a => a.File == cup.Listed.File) > 1, 1), game.Fetch.Seen());
        }
        {
            using var server = Has(cup); server.Goes = (_, n) => n == 1 ? new(Status: 429, RetryAfter: 120) : null;
            using var game = new Game(Root("busy"), server, [cup]);
            Check("they're busy: left alone for as long as they say", game.Till(() => game.Fetch.Seen().Doing == PropFetch.Doing.Stuck) && game.Fetch.Seen() is { Again: > 110 and <= 120, Why: "GitHub is busy." }, game.Fetch.Seen());
        }
        {
            // (0.2.26 and before: all of them in one folder)
            using var server = Has(four);
            var old = Path.Combine(Root("before"), "0123456789ab");
            foreach(var (name, b) in cup.Files.Concat(taco.Files).Concat(pipe.Files).Concat(Prop("rp_race", 900_000, 99).Files)) { Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(old, name))!); File.WriteAllBytes(Path.Combine(old, name), b); }
            File.WriteAllText(Path.Combine(old, "unpacked"), ""); Directory.CreateDirectory(Path.Combine(Root("before"), "looks"));
            using var game = new Game(Root("before"), server, four);
            Check("what an older version has unpacked: taken over", game.Has("rp_cup") && game.Has("rp_taco") && game.Has("rp_pipe") && !game.Has("rp_race") && !Directory.Exists(old) && Directory.Exists(Path.Combine(Root("before"), "looks")));
            Check("...only what's different in there is downloaded", game.Till(() => game.All) && server.Asked.Count == 1 && four.All(game.Right), string.Join(" ", server.Asked));
        }
        {
            using var server = Has(four); server.Pace = 2_000_000;
            using var one = new Game(Root("two"), server, four); using var two = new Game(Root("two"), server, four);
            for(var from = Stopwatch.StartNew(); from.Elapsed.TotalSeconds < 20 && !(one.All && two.All); Thread.Sleep(5)) { one.Fetch.Tick(false); two.Fetch.Tick(false); if(from.ElapsedMilliseconds % 500 < 6) { one.Fetch.Again(); two.Fetch.Again(); } }
            Check("two games at once: both have all of them, whole", one.All && two.All && four.All(one.Right) && Folders(Root("two")) == 4, $"{server.Asked.Count} downloads for 4 props");
        }
        {
            using var server = Has(); var beside = Root("beside-plugin"); Directory.CreateDirectory(beside);
            foreach(var p in four) File.WriteAllBytes(Path.Combine(beside, p.Listed.File), p.Piece);
            using var game = new Game(Root("beside"), server, four, beside: beside);
            Check("beside the plugin already: nothing's downloaded", game.Till(() => game.All) && server.Asked.IsEmpty && four.All(game.Right));
            // (somebody's deleted one of its files)
            File.Delete(Path.Combine(game.Shelf.FolderOf(game.Shelf.List.IndexOf("rp_taco")), "assets", "rp_taco", "rp_rp_taco_n.tex"));
            using var next = new Game(Root("beside"), server, four, beside: beside);
            Check("a file of one is gone: seen at the next start, and mended", !next.Has("rp_taco") && next.Has("rp_cup") && next.Till(() => next.All) && next.Right(taco));
            game.Shelf.Lost(0);
            Check("...or while it runs", !game.Has("rp_cup") && game.Till(() => game.All) && game.Right(cup));
        }
        {
            foreach(var (what, text) in new[] { ("nothing", ""), ("another file", "hello\nrelease x\n"), ("a name that leads elsewhere", $"slappy props 1\nrelease props\n../x {cup.Listed.Id} 5 5 {cup.Listed.Sha}\n"), ("another release's address", "slappy props 1\nrelease ../../evil\n"), ("one twice", $"slappy props 1\nrelease props\nrp_a {cup.Listed.Id} 5 5 {cup.Listed.Sha}\nrp_a {cup.Listed.Id} 5 5 {cup.Listed.Sha}\n") }) {
                var refused = false; try { PropList.Read(text); } catch(InvalidDataException) { refused = true; }
                Check($"a list with {what}: refused", refused);
            }
        }
        {
            // (last: nothing's begun any more after it)
            using var server = Has(race); server.Pace = 300_000;
            using var game = new Game(Root("unload"), server, [race]);
            game.Till(() => game.Fetch.Seen().Got > 200_000);
            var took = Stopwatch.StartNew();
            Background.Close();
            Check("unloading in the middle: over at once", Background.Left(TimeSpan.FromSeconds(5)).Length == 0 && took.ElapsedMilliseconds < 500, $"{took.ElapsedMilliseconds} ms");
            var part = game.Shelf.PartOf(0);
            Check("...what's come is kept for the next time", new FileInfo(part) is { Exists: true, Length: > 200_000 }, new FileInfo(part).Length);
        }
        try { Directory.Delete(Temp, true); } catch(Exception) { }
        Console.WriteLine(failed == 0 ? $"all {ran} passed" : $"{failed} of {ran} failed");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Till all's here, not waiting for it to try again by itself.</summary>
    private static bool Hurry(Game game) => game.Till(() => { if(game.Fetch.Seen().Doing == PropFetch.Doing.Stuck) game.Fetch.Again(); return game.All; });
}
