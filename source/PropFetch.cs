using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GrabbySlappy;

/// <summary>Which props' files are downloaded, and when: what's asked for first, the rest in the background, what went wrong again later. No game in
/// here (tests/PropFetch).</summary>
/// <param name="from">Where they are: a piece's name goes behind it.</param>
/// <param name="ahead">Those nobody's asked for yet are wanted as well.</param>
/// <param name="log">What went wrong, and what it threw.</param>
internal sealed class PropFetch(PropShelf shelf, PropDownload download, Uri from, Func<bool> ahead, Action<string, Exception?> log) {
    internal enum Doing { Nothing, Getting, Waiting, Paused, Stuck }
    /// <summary>Who wants one: the higher, the sooner.</summary>
    internal enum For : byte { Nobody, Later, Someone, You }
    /// <param name="Done">...of how many that weren't here when it began. Got, Size: the same in bytes, what's half here with it.</param>
    /// <param name="Type">The one that's coming now. Empty: none.</param>
    /// <param name="Again">Stuck: in how many seconds it's tried again.</param>
    internal readonly record struct State(Doing Doing, int Done, int Of, long Got, long Size, string Type, double Again, string Why);

    private sealed class One {
        public For Asked;
        public bool Going, Counts;
        public long Got;
        public double Till = double.NegativeInfinity;              // (left alone until then)
        public readonly Retry Rest = new(30, 3600);
    }

    private const double LookEvery = .25;
    private readonly Lock gate = new();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly One[] all = shelf.List.All.Select(_ => new One()).ToArray();
    private readonly bool[] lanes = new bool[2];                   // (one that takes only what somebody's waiting for, one that takes everything)
    private readonly int[] now = { -1, -1 };
    private Retry line = new(5, 300);
    private double lineTill = double.NegativeInfinity, lookAt;
    private string why = string.Empty;
    private bool quietly;
    private volatile bool asked, paused;

    private double Now => clock.Elapsed.TotalSeconds;

    /// <summary>What nobody's waiting for has a rest. (What somebody asks for comes all the same.)</summary>
    internal bool Paused { get => paused; set { paused = value; asked = true; } }

    /// <summary>It's needed: before all that isn't. (Asked every frame, for a pair's: nothing's made.)</summary>
    internal void Want(int which, For who) {
        if(which < 0 || shelf.Here(which) || all[which].Asked >= who) return;
        lock(gate) Ask(which, who);
        asked = true;
    }

    /// <summary>Tried again now, whatever went wrong.</summary>
    internal void Again() {
        lock(gate) {
            (line, lineTill, why) = (new(5, 300), double.NegativeInfinity, string.Empty);
            foreach(var one in all) one.Till = double.NegativeInfinity;
        }
        asked = true;
    }

    /// <summary>(Every frame) begun with whatever's to be had.</summary>
    /// <param name="quiet">Not now, if nobody's waiting for it: a fight, a duty, on the way somewhere.</param>
    internal void Tick(bool quiet) {
        var at = Now;
        if(!shelf.Opened || at < lookAt && !asked) return;
        (lookAt, asked) = (at + LookEvery, false);
        lock(gate) {
            quietly = quiet;
            if(ahead()) for(var i = 0; i < all.Length; i++) if(all[i].Asked == For.Nobody && !shelf.Here(i)) Ask(i, For.Later);
            for(var i = 0; i < lanes.Length; i++) {
                if(lanes[i] || Next(i, at) < 0) continue;
                var lane = i;
                lanes[lane] = true;
                if(Background.Run("props downloaded", stopping => Lane(lane, stopping)).IsCanceled) lanes[lane] = false;   // (unloading)
            }
        }
    }

    /// <summary>How far one is: 0 to 1. Below 0: nobody's asked for it.</summary>
    internal float Share(int which) =>
        which < 0 || shelf.Here(which) ? 1 : all[which].Asked == For.Nobody ? -1 : Math.Clamp(Volatile.Read(ref all[which].Got) / (float)shelf.List.All[which].Size, 0, .99f);

    internal State Seen() {
        lock(gate) {
            int done = 0, of = 0; long got = 0, size = 0; bool waits = false, rests = false; double again = double.PositiveInfinity, at = Now;
            for(var i = 0; i < all.Length; i++) {
                var one = all[i];
                if(!one.Counts) continue;
                var its = shelf.List.All[i].Size;
                (of, size) = (of + 1, size + its);
                if(shelf.Here(i)) { done++; got += its; continue; }
                got += Math.Min(Volatile.Read(ref one.Got), its);
                if(Math.Max(one.Till, lineTill) > at) { rests = true; again = Math.Min(again, Math.Max(one.Till, lineTill) - at); } else waits = true;
            }
            var going = now[0] >= 0 ? now[0] : now[1];
            var doing = done == of ? Doing.Nothing : going >= 0 ? Doing.Getting : paused ? Doing.Paused : rests && !waits ? Doing.Stuck : Doing.Waiting;
            return new(doing, done, of, got, size, going >= 0 && doing == Doing.Getting ? shelf.List.All[going].Type : string.Empty, doing == Doing.Stuck ? again : 0, doing == Doing.Stuck ? why : string.Empty);
        }
    }

    // (what's counted: all since there was last nothing to do)
    private void Ask(int which, For who) {
        if(!all[which].Counts) {
            var over = true;
            for(var i = 0; i < all.Length && over; i++) over = !all[i].Counts || shelf.Here(i);
            if(over) foreach(var one in all) one.Counts = false;
            all[which].Counts = true;
        }
        if(all[which].Asked < who) all[which].Asked = who;
    }

    /// <summary>The next one for a lane: who's waiting most, then the smallest. -1: none, now.</summary>
    private int Next(int lane, double at) {
        var best = -1;
        if(at < lineTill) return best;
        // (nobody ticks it any more: turned off. What's asked for by then still comes)
        var later = lane == 1 && !paused && !quietly && at - lookAt < 3;
        for(var i = 0; i < all.Length; i++) {
            var one = all[i];
            if(one.Going || one.Asked == For.Nobody || shelf.Here(i) || at < one.Till || one.Asked == For.Later && !later) continue;
            if(best < 0 || one.Asked > all[best].Asked || one.Asked == all[best].Asked && shelf.List.All[i].Size < shelf.List.All[best].Size) best = i;
        }
        return best;
    }

    private async Task Lane(int lane, CancellationToken stopping) {
        try {
            while(true) {
                int which;
                lock(gate) {
                    if((now[lane] = which = Next(lane, Now)) < 0) { lanes[lane] = false; return; }
                    all[which].Going = true;
                }
                try { await Get(which, stopping).ConfigureAwait(false); } finally { lock(gate) all[which].Going = false; }
            }
        } catch(Exception) {
            lock(gate) (lanes[lane], now[lane]) = (false, -1);
            throw;
        }
    }

    private async Task Get(int which, CancellationToken stopping) {
        var (one, piece) = (all[which], shelf.List.All[which]);
        try {
            if(shelf.Look(which)) return;
            if(shelf.BesideOf(which) is { } beside) {
                try { shelf.Put(which, beside, stopping); return; }
                catch(InvalidDataException) { }                    // (another version's: downloaded)
            }
            var part = shelf.PartOf(which);
            var ended = await download.Get(new Uri(from, piece.File), part, piece.Size, piece.Sha, got => Volatile.Write(ref one.Got, got), stopping).ConfigureAwait(false);
            switch(ended.How) {
                case PropDownload.End.Whole:
                    shelf.Put(which, part, stopping);
                    File.Delete(part);
                    break;
                case PropDownload.End.Cut: LineRests("Can't reach GitHub.", 0, ended.Why); break;
                case PropDownload.End.Busy: LineRests("GitHub is busy.", Math.Max(ended.Rest, 60), ended.Why); break;
                case PropDownload.End.NotThere: Rests(one, piece.Type, "isn't on GitHub", null); break;
                case PropDownload.End.Wrong: Volatile.Write(ref one.Got, 0); Rests(one, piece.Type, "came broken", null); break;
            }
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException) {
            // (another game downloads it too: that one's is as good, looked for the next time)
            Rests(one, piece.Type, NoRoom(ex) ? "has no room on the disk" : "couldn't be saved", ex);
        }
    }

    private static bool NoRoom(Exception ex) => (ex.HResult & 0xFFFF) is 0x70 or 0x27;   // (ERROR_DISK_FULL, ERROR_HANDLE_DISK_FULL)

    private void LineRests(string said, double least, Exception? ex) {
        double rest;
        lock(gate) {
            rest = Math.Max(line.Failed(Now), least);
            (lineTill, why) = (Now + rest, said);
        }
        log($"{said} Tried again in {rest:0} s", ex);
    }

    private void Rests(One one, string type, string said, Exception? ex) {
        double rest;
        lock(gate) {
            rest = one.Rest.Failed(Now);
            (one.Till, why) = (Now + rest, NoRoom(ex ?? new Exception()) ? "No room left on the disk." : "Some props can't be had right now.");
        }
        log($"{type} {said}. Tried again in {rest:0} s", ex);
    }
}
