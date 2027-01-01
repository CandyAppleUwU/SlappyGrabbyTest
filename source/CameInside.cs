using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace GrabbySlappy;

/// <summary>Works out in whom you or a pair have just come, as it was in the game of the one who did.</summary>
internal sealed class CameInside(Stopwatch clock, Scene scene, Pairs pairs, Oral oral) {
    /// <summary>Who came, in whom, and where: 0 pussy, 1 butthole, 2 mouth. Always you and a pair, never in GPose.</summary>
    internal event Action<nint, nint, int>? Came;

    // (your last one in a pair: by the time their game hears of it you may be somewhere else)
    private (int Count, string To, int Spot)? yours;
    private double looked, lookedBefore;   // (in this frame and in the last one)
    private readonly ConditionalWeakTable<RemotePlayer, InYou> inYou = new();

    /// <summary>When a pair was last seen in you at each spot, and from when on their next one in you can be real.</summary>
    private sealed class InYou {
        internal readonly double[] At = [-100, -100, -100];
        internal double From;
    }

    /// <summary>You come now, inside: once it has begun.</summary>
    internal void By(int count) {
        if(Client.IsGPosing || SelfActor() is not { } me) return;
        foreach(var (from, on, which, _) in scene.Dps) {
            // (licked: nothing of yours is in that mouth)
            if(from != me.Address || which is not (0 or 1 or 2) || which == 2 && oral.OnPussy(from, on)) continue;
            // (over since the last frame, it only hasn't been worked out yet)
            if(pairs.For(on) is not { } remote || !ObjectAlive(on) || DrawnLalafell(on)) continue;
            // (walking with you as a copy: them, not the copy)
            var them = remote.BoundActor;
            if(pairs.IdentOf(them) is { Length: > 0 } to) yours = (count, to, which);
            Came?.Invoke(me.Address, them, which);
        }
    }

    /// <summary>Whom you came in, where, and with which of your climaxes.</summary>
    internal void State(StringBuilder text, int count) {
        if(yours is { } last && last.Count == count) text.Append(",\"cli\":[").Append(count).Append(",\"").Append(last.To).Append("\",").Append(last.Spot).Append(']');
    }

    /// <summary>Where in you a pair says that climax of theirs is. Null: not in you, or their version doesn't say.</summary>
    internal static int? Said(JsonElement d, int count) =>
        d.TryGetProperty("cli", out var it) && it.ValueKind == JsonValueKind.Array && it.GetArrayLength() == 3 && it[0].NumInt32(out var of) && of == count &&
        it[1].ValueKind == JsonValueKind.String && it[1].GetString() is { Length: > 0 } to && to == Presence.MyIdent() && it[2].NumInt32(out var spot) && spot is 0 or 1 or 2 ? spot : null;

    /// <summary>(UI, every frame) which pairs are in you, and where.</summary>
    internal void Look() {
        (lookedBefore, looked) = (looked, clock.Elapsed.TotalSeconds);
        if(Client.IsGPosing || SelfActor() is not { } me) return;
        foreach(var (from, on, which, _) in scene.Dps)
            if(on == me.Address && which is 0 or 1 or 2 && pairs.For(from) is { } remote) inYou.GetOrCreateValue(remote).At[which] = looked;
    }

    /// <summary>A pair has just come: in you, by what they said with it.</summary>
    internal void By(RemotePlayer remote, int? said) {
        if(said is not { } spot || Client.IsGPosing || SelfLalafell || DrawnLalafell(remote.Owner) || SelfActor() is not { } me) return;
        var now = clock.Elapsed.TotalSeconds;
        // (their word alone isn't enough: seen in there within the last second, or in the last frame - with the windows hidden there's none, and all that came
        // is heard at once)
        if(!inYou.TryGetValue(remote, out var seen) || seen.At[spot] < Math.Min(lookedBefore, now - 1)) return;
        // (nobody comes more often than one lasts, but some held up may arrive together)
        if(seen.From > now + 30) return;
        seen.From = Math.Max(seen.From, now) + ClimaxLength;
        Came?.Invoke(remote.BoundActor, me.Address, spot);
    }
}
