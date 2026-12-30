using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GrabbySlappy.Tests;

/// <summary>GitHub's part, as good or as bad as a check wants it.</summary>
internal sealed class Server : IDisposable {
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource over = new();
    public readonly ConcurrentDictionary<string, byte[]> Files = new();
    /// <summary>What was asked for, in order: the file, from which byte on.</summary>
    public readonly ConcurrentQueue<(string File, long From)> Asked = new();
    public long Sent;
    /// <summary>Bytes a second for each. 0: as fast as it goes.</summary>
    public volatile int Pace;
    public volatile bool Parts = true;
    /// <summary>What happens to an answer: null, nothing. Told the file and how often it's been asked for.</summary>
    public Func<string, int, Trouble?>? Goes;
    public sealed record Trouble(int Status = 0, long CutAfter = -1, long SilentAfter = -1, bool Rubbish = false, int RetryAfter = 0);

    public Uri At => new($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/releases/download/props/");

    public Server() { listener.Start(); _ = Accept(); }
    public void Dispose() { over.Cancel(); listener.Stop(); }

    private async Task Accept() {
        try { while(true) { var one = await listener.AcceptTcpClientAsync(over.Token); _ = Serve(one); } } catch(Exception) { }
    }

    private async Task Serve(TcpClient one) {
        using(one) try {
            var line = one.GetStream();
            var read = new StreamReader(line, Encoding.ASCII, false, 1024, true);
            while(await read.ReadLineAsync(over.Token) is { Length: > 0 } first) {
                long from = 0;
                while(await read.ReadLineAsync(over.Token) is { Length: > 0 } head) if(head.StartsWith("Range: bytes=", StringComparison.OrdinalIgnoreCase)) from = long.Parse(head[13..].TrimEnd('-'), CultureInfo.InvariantCulture);
                var file = first.Split(' ')[1].Split('/').Last();
                Asked.Enqueue((file, from));
                var trouble = Goes?.Invoke(file, Asked.Count(a => a.File == file));
                var status = trouble is { Status: > 0 } t ? t.Status : !Files.ContainsKey(file) ? 404 : from > 0 && Parts ? 206 : 200;
                async Task Say(string text) => await line.WriteAsync(Encoding.ASCII.GetBytes(text), over.Token);
                if(status is not (200 or 206)) { await Say($"HTTP/1.1 {status} No\r\nContent-Length: 0\r\n{(trouble is { RetryAfter: > 0 } r ? $"Retry-After: {r.RetryAfter}\r\n" : "")}\r\n"); continue; }
                var all = Files[file];
                if(trouble?.Rubbish == true) { all = (byte[])all.Clone(); all[all.Length / 2] ^= 0x55; }
                var at = status == 206 ? from : 0;
                await Say($"HTTP/1.1 {status} OK\r\nContent-Length: {all.Length - at}\r\n{(status == 206 ? $"Content-Range: bytes {at}-{all.Length - 1}/{all.Length}\r\n" : "")}\r\n");
                var step = Pace > 0 ? Math.Max(1, Pace / 50) : 1 << 16;
                for(var sent = 0L; at < all.Length;) {
                    var n = (int)Math.Min(step, all.Length - at);
                    if(trouble is { CutAfter: >= 0 } cut) { if(sent >= cut.CutAfter) { one.Client.LingerState = new(true, 0); return; } n = (int)Math.Min(n, cut.CutAfter - sent); }
                    if(trouble is { SilentAfter: >= 0 } silent && sent >= silent.SilentAfter) await Task.Delay(-1, over.Token);
                    await line.WriteAsync(all.AsMemory((int)at, n), over.Token);
                    at += n; sent += n; Interlocked.Add(ref Sent, n);
                    if(Pace > 0) await Task.Delay(20, over.Token);
                }
            }
        } catch(Exception) { }
    }
}
