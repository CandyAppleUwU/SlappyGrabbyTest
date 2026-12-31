using System;
using System.Numerics;
using static GrabbySlappy.Tests.Program;

namespace GrabbySlappy.Tests;

internal static class FloorCases {
    private static KeptBlob Drop(float x, float z = 0, float w = 1) =>
        new() { FloorShot = true, Centre = new(x, 0, z), Stretch = new(w, .1f, w), Look = "a" };

    private static void ForeignBatches() {
        var store = new KeptStore();
        KeptBlob Land(double now) {
            var drop = Drop(0);
            drop.Foreign = true;
            drop.Shooter = 123;
            drop.ExpireAt = now + 300;
            if(!FloorDrops.Merge(store, drop, now)) store.Add("f0,0", 0, default, drop);
            return drop;
        }
        var old = Land(0);
        Land(1);
        Check("a stranger's drops within one batch still merge", old.Pool && store.Count == 1);
        store.Shorten(123, 10, 200);
        var fresh = Land(200);
        Land(201);
        Check("a new batch forms its own pool", fresh.Pool && store.Count == 2);
        store.TakeExpired(default, 25, 211);
        Check("only the shortened batch expires early", store.Count == 1 && store.Has("f0,0", fresh));
        store.TakeExpired(default, 25, 501);
        Check("the new batch still expires", store.Count == 0);
    }

    private static void StableSplats() {
        var pieces = new System.Collections.Generic.List<BlobSlot?> { null, null, null, null };
        var map = new int[4];
        void Draw(int first = 0) {
            BlobSlot.Assign(pieces, first, map, static p => p);
            for(var k = 0; k < map.Length; k++)
                if(map[k] >= 0) pieces[map[k]] = new(first, k);
        }
        Draw();
        var store = new KeptStore();
        var pool = Drop(0);
        pool.Slot = pieces[0];
        store.Add("f0,0", 0, default, pool);
        Check("the growing pool retains its own mesh", FloorDrops.Merge(store, Drop(.001f), 1) && pool.Slot == pieces[0]);
        pieces.RemoveAt(1);
        Draw();
        Check("a merged splat leaves the other shapes alone", map[0] == 0 && map[1] == -1 && map[2] == 1 && map[3] == 2);
        pieces.Insert(0, new(-1, 2));
        Draw();
        Check("a landing cannot take a resident's shape", map[1] == 0 && map[2] == 2 && map[3] == 3);
        pieces.Clear();
        pieces.Add(new(-1, 3));
        Draw();
        Check("a free shape follows a shot onto the floor", map[3] == 0 && map[0] == -1);
        pieces.AddRange([null, null, null, new(0, 3), new(4, 3)]);
        Draw(4);
        Check("a moved drop only takes a vacant slot on the next model", map[3] == 5 && map[0] == 4);
        Draw(8);
        Check("strand-only model hides all drops", Array.TrueForAll(map, i => i == -1));
    }

    private static void Run() {
        Fading();
        StableSplats();
        ForeignBatches();
        var store = new KeptStore();
        var b = Drop(-.0001f, 3.9999f);
        var key = FloorDrops.Key(b.Centre);
        store.Add(key, 0, b.Centre, b);
        var hit = Drop(.004f, 4.004f);
        hit.Shooter = 42;
        Check("another shooter stays separate", !FloorDrops.Merge(store, hit, 1));
        hit.Shooter = 0;
        hit.Look = "b";
        Check("another colour stays separate", !FloorDrops.Merge(store, hit, 1));
        hit.Look = "a";
        hit.Centre.Y = .011f;
        Check("a second floor stays separate", !FloorDrops.Merge(store, hit, 1));
        hit.Centre.Y = 0;
        Check("corners across zero: a moving centre changes cell without duplicating the drop",
            FloorDrops.Merge(store, hit, 2) && b.Pool && b.Updated == 2 && store.Count == 1 &&
            store.Find(key) == null && store.Has("f0,1", b) && MathF.Abs(b.Stretch.X * b.Stretch.Z - 2) < .0001f);
        bool Joins(float gap, float width, float height = 0, bool turn = false) {
            var pair = new KeptStore();
            var target = Drop(3.95f, 0, 10);
            target.Stretch.Z = 16;
            if(turn) target.Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
            pair.Add("f0,0", 0, target.Centre, target);
            var next = Drop(3.95f + gap, 0, width);
            next.Centre.Y = height;
            return FloorDrops.Merge(pair, next, 2);
        }
        Check("both radii count across a cell boundary", !Joins(.067f, 1) && Joins(.067f, 2));
        Check("the long axis turns with the pool", !Joins(.09f, 2) && Joins(.09f, 2, turn: true));
        Check("four centimetres up at most", Joins(.09f, 2, .04f, true) && !Joins(.09f, 2, .0401f, true));
        var slope = Drop(0, 0, 10);
        var hillside = new KeptStore();
        hillside.Add("f0,0", 0, default, slope);
        var uphill = Drop(.035f);
        uphill.Centre.Y = .0201f;
        Check("over 2 cm up at 3.5 cm across stays separate", !FloorDrops.Merge(hillside, uphill, 2));
        uphill.Centre.Y = .02f;
        Check("a 20:35 slope joins without lifting the pool", FloorDrops.Merge(hillside, uphill, 3) && slope.Centre.Y == 0);
        uphill.Centre = new(.02f, .015f, 0);
        Check("height follows centre distance rather than pool diameter", !FloorDrops.Merge(hillside, uphill, 4));
        b.Stretch = new(20, .1f, 20);
        Check("a full pool leaves the next drop separate", !FloorDrops.Merge(store, hit, 3));
        b.Stretch = Vector3.One;
        b.FloorShot = false;
        Check("drip and push-out pools have their own growers", !FloorDrops.Merge(store, hit, 3));
        Check("a pool drops a rank after ten minutes", KeptStore.Priority(b, 601) == 1 && KeptStore.Priority(b, 602) == 0);
        store.Clear();
        var mine = new KeptBlob { OnSkin = true, OnSelf = true };
        Check("unsent body marks age twice", KeptStore.Priority(mine, 599) == 2 && KeptStore.Priority(mine, 600) == 1 && KeptStore.Priority(mine, 1200) == 0);
        mine.InSnapshot = true;
        Check("a sent mark stays protected", KeptStore.Priority(mine, 1201) == 2);
        mine.Foreign = true;
        Check("a stranger's mark stays low even on me", KeptStore.Priority(mine, 1) == 0);
        mine.Foreign = false;
        store.Add("b7", 7, default, mine);
        for(var i = 0; i < KeptStore.KeptBlobsMost; i++) store.Add(key, 0, default, Drop(0));
        Check("floor spam leaves a protected mark alone", store.Count == KeptStore.KeptBlobsMost && store.Has("b7", mine));
    }

    private static void Fading() {
        var store = new KeptStore();
        var b = Drop(0, 0, 2);
        var rope = new KeptStrand();
        var body = new KeptBlob { OnSkin = true };
        var foreign = new KeptBlob { Foreign = true };
        store.Add("f0,0", 0, default, b);
        store.Add("f0,0", 0, default, rope);
        store.Add("f0,0", 0, default, foreign);
        store.Add("b1", 1, default, body);
        void Step(double t, bool enabled = true) => store.FadeFloor(t, enabled, 1, 2, 3);
        foreach(var (size, pool, max) in new (float?, bool, int)[] { (2, false, 30), (null, false, 40), (10, true, 60) }) {
            double Life(int minutes) => FloorFade.Lifetime(1, size, pool, minutes);
            Check($"floor timer clamps to 1 through {max} minutes", Life(0) == Life(1) && Life(120) == Life(max) && Life(max - 1) < Life(max));
        }
        var life = FloorFade.Lifetime(b.Nth, b.Stretch.X, false, 1);
        Step(life * .4);
        Check("no change in the first half", b.Fade == default);
        var now = life * .8;
        Step(now - 1);
        Step(now);
        var width = b.Stretch.X * b.Fade.Scale(now);
        Check("only a drop is shrinking", b.Fade.Fading && width > 0 && width < 2 && rope.Fade == default);
        Check("a new drop restores only the remaining area", FloorDrops.Merge(store, Drop(0), now) &&
            MathF.Abs(b.Stretch.X * b.Stretch.Z - width * width - 1) < .0001 &&
            MathF.Abs(b.Stretch.X * b.Fade.Scale(now) - width) < .0001 && b.Fade.Scale(now + 1) == 1);
        Step(now + 70);
        Check("the new pool uses the longer timer", b.Pool && b.Fade == default && store.Has("f0,0", b));
        Step(now + 150);
        Check("old rope gone and the fading pool is low", !store.Has("f0,0", rope) && b.Fade.Fading && KeptStore.Priority(b, now + 150) == 0);
        Step(now + 150, false);
        Check("off restores an existing pool", b.Fade == default);
        Step(now + 500);
        Check("only local floor marks expire", b.Fade.Gone && store.Count == 2 && store.Has("b1", body) && store.Has("f0,0", foreign));

        var h = Headless.Start();
        var owner = Headless.Someone("Other", 1, default).Address;
        var key = (int)h.Call("puddles.RemotePoolKey", owner, 0)!;
        // The local simulation can land first, before the pair sends a width.
        h.Call("puddles.DripIntoPool", key, Vector3.Zero, 1f, owner);
        h.Call("keptFluid.store.FadeFloor", 100000d, true, 1, 1, 1);
        bool Hidden(float x, float size, float y = 0) => (bool)h.Call("puddles.AlreadyFaded", key, new Vector3(x, y, 0), size)!;
        Check("a drip-first pool ignores a stale report", Hidden(0, 2));
        Check("a moved or larger puddle can return", !Hidden(1, 2) && !Hidden(0, 2, .21f) && !Hidden(0, 3));
        h.Call("puddles.DripIntoPool", key, Vector3.Zero, 0f, owner);
        Check("a newly reported pool is tracked again", !Hidden(0, 2));
    }
}
