using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyProps;

/// <summary>What floats in the same water keeps out of each other's way: each is a bar with round ends, seen from above, and two that would overlap move over by half of it each. Worked out anew from where they'd drift to, so it's the same on every screen.</summary>
public sealed class FloatsApart {
    // (in the pool's own metres: where it would be, which way it lies, half how wide, how far its ends' middles are from its own)
    private struct One { public long Id, Pool; public Vector2 At, To, Along; public float Wide, Ends, Reach; public BasinShape Shape; }
    private One[] all = new One[8]; private int count; private readonly Dictionary<long, Vector2> by = new();

    public void Begin() => count = 0;
    /// <param name="wide">Half how wide it is.</param><param name="long_">Half how long.</param><param name="reach">How far in from the water's edge its middle has to stay.</param>
    public void Add(long id, long pool, in BasinShape shape, Vector2 at, Vector2 along, float wide, float long_, float reach) {
        if(count == all.Length) Array.Resize(ref all, count * 2); var round = MathF.Min(wide, long_);
        all[count++] = new One { Id = id, Pool = pool, Shape = shape, At = at, To = at, Along = along, Wide = round, Ends = MathF.Max(0, long_ - round), Reach = reach };
    }
    /// <summary>All of them moved over, a bit at a time.</summary>
    public void Settle(float dt) {
        for(var turn = 0; turn < 10; turn++) {
            var moved = false;
            for(var i = 0; i < count; i++) for(var j = i + 1; j < count; j++) if(all[i].Pool == all[j].Pool) moved |= Part(ref all[i], ref all[j]);
            if(!moved) break; for(var i = 0; i < count; i++) all[i].To = all[i].Shape.Within(all[i].To, all[i].Reach);
        }
        var k = 1 - MathF.Exp(-dt * 1.8f); if(by.Count > count + 16) by.Clear();
        for(var i = 0; i < count; i++) { var to = all[i].To - all[i].At; by[all[i].Id] = by.TryGetValue(all[i].Id, out var had) ? had + Slow((to - had) * k, dt * Fastest) : to; }
    }
    // (many of them close together: which goes to which side can change all at once. They drift over, they don't shoot across)
    private const float Fastest = .28f;
    private static Vector2 Slow(Vector2 by, float most) => by.Length() is var far && far > most ? by * (most / far) : by;
    /// <summary>How far that one's moved over by now.</summary>
    public Vector2 Of(long id) => by.GetValueOrDefault(id);
    public void Clear() { count = 0; by.Clear(); }

    private static bool Part(ref One a, ref One b) {
        // (the two nearest places on their middle lines, a few steps of it)
        float s = 0, t = 0; for(var i = 0; i < 4; i++) { t = Math.Clamp(Vector2.Dot(a.To + a.Along * s - b.To, b.Along), -b.Ends, b.Ends); s = Math.Clamp(Vector2.Dot(b.To + b.Along * t - a.To, a.Along), -a.Ends, a.Ends); }
        var way = a.To + a.Along * s - (b.To + b.Along * t); var far = way.Length(); var over = a.Wide + b.Wide - far; if(over <= .002f) return false;
        // (right on top of each other: apart by their numbers, the same everywhere)
        way = far > .01f ? way / far : a.Along.Y * b.Along.X - a.Along.X * b.Along.Y is var side && MathF.Abs(side) > .1f ? new Vector2(-b.Along.Y, b.Along.X) : new Vector2(-a.Along.Y, a.Along.X);
        a.To += way * (over * .5f); b.To -= way * (over * .5f); return true;
    }
}
