using System;
using System.Buffers;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace GrabbySlappy;

/// <summary>One file from the internet: gone on with where it stopped, for as long as something still comes. No game in here (tests/PropFetch).</summary>
internal sealed class PropDownload : IDisposable {
    internal enum End { Whole, Cut, NotThere, Busy, Wrong }
    /// <param name="Rest">Busy: how long they ask to be left alone, in seconds. 0: they don't say.</param>
    internal readonly record struct Ended(End How, double Rest = 0, Exception? Why = null);

    private readonly HttpClient client;
    private readonly TimeSpan silence;

    /// <param name="silence">Nothing at all for that long: it's been cut. (However slow it is, there's no limit on all of it: that's what the plugin
    /// installer has, and why the props aren't in there.)</param>
    internal PropDownload(HttpMessageHandler handler, string version, TimeSpan silence) {
        client = new(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("GrabbySlappy", version));
        this.silence = silence;
    }

    public void Dispose() => client.Dispose();

    /// <summary>Into that file, what's in it already kept. What it throws is the file's: no room, or another game has it open.</summary>
    /// <param name="got">Told how much of it is here, now and then.</param>
    internal async Task<Ended> Get(Uri from, string to, long size, string sha, Action<long> got, CancellationToken stopping) {
        try {
            var had = File.Exists(to) ? new FileInfo(to).Length : 0;
            if(had > size) { File.Delete(to); had = 0; }
            if(had < size && await More(from, to, had, size, got, stopping).ConfigureAwait(false) is { How: not End.Whole } ended) return ended;
            await using var all = File.OpenRead(to);
            if(all.Length == size && PropShelf.Right(all, sha)) return new(End.Whole);
        } catch(HttpRequestException ex) { return new(End.Cut, Why: ex); }
        catch(OperationCanceledException ex) when(!stopping.IsCancellationRequested) { return new(End.Cut, Why: ex); }   // (silence)
        File.Delete(to);
        return new(End.Wrong);
    }

    private async Task<Ended> More(Uri from, string to, long had, long size, Action<long> got, CancellationToken stopping) {
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        quiet.CancelAfter(silence);
        using var asked = new HttpRequestMessage(HttpMethod.Get, from);
        if(had > 0) asked.Headers.Range = new RangeHeaderValue(had, null);
        using var said = await client.SendAsync(asked, HttpCompletionOption.ResponseHeadersRead, quiet.Token).ConfigureAwait(false);
        switch(said.StatusCode) {
            case HttpStatusCode.OK: had = 0; break;                // (all of it, from the start: they don't do parts)
            case HttpStatusCode.PartialContent when said.Content.Headers.ContentRange?.From == had: break;
            case HttpStatusCode.PartialContent or HttpStatusCode.RequestedRangeNotSatisfiable: File.Delete(to); return new(End.Cut);
            case HttpStatusCode.NotFound or HttpStatusCode.Gone: return new(End.NotThere);
            case HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden or HttpStatusCode.ServiceUnavailable: return new(End.Busy, Rest(said.Headers.RetryAfter));
            default: return new(End.Cut, Why: new HttpRequestException($"{(int)said.StatusCode}"));
        }
        var some = ArrayPool<byte>.Shared.Rent(1 << 16);
        try {
            await using var comes = await said.Content.ReadAsStreamAsync(quiet.Token).ConfigureAwait(false);
            await using var file = new FileStream(to, had > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None);
            got(had);
            while(true) {
                int n;
                try { n = await comes.ReadAsync(some, quiet.Token).ConfigureAwait(false); }
                catch(IOException ex) { return new(End.Cut, Why: ex); }   // (the line's, never the file's)
                if(n <= 0) break;
                quiet.CancelAfter(silence);
                if((had += n) > size) break;                       // (more than there is of it: something else, seen by its hash)
                await file.WriteAsync(some.AsMemory(0, n), stopping).ConfigureAwait(false);
                got(had);
            }
        } finally { ArrayPool<byte>.Shared.Return(some); }
        return new(had < size ? End.Cut : End.Whole);
    }

    private static double Rest(RetryConditionHeaderValue? after) =>
        Math.Clamp(after?.Delta?.TotalSeconds ?? (after?.Date - DateTimeOffset.UtcNow)?.TotalSeconds ?? 0, 0, 3600);
}
