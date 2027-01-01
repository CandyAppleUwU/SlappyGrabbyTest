using System;
using System.Linq;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy.Tests;

// A pool's outline (BasinShape), a tub's (TubShape), and when a roast began (RoastSaid).
internal static class Program {
    private static int failed;

    private static void Check(string what, bool ok) {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}");
        if(!ok) failed++;
    }

    private static readonly (string Name, BasinShape Shape)[] Pools = [
        ("round", new(1.85f, 1.85f, 1.85f, .16f, 1.09f, .03f, 1.2f)), ("oval", new(2.9f, 1.6f, 1.6f, .16f, 1.09f, .03f, 1.2f)), ("long", new(3.6f, 1.8f, .45f, .16f, 1.09f, .03f, 1.2f)),
    ];

    /// <summary>Five floats that drift about in a pool of that size for a quarter of an hour, one of them made bigger on the way.</summary>
    private static void Drifting(float size) {
        var pool = Pools[1].Shape; const float dt = 1 / 30f; float over = 0, fast = 0, differ = 0, squeezed = 0;
        for(var run = 0; run < 5; run++) {
            var r = new Random(run); var wide = new[] { 1.1f, .75f, .52f, .55f, .33f }; if(size < 2) for(var i = 0; i < 5; i++) wide[i] *= .55f;
            var home = wide.Select(_ => new Vector2((r.NextSingle() * 2 - 1) * 1.9f, (r.NextSingle() * 2 - 1) * .8f)).ToArray(); var seed = wide.Select(_ => r.NextSingle() * 30).ToArray(); var was = new Vector2[5];
            var (first, later) = (new FloatsApart(), new FloatsApart());
            for(var s = 0; s < 30 * 180; s++) {
                var t = 1000 * run + s * dt; if(s is > 2700 and < 2760) wide[3] *= 1.008f;
                var at = home.Select((h, i) => h + new Vector2(MathF.Sin(t * .083f + seed[i]) + .5f * MathF.Sin(t * .191f + seed[i] * 2), MathF.Cos(t * .071f + seed[i] * 1.7f) + .5f * MathF.Sin(t * .157f + seed[i] * 3)) * (.30f / size)).ToArray();
                Vector2[] On(FloatsApart apart) { apart.Begin(); for(var i = 0; i < 5; i++) apart.Add(i + 1, 7, pool, at[i], Vector2.UnitX, wide[i] / size, wide[i] / size, wide[i] / size, size); apart.Settle(dt); return at.Select((a, i) => pool.Within(a + apart.Of(i + 1), wide[i] / size) * size).ToArray(); }
                var now = On(first); if(s > 1800 && On(later) is var theirs && s > 3600) differ = MathF.Max(differ, now.Zip(theirs, Vector2.Distance).Average());
                // (as one's blown up the others take a moment to get out of its way: they're squeezed, still not gone through)
                var grows = s is > 2700 and < 2900;
                if(s > 450) for(var i = 0; i < 5; i++) { if(!grows) fast = MathF.Max(fast, Vector2.Distance(now[i], was[i]) / dt); for(var j = i + 1; j < 5; j++) { var by = (wide[i] + wide[j] - Vector2.Distance(now[i], now[j])) / (2 * MathF.Min(wide[i], wide[j])); if(grows) squeezed = MathF.Max(squeezed, by); else over = MathF.Max(over, by); } }
                was = now;
            }
        }
        Check($"pool {size * 100:0} %: what drifts there never goes through another ({over * 100:0} % of the smaller one over it at most; {squeezed * 100:0} % while one's blown up)", over < .2f && squeezed < .4f);
        Check($"pool {size * 100:0} %: ...nor faster than anything floats ({fast:0.00} m/s)", fast < .36f);
        Check($"pool {size * 100:0} %: ...and whoever comes later sees them as good as there ({differ * 100:0} cm off on average)", differ < .5f);
        // put down elsewhere: there at once, not over there through the water
        var put = new FloatsApart(); Vector2 Put(Vector2 at) { put.Begin(); put.Add(1, 7, pool, at, Vector2.UnitX, .3f, .3f, .3f, size); put.Settle(dt); return at + put.Of(1); }
        Put(new(-1, 0)); Check($"pool {size * 100:0} %: put down somewhere else, it's there", Vector2.Distance(Put(new(1, .2f)), new(1, .2f)) < .01f);
    }

    private static int Main() {
        var chance = new Random(5);
        foreach(var (name, s) in Pools) {
            Check($"{name}: its middle is in it", s.Off(Vector2.Zero) < -1);
            Check($"{name}: well past each side isn't", new[] { new Vector2(s.Long + 1, 0), new(-s.Long - 1, 0), new(0, s.Wide + 1), new(0, -s.Wide - 1) }.All(p => s.Off(p) > .5f));
            var worst = 0f; var out_ = 0f; var turned = true;
            for(var i = 0; i < 400; i++) {
                var at = new Vector2((chance.NextSingle() * 2 - 1) * s.Long * 1.4f, (chance.NextSingle() * 2 - 1) * s.Wide * 1.4f); if(at.Length() < .3f) continue;
                // the nearest place on its rim: in the middle of that, and in from there is in
                var side = s.Side(at); worst = MathF.Max(worst, MathF.Abs(s.Off(side.At) - s.Thick * .5f)); turned &= s.Off(side.At + side.In * .5f) < 0;
                // whatever's brought within it is
                out_ = MathF.Max(out_, s.Off(s.Within(at, .3f)) + .3f);
            }
            Check($"{name}: the side's where its rim is (off by {worst * 1000:0} mm at most)", worst < .02f);
            Check($"{name}: in from the side is into the water", turned);
            Check($"{name}: what's kept within it stays there (out by {out_ * 1000:0} mm at most)", out_ < .02f);
        }

        // a square tub goes further out to its corners, a round one the same all round
        var square = new TubShape(.96f, 1f, .57f, 6, 1.21f); var round = new TubShape(.86f, .9f, .47f, 0, 1.06f);
        Check("a round tub is as wide everywhere", Enumerable.Range(0, 24).All(i => round.Far(i * MathF.Tau / 24) == 1));
        Check("a square one isn't", square.Far(MathF.PI / 4) is > 1.2f and < 1.4143f && MathF.Abs(square.Far(0) - 1) < .001f);

        // what floats: apart from each other, in the water, the same whoever's asked, still once it's settled
        var pool = Pools[2].Shape; (Vector2 At, float Turn, float Wide, float Long, float Reach)[] floats = [(new(-1, 0), .3f, .57f, .57f, .61f), (new(-.7f, .1f), 1.2f, .38f, .95f, .99f), (new(.9f, -.2f), 2.0f, .53f, 1.04f, .99f), (new(1, 0), 2.0f, .46f, .46f, .48f)];
        Vector2[] Set(bool backwards) {
            var apart = new FloatsApart(); for(var i = 0; i < 600; i++) { apart.Begin(); for(var j = 0; j < floats.Length; j++) { var n = backwards ? floats.Length - 1 - j : j; var f = floats[n]; apart.Add(n + 1, 7, pool, f.At, new(MathF.Cos(f.Turn), MathF.Sin(f.Turn)), f.Wide, f.Long, f.Reach, 1); } apart.Settle(1 / 60f); }
            return Enumerable.Range(0, floats.Length).Select(n => floats[n].At + apart.Of(n + 1)).ToArray();
        }
        var set = Set(false); var other = Set(true); var least = float.MaxValue;
        for(var i = 0; i < set.Length; i++) for(var j = i + 1; j < set.Length; j++) for(var u = -4; u <= 4; u++) for(var v = -4; v <= 4; v++) {
            Vector2 On(int n, int w) { var f = floats[n]; return set[n] + new Vector2(MathF.Cos(f.Turn), MathF.Sin(f.Turn)) * ((f.Long - MathF.Min(f.Wide, f.Long)) * w / 4f); }
            least = MathF.Min(least, Vector2.Distance(On(i, u), On(j, v)) - MathF.Min(floats[i].Wide, floats[i].Long) - MathF.Min(floats[j].Wide, floats[j].Long));
        }
        Check($"four floats that lay over each other don't any more ({least * 100:0} cm between the nearest)", least > -.05f);
        Check("all of them are in the water", set.Select((s, i) => pool.Off(s) + floats[i].Reach).All(o => o < .03f));
        Check($"asked in another order, they're in the same places (within {set.Zip(other, Vector2.Distance).Max() * 100:0} cm)", set.Zip(other, Vector2.Distance).Max() < .12f);

        Drifting(1); Drifting(2);

        // when: told once, the same for as long as it goes on, over midnight too, and a clock that's off doesn't burn it
        const double now = 86400 * 30 - 4;
        var told = RoastSaid.Told(now);
        Check("a roast's beginning: ten seconds on", MathF.Abs(RoastSaid.Ago(told, now + 10, 900) - 10) < .11f);
        Check("over midnight", MathF.Abs(RoastSaid.Ago(told, now + 60, 900) - 60) < .11f);
        Check("a clock that's behind: it's only just begun", RoastSaid.Ago(told, now - 30, 900) == 0);
        Check("a clock hours ahead too", RoastSaid.Ago(told, now + 7200, 900) == 0);
        Check("never told as 0, which says nobody eats", Enumerable.Range(0, 2000).All(i => RoastSaid.Told(now + i * .1) > 0));

        Console.WriteLine(failed == 0 ? "all ok" : $"{failed} failed");
        return failed == 0 ? 0 : 1;
    }
}
