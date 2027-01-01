using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GrabbySlappy;

// Who's behind a wall (source/HiddenPeople.cs), in rooms made of boxes: what the picture would say of them is worked out here, the answer
// comes three pictures later as it does in the game. What may never be: somebody left out who can be seen.
internal static class Program {
    private readonly record struct Box(Vector3 Low, Vector3 High);
    private const float Fov = 50, Aspect = 16f / 9, Dt = 1 / 45f;
    private static int bad;
    private static void Check(bool good, string what) { Console.WriteLine($"{(good ? "ok  " : "BAD ")} {what}"); if(!good) bad++; }

    private sealed class Stage {
        public List<Box> Walls = new();
        public List<(Vector3 At, float Scale)> People = new();
        public Vector3 Eye = new(0, 1.6f, 0), To = new(0, 1.2f, 10);
        public readonly HiddenPeople Hidden = new();
        public long Now = 1000; public int Looks;
        private readonly Queue<(int At, HiddenPeople.Look Look, Vector3?[] Places)> coming = new();
        private int frame;

        private (Vector3 F, Vector3 R, Vector3 U, float T) View() { var f = Vector3.Normalize(To - Eye); var r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY)); return (f, r, Vector3.Cross(r, f), MathF.Tan(Fov * MathF.PI / 360)); }
        private Vector2? Project(Vector3 p) { var (f, r, u, t) = View(); var d = p - Eye; var z = Vector3.Dot(d, f); return z < .1f ? null : new Vector2(Vector3.Dot(d, r) / (z * t * Aspect) * .5f + .5f, .5f - Vector3.Dot(d, u) / (z * t) * .5f); }
        private Vector3 Ray(Vector2 on) { var (f, r, u, t) = View(); return Vector3.Normalize(f + r * ((on.X * 2 - 1) * t * Aspect) + u * ((1 - on.Y * 2) * t)); }

        private static float? Hit(Box b, Vector3 from, Vector3 way) {
            float near = 0, far = 1e9f;
            for(var i = 0; i < 3; i++) {
                if(MathF.Abs(way[i]) < 1e-7f) { if(from[i] < b.Low[i] || from[i] > b.High[i]) return null; continue; }
                float a = (b.Low[i] - from[i]) / way[i], c = (b.High[i] - from[i]) / way[i]; if(a > c) (a, c) = (c, a);
                near = MathF.Max(near, a); far = MathF.Min(far, c);
            }
            return near <= far && near > 1e-4f ? near : null;
        }
        // (a body: a box as wide as its shoulders - how it's seen here, not how it's judged there)
        private static Box Body(Vector3 at, float s) => new(at + new Vector3(-.25f, 0, -.15f) * s, at + new Vector3(.25f, 1.75f, .15f) * s);

        private Vector3? Seen(Vector2 on) {
            var way = Ray(on); var best = float.MaxValue;
            foreach(var w in Walls) if(Hit(w, Eye, way) is { } d) best = MathF.Min(best, d);
            foreach(var (at, s) in People) if(Hit(Body(at, s), Eye, way) is { } d) best = MathF.Min(best, d);
            return best < 1e8f ? Eye + way * best : null;
        }

        /// <summary>Any of them can really be seen.</summary>
        public bool Visible(int i) {
            var (at, s) = People[i]; var body = Body(at, s);
            for(var x = 0; x <= 8; x++) for(var y = 0; y <= 16; y++) {
                var p = Vector3.Lerp(new(body.Low.X, body.Low.Y, at.Z), new(body.High.X, body.High.Y, at.Z), 0) + new Vector3(x / 8f * (body.High.X - body.Low.X), y / 16f * (body.High.Y - body.Low.Y), 0);
                var d = p - Eye; var far = d.Length(); if(Walls.All(w => Hit(w, Eye, d / far) is not { } h || h > far)) return true;
            }
            return false;
        }

        public void Frame() {
            frame++; Now += (long)(Dt * 1000);
            while(coming.Count > 0 && coming.Peek().At <= frame) { var (_, look, places) = coming.Dequeue(); Hidden.Saw(look.Centre, 32, (x, y) => places[y * 32 + x]); }
            var people = People.Select((p, i) => new HiddenPeople.Person(100 + i, p.At, p.Scale)).ToList();
            if(Hidden.Step(people, Eye, Aspect, Now, Project) is { } asked) {
                Looks++; var places = new Vector3?[32 * 32];
                for(var y = 0; y < 32; y++) for(var x = 0; x < 32; x++) { var on = asked.Centre + new Vector2((x + .5f) / 32 * 2 - 1, (y + .5f) / 32 * 2 - 1) * asked.Radius / new Vector2(Aspect, 1); places[y * 32 + x] = on.X is < 0 or > 1 || on.Y is < 0 or > 1 ? null : Seen(on); }
                coming.Enqueue((frame + 3, asked, places));
            }
        }
        public bool Left(int i) => Hidden.Is(100 + i, People[i].At, Eye);
        /// <summary>For so long: how often somebody was left out who could be seen, and how often they were left out.</summary>
        public (int Wrong, int Out) Run(float seconds, Action<float>? each = null) {
            int wrong = 0, out_ = 0;
            for(var t = 0f; t < seconds; t += Dt) { each?.Invoke(t); Frame(); for(var i = 0; i < People.Count; i++) if(Left(i)) { out_++; if(Visible(i)) wrong++; } }
            return (wrong, out_);
        }
    }

    private static Box Wall(float x0, float x1, float y0, float y1, float z) => new(new(x0, y0, z), new(x1, y1, z + .15f));

    private static int Main() {
        // (a crowd that leaves, another that comes: who's known from before is forgotten, never whoever's to be looked at now)
        try {
            var crowd = new HiddenPeople(); var on = new Vector2(.5f, .5f); var time = 1000L; var looked = new HashSet<nint>();
            for(var wave = 0; wave < 6; wave++) for(var i = 0; i < 400; i++) { time += 22; var there = Enumerable.Range(0, wave % 2 == 0 ? 40 : 5).Select(n => new HiddenPeople.Person(1000 * (wave + 1) + n, new(n % 7 - 3, 0, 8 + n % 5), 1)).ToList(); if(crowd.Step(there, new(0, 1.6f, 0), Aspect, time, p => on + new Vector2(p.X, -p.Y) * .05f) is { } look) looked.Add(look.Who); }
            Check(looked.Count == 3 * 40 + 3 * 5, $"crowds come and go: everybody's looked at, {looked.Count} of 135");
        } catch(KeyNotFoundException ex) { Check(false, "crowds come and go: " + ex.Message); }
        var s = new Stage(); s.People.Add((new(0, 0, 9), 1));
        var (wrong, left) = s.Run(3); Check(left == 0, "stood there in the open: posed");

        s = new Stage(); s.Walls.Add(Wall(-4, 4, 0, 4, 6)); s.People.Add((new(0, 0, 9), 1));
        var at = -1f; s.Run(3, t => { if(at < 0 && s.Left(0)) at = t; }); Check(at is > .2f and < 1.2f, $"behind a wall: left out after {at:0.00} s"); Check(s.Left(0), "...and still");

        foreach(var (name, wall) in new[] { ("a pillar", Wall(-.35f, .35f, 0, 4, 6)), ("a counter", Wall(-4, 4, 0, 1.1f, 6)), ("a lintel, their legs to be seen", Wall(-4, 4, .9f, 4, 6)), ("the edge of a wall, an arm's length from being seen", Wall(-4, .45f, 0, 4, 6)) }) {
            s = new Stage(); s.Walls.Add(wall); s.People.Add((new(0, 0, 9), 1)); (_, left) = s.Run(3); Check(left == 0, $"behind {name}: posed");
        }

        s = new Stage(); s.Walls.Add(Wall(-4, 4, 0, 4, 6)); s.People.Add((new(0, 0, 9), 1)); s.Run(2);
        (wrong, left) = s.Run(3, t => s.People[0] = (new(t * 6, 0, 9), 1)); Check(wrong == 0, "runs out from behind it, 6 m a second: posed before any of them's to be seen");
        s = new Stage(); s.Walls.Add(Wall(-4, 4, 0, 4, 6)); s.People.Add((new(3.1f, 0, 9), 1)); s.Run(2);
        (wrong, left) = s.Run(3, t => s.People[0] = (new(3.1f + t * 1.5f, 0, 9), 1)); Check(wrong == 0, "walks out from near its edge: the same");

        s = new Stage(); s.Walls.Add(Wall(-4, 4, 0, 4, 2)); s.People.Add((new(0, 0, 14), 1)); s.Run(2); Check(s.Left(0), "a wall close to the camera, them far behind it: left out");
        (wrong, left) = s.Run(3, t => s.Eye = new(t * 2.5f, 1.6f, 0)); Check(wrong == 0, "...the camera goes round it: posed before any of them's to be seen");
        s = new Stage(); s.Walls.Add(Wall(-4, 4, 0, 4, 2)); s.People.Add((new(0, 0, 14), 1)); s.Run(2);
        (wrong, left) = s.Run(40, t => s.Eye = new(t * .04f, 1.6f, 0)); Check(wrong == 0, "...ever so slowly: the same");

        s = new Stage(); s.Walls.Add(Wall(-4, 4, 0, 4, 6)); s.People.Add((new(0, 0, 9), 1)); s.Run(2); s.Walls.Clear();
        var back = 0f; for(var t = 0f; t < 3 && s.Left(0); t += Dt) { s.Frame(); back = t; } Check(back < .7f, $"the wall itself goes (a door opened): posed again after {back:0.00} s");

        // (a house: three rooms behind one another, twenty-four people in them, one of them big and one small)
        var random = new Random(4); s = new Stage { Eye = new(0, 1.7f, -2) }; s.Walls.Add(Wall(-9, 1, 0, 4, 6)); s.Walls.Add(Wall(2.2f, 9, 0, 4, 6)); s.Walls.Add(Wall(-9, 9, 3.2f, 4, 6)); s.Walls.Add(Wall(-2, 9, 0, 4, 11));
        for(var i = 0; i < 24; i++) s.People.Add((new(random.NextSingle() * 12 - 6, 0, 3 + random.NextSingle() * 14), i == 3 ? 1.6f : i == 4 ? .45f : 1));
        (wrong, left) = s.Run(4); var can = Enumerable.Range(0, 24).Count(i => !s.Visible(i)); var out_ = Enumerable.Range(0, 24).Count(s.Left);
        Check(wrong == 0, $"24 people in a house, 4 s: nobody left out who can be seen ({can} can't be, {out_} of them left out, {s.Looks} looks)"); Check(out_ >= can * .6f, "...and most of those who can't be");
        var ways = s.People.Select(_ => random.NextSingle() * MathF.Tau).ToArray();
        (wrong, left) = s.Run(30, t => { for(var i = 0; i < 24; i++) { if(random.Next(90) == 0) ways[i] = random.Next(3) == 0 ? random.NextSingle() * MathF.Tau : float.NaN; if(float.IsNaN(ways[i])) continue; var p = s.People[i].At + new Vector3(MathF.Cos(ways[i]), 0, MathF.Sin(ways[i])) * (2.4f * Dt); if(p.X is > -8 and < 8 && p.Z is > 2 and < 17) s.People[i] = (p, s.People[i].Scale); } });
        Check(wrong == 0, $"...walking about for half a minute: nobody left out who can be seen ({wrong}; {left / (30 / Dt):0.0} left out on average)");

        Console.WriteLine(bad == 0 ? "all good" : $"{bad} bad"); return bad;
    }
}
