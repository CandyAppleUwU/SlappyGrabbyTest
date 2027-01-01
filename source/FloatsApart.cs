using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyProps;

/// <summary>What floats in the same water keeps out of each other's way: each is a bar with round ends, seen from above, that goes from where it is towards where it would drift to, and is held up by whatever's in between. Never through another: they go round, or stay beside it.</summary>
public sealed class FloatsApart {
    // (in the pool's own metres: where it would be, which way it lies, half how wide, how far its ends' middles are from its own)
    private struct One { public long Id, Pool; public Vector2 At, To, Along; public float Wide, Ends, Reach, Size; public BasinShape Shape; }
    private One[] all = new One[8]; private int count, round;
    private struct Is { public Vector2 At, Home; public int Seen; }
    private readonly Dictionary<long, Is> now = new(); private readonly List<long> gone = [];

    public void Begin() { count = 0; round++; }
    /// <param name="wide">Half how wide it is.</param><param name="long_">Half how long.</param><param name="reach">How far in from the water's edge its middle has to stay.</param>
    /// <param name="size">How big the pool is: they go as fast in a big one as in a small one, seen from beside it.</param>
    public void Add(long id, long pool, in BasinShape shape, Vector2 at, Vector2 along, float wide, float long_, float reach, float size) {
        if(count == all.Length) Array.Resize(ref all, count * 2); var thick = MathF.Min(wide, long_);
        all[count++] = new One { Id = id, Pool = pool, Shape = shape, At = at, To = at, Along = along, Wide = thick, Ends = MathF.Max(0, long_ - thick), Reach = reach, Size = MathF.Max(size, .05f) };
    }
    /// <summary>All of them a moment on.</summary>
    public void Settle(float dt) {
        // (one that's come, or been put elsewhere: straight to where there's room for it, those that are there already stay where they are)
        var fresh = false;
        for(var i = 0; i < count; i++) {
            ref var a = ref all[i]; var there = now.TryGetValue(a.Id, out var had) && Vector2.Distance(had.Home, a.At) * a.Size < Put; fresh |= !there; if(there) a.To = had.At;
        }
        if(fresh) Part(40);
        for(var i = 0; i < count; i++) if(!now.TryGetValue(all[i].Id, out var had) || Vector2.Distance(had.Home, all[i].At) * all[i].Size >= Put) now[all[i].Id] = new Is { At = all[i].To };
        // a little of the way home, out of what's in between from there, and slowly over to that
        for(var i = 0; i < count; i++) { ref var a = ref all[i]; var at = now[a.Id].At; a.To = at + Slow(a.Shape.Within(a.At, a.Reach) - at, MathF.Min(Ahead / a.Size, a.Wide * .5f)); }
        Part(12); var k = 1 - MathF.Exp(-dt * 1.8f);
        for(var i = 0; i < count; i++) { ref var a = ref all[i]; var at = now[a.Id].At; now[a.Id] = new Is { At = at + Slow((a.To - at) * k, dt * Fastest / a.Size), Home = a.At, Seen = round }; }
        if(now.Count > count) { gone.Clear(); foreach(var (id, one) in now) if(one.Seen != round) gone.Add(id); foreach(var id in gone) now.Remove(id); }
    }
    // (metres: moved further than that at once, it's been put there; how far ahead it's looked for what's in the way. And metres a second)
    private const float Put = .30f, Ahead = .10f, Fastest = .28f;
    private static Vector2 Slow(Vector2 by, float most) => by.Length() is var far && far > most ? by * (most / far) : by;
    /// <summary>How far that one is by now from where it would be by itself.</summary>
    public Vector2 Of(long id) => now.TryGetValue(id, out var one) ? one.At - one.Home : default;
    public void Clear() { count = 0; now.Clear(); }

    private void Part(int turns) {
        for(var turn = 0; turn < turns; turn++) {
            var moved = false;
            for(var i = 0; i < count; i++) for(var j = i + 1; j < count; j++) if(all[i].Pool == all[j].Pool) moved |= Part(ref all[i], ref all[j]);
            for(var i = 0; i < count; i++) all[i].To = all[i].Shape.Within(all[i].To, all[i].Reach); if(!moved) break;
        }
    }
    private static bool Part(ref One a, ref One b) {
        // (the two nearest places on their middle lines, a few steps of it)
        float s = 0, t = 0; for(var i = 0; i < 4; i++) { t = Math.Clamp(Vector2.Dot(a.To + a.Along * s - b.To, b.Along), -b.Ends, b.Ends); s = Math.Clamp(Vector2.Dot(b.To + b.Along * t - a.To, a.Along), -a.Ends, a.Ends); }
        var way = a.To + a.Along * s - (b.To + b.Along * t); var far = way.Length(); var over = a.Wide + b.Wide - far; if(over <= .002f) return false;
        // (right on top of each other: apart by their numbers, the same everywhere)
        way = far > .01f ? way / far : a.Along.Y * b.Along.X - a.Along.X * b.Along.Y is var side && MathF.Abs(side) > .1f ? new Vector2(-b.Along.Y, b.Along.X) : new Vector2(-a.Along.Y, a.Along.X);
        a.To += way * (over * .5f); b.To -= way * (over * .5f); return true;
    }
}
