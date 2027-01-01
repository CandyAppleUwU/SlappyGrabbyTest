using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Everything kept: in groups, by whose body it's on or which bit of floor, and in the order it came. How many there are is
/// counted as they come and go. The bone update's alone. No game in here: tests/Fluids.</summary>
internal sealed class KeptStore {
    // (one local limit per kind, shared by bodies and the floor)
    internal const int KeptBlobsMost = 600, KeptStrandsMost = 120;

    private readonly Dictionary<string, KeptGroup> groups = new();
    private readonly List<(string Group, KeptPiece Piece)> order = new();   // (oldest first - what a pair sent isn't in it: AddSent)
    private int blobs, strands;      // (of those in order)

    /// <summary>How many pieces, a pair's sent ones too.</summary>
    internal int Count { get; private set; }
    internal Dictionary<string, KeptGroup>.ValueCollection Groups => groups.Values;
    internal KeptGroup? Find(string key) => groups.GetValueOrDefault(key);
    internal KeptGroup? On(uint owner) => Find(KeptGroup.On(owner));
    internal bool Has(string key, KeptPiece piece) => Find(key)?.Has(piece) == true;

    internal KeptGroup GroupFor(string key, uint owner, Vector3 anchor) {
        if(!groups.TryGetValue(key, out var g)) groups[key] = g = new KeptGroup { Owner = owner, Anchor = anchor, Born = clock.Elapsed.TotalSeconds };
        return g;
    }

    internal void Add(string key, uint owner, Vector3 anchor, KeptPiece piece) {
        piece.Floor = owner == 0;
        GroupFor(key, owner, anchor).Add(piece);
        order.Add((key, piece));
        Counted(piece, 1);
        if(blobs > KeptBlobsMost || strands > KeptStrandsMost) MakeRoom(piece is KeptBlob, clock.Elapsed.TotalSeconds);
    }

    // Only on overflow. Sent pieces never enter order. Ties go to the least recently fed, then the oldest.
    private void MakeRoom(bool blob, double now) {
        var victim = -1;
        var lowest = 3;
        var oldest = double.MaxValue;
        for(var i = 0; i < order.Count; i++) {
            var piece = order[i].Piece;
            if((piece is KeptBlob) != blob) continue;
            var rank = Priority(piece, now);
            if(rank > lowest || rank == lowest && piece.Updated >= oldest) continue;
            victim = i;
            lowest = rank;
            oldest = piece.Updated;
        }
        TakeAt(victim);
    }

    internal static int Priority(KeptPiece piece, double now) {
        if(piece.Foreign || piece.Fade.Fading) return 0;
        if(piece.InSnapshot) return 2;
        var rank = piece.OnSelf ? 2 : !piece.Floor || piece is KeptBlob { Pool: true } ? 1 : 0;
        var age = now - piece.Updated;
        return age >= 1200 ? 0 : age >= 600 ? Math.Max(0, rank - 1) : rank;
    }

    /// <summary>One of a set a pair sent: it has a most of its own, makes nobody else's give way, and goes with its group.</summary>
    internal void AddSent(KeptGroup group, KeptPiece piece) {
        group.Add(piece);
        Count++;
    }

    internal void Take(string key, KeptPiece piece) {
        for(var i = order.Count - 1; i >= 0; i--) if(order[i].Piece == piece && order[i].Group == key) { TakeAt(i); return; }
    }

    internal void TakeGroup(string key) {
        if(!groups.Remove(key, out var group)) return;
        for(var i = order.Count - 1; i >= 0; i--) {
            if(order[i].Group != key) continue;
            Counted(order[i].Piece, -1);
            group.Remove(order[i].Piece);
            order.RemoveAt(i);
        }
        Count -= group.Count;   // (what was sent)
    }

    /// <summary>What's lying on the floor within that far of there gone. False: nothing was.</summary>
    internal bool TakeFloor(Vector3 at, float reach) {
        bool Near(Vector3 p) => new Vector2(p.X - at.X, p.Z - at.Z).Length() <= reach && MathF.Abs(p.Y - at.Y) < 1.5f;
        bool Lies(KeptPiece piece) {
            if(piece is KeptBlob b) return !b.OnSkin && Near(b.Centre);
            foreach(var p in ((KeptStrand)piece).P) if(p.State == 3 && Near(p.At)) return true;
            return false;
        }
        var any = false;
        for(var i = order.Count - 1; i >= 0; i--) {
            if(!Lies(order[i].Piece) || groups[order[i].Group].Owner != 0) continue;   // (on a body: not swept)
            TakeAt(i);
            any = true;
        }
        return any;
    }

    private double nextFade;
    private bool fading;

    internal void FadeFloor(double now, bool enabled, int drops, int ropes, int pools) {
        if(enabled == fading && (!enabled || now < nextFade)) return;
        fading = enabled;
        nextFade = now + 1;
        for(var i = order.Count - 1; i >= 0; i--) {
            var p = order[i].Piece;
            if(!p.Floor || p.Foreign) continue;
            if(!enabled) { p.Fade = default; continue; }
            var blob = p as KeptBlob;
            var pool = blob?.Pool == true;
            var minutes = blob == null ? ropes : pool ? pools : drops;
            var life = FloorFade.Lifetime(p.Nth, blob?.Stretch.X, pool, minutes);
            p.Fade = p.Fade.Sample(now, now - p.Updated, life, blob == null, pool);
            if(p.Fade.Gone) TakeAt(i);
        }
    }

    /// <summary>Those whose time's up gone - and those with a time, further from you than that.</summary>
    internal void TakeExpired(Vector3 me, float far, double now) {
        for(var i = order.Count - 1; i >= 0; i--)
            if(order[i].Piece is { ExpireAt: < double.MaxValue } p && (now >= p.ExpireAt || Vector3.Distance(me, p.Where) > far)) TakeAt(i);
    }

    /// <summary>What's left of the time theirs have, a tenth of it (this long at least).</summary>
    internal void Shorten(nint shooter, double least, double now) {
        foreach(var (_, p) in order) {
            if(p.Shooter != shooter || p.ExpireAt == double.MaxValue) continue;
            p.ExpireAt = now + Math.Max(least, (p.ExpireAt - now) * 0.1);
            // A new batch must never inherit the shortened lifetime of this one.
            if(p is KeptBlob { Foreign: true } blob) blob.FloorShot = false;
        }
    }

    /// <summary>What's in a group, not sent: gone then at the latest.</summary>
    internal void ExpireBy(string key, double until) {
        foreach(var (g, p) in order) if(g == key) p.ExpireAt = Math.Min(p.ExpireAt, until);
    }

    /// <summary>What landed here stays at least till then.</summary>
    internal void StayTill(string key, double soonest) {
        foreach(var (g, p) in order) if(g == key && p.SyncLocalAt >= 0) p.ExpireAt = Math.Max(p.ExpireAt, soonest);
    }

    /// <summary>What landed here, in a group, after that - not what was sent.</summary>
    internal List<KeptPiece> LandedAfter(string key, double when) {
        var some = new List<KeptPiece>();
        foreach(var (g, p) in order) if(g == key && p.SyncLocalAt > when) some.Add(p);
        return some;
    }

    internal void Clear() {
        groups.Clear();
        order.Clear();
        Count = blobs = strands = 0;
    }

    private void TakeAt(int i) {
        var (key, piece) = order[i];
        order.RemoveAt(i);
        Counted(piece, -1);
        var group = groups[key];
        group.Remove(piece);
        if(group.Count == 0) groups.Remove(key);
    }

    private void Counted(KeptPiece piece, int by) {
        Count += by;
        if(piece is KeptBlob) blobs += by; else strands += by;
    }
}
