using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Who's on the screen and still can't be seen: behind a wall, on another floor. Told by the picture itself, by how far off what's drawn there is.</summary>
// (One of them is looked at in each picture; the answer comes a few pictures later, nothing waits for it. A wide berth all round them has to be
// covered by something well before them, twice in a row. Then they're left out for as long as neither they nor the camera have moved and it's been
// looked at again not long ago: the moment one of these isn't so they're posed as ever, without waiting for another look.
// No game in here.)
internal sealed class HiddenPeople {
    /// <summary>Somebody who may be: where they stand, how big they are.</summary>
    internal readonly record struct Person(nint Who, Vector3 At, float Scale);
    /// <summary>A look at one of them. Centre, Radius: on the screen, 0 to 1 each way, and as a share of its height.</summary>
    internal sealed record Look(nint Who, Vector3 At, float Scale, Vector3 Eye, Vector2 Centre, float Radius, float Aspect, long Asked);

    internal const float Nearest = 4;              // (m from the camera: nobody nearer is looked at)
    private const float Round = .5f;               // (m: so much further out than they are has to be covered too - they move, and what they hold sticks out)
    private const float Half = .45f, Tall = 1.9f;  // (half as wide as somebody is, and how tall)
    private const float Before = .8f;              // (m: what covers them is that much nearer than their middle - not their own hair, nor whoever's in their arms)
    private const float Moved = .3f, EyeMoved = .05f;   // (m: since it was looked at)
    private const long Again = 350, Lasts = 900, Visible = 1500;   // (ms: looked at again, no good any more, and whoever can be seen)
    private const int Twice = 2;

    private sealed class Known { public Vector3 At, Eye; public long Said = long.MinValue / 2, Asked = long.MinValue / 2; public int Covered; }
    private readonly Dictionary<nint, Known> known = new();
    private readonly Look?[] asked = new Look?[16];
    private int next;
    private Vector3 eye;
    private long now;

    internal int Count { get; private set; }

    internal void Forget() { known.Clear(); Array.Clear(asked); Count = 0; }

    /// <summary>They can't be seen where they stand now, from there.</summary>
    internal bool Is(nint who, Vector3 at, Vector3 from) => known.TryGetValue(who, out var k) && Holds(k, at, from);

    private bool Holds(Known k, Vector3 at, Vector3 from) => k.Covered >= Twice && now - k.Said < Lasts && Vector3.DistanceSquared(at, k.At) < Moved * Moved && Vector3.DistanceSquared(from, k.Eye) < EyeMoved * EyeMoved;

    /// <summary>(Once a frame) who's there, and from where they're seen. Given back: whoever's to be looked at now.</summary>
    /// <param name="project">A place in the world on the screen, 0 to 1 each way. Null: behind the camera.</param>
    internal Look? Step(IReadOnlyList<Person> people, Vector3 from, float aspect, long time, Func<Vector3, Vector2?> project) {
        (eye, now, Count) = (from, time, 0);
        Look? best = null;
        var due = 0L;
        foreach(var one in people) {
            if(Vector3.Distance(one.At, from) < Nearest) { known.Remove(one.Who); continue; }
            if(!known.TryGetValue(one.Who, out var k)) known[one.Who] = k = new();
            if(Holds(k, one.At, from)) Count++;
            // (whoever's covered first, they're the ones it's no good for after a while; then whoever hasn't been looked at longest)
            var late = now - k.Asked - (k.Covered > 0 ? Again : Visible);
            if(late < 0 || best != null && late <= due || At(one, project, aspect) is not { } look) continue;
            (best, due) = (look, late);
        }
        if(best != null) known[best.Who].Asked = now;   // (before the old ones go: whoever has just come was never asked for)
        if(known.Count > people.Count + 16) foreach(var who in new List<nint>(known.Keys)) if(now - known[who].Asked > 5000) known.Remove(who);
        if(best == null) return null;
        return asked[next++ % asked.Length] = best;
    }

    private Look? At(in Person one, Func<Vector3, Vector2?> project, float aspect) {
        var middle = one.At + Vector3.UnitY * (Tall / 2 * one.Scale);
        var (half, _) = Box(one.Scale);
        var up = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(Vector3.Cross(middle - eye, Vector3.UnitY)), middle - eye));
        if(project(middle) is not { } centre || project(middle + up * half) is not { } top) return null;
        var radius = ((top - centre) * new Vector2(aspect, 1)).Length();
        return radius is > .004f and < 1 && float.IsFinite(radius) ? new(one.Who, one.At, one.Scale, eye, centre, radius, aspect, now) : null;
    }

    private static (float Up, float Side) Box(float scale) => (Tall / 2 * scale + Round, Half * scale + Round);

    /// <summary>What was seen there. <paramref name="places"/>: where in the world each of so many places is, each way from the top left. Not there: sky.</summary>
    /// <param name="centre">Where on the screen it was looked: that tells whose it is.</param>
    internal void Saw(Vector2 centre, int side, Func<int, int, Vector3?> places) {
        Look? look = null;
        foreach(var one in asked) if(one != null && Vector2.DistanceSquared(one.Centre, centre) < 1e-9f && (look == null || one.Asked > look.Asked)) look = one;
        if(look == null || !known.TryGetValue(look.Who, out var k)) return;
        // (another look, from elsewhere: that begins anew)
        if(Vector3.DistanceSquared(k.At, look.At) > Moved * Moved || Vector3.DistanceSquared(k.Eye, look.Eye) > EyeMoved * EyeMoved) k.Covered = 0;
        (k.At, k.Eye, k.Said) = (look.At, look.Eye, look.Asked);
        k.Covered = Covers(look, side, places) ? k.Covered + 1 : 0;
    }

    internal static bool Covers(Look look, int side, Func<int, int, Vector3?> places) {
        var middle = look.At + Vector3.UnitY * (Tall / 2 * look.Scale);
        var far = Vector3.Distance(middle, look.Eye);
        var way = (middle - look.Eye) / far;
        var (up, out_) = Box(look.Scale);
        var most = far - Before * MathF.Max(1, look.Scale);
        var seen = 0;
        for(var y = 0; y < side; y++) for(var x = 0; x < side; x++) {
            var at = new Vector2((x + .5f) / side * 2 - 1, (y + .5f) / side * 2 - 1);
            if(MathF.Abs(at.X) * up > out_) continue;
            var on = look.Centre + at * look.Radius / new Vector2(look.Aspect, 1);
            if(on.X < 0 || on.Y < 0 || on.X >= 1 || on.Y >= 1) continue;      // (off the screen: nobody sees that either)
            if(places(x, y) is not { } there || Vector3.Dot(there - look.Eye, way) > most) return false;
            seen++;
        }
        return seen >= 24;
    }
}
