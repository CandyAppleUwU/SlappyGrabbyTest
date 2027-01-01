using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How somebody's in a pool. (Sent as a number: only new ones at the end)</summary>
internal enum SwimWay { Swim, Stand, Float, Edge }
/// <summary>How they got in, or out; what they've done there. (Sent as a number)</summary>
internal enum SwimDoes { Climb, Bomb, Dive, Splash }
/// <summary>What a pair says of themselves in a pool: how, how much they've done there, what that was last.</summary>
/// <param name="Arms">Sat on its side: their hands beside them on it. Legs: an emote has their legs too.</param>
internal readonly record struct SwimSaid(SwimWay Way, int Count, SwimDoes Does, bool Arms = false, bool Legs = false);

// A pool's sides are only drawn: the game lets anybody walk in and out. So whoever's root is in one is in it, on every screen, with nothing said about it; what's told is only how they like to be in there, and what they jumped in like.
/// <summary>Who's in a pool, and what they do there.</summary>
internal sealed class Swimmers(GameParts parts, GameHub games, Pools pools, WaterFx fx) : Game(parts, games) {
    /// <summary>Whoever's sat on one's side.</summary>
    internal PoolSide Side { get; } = new(parts, games);
    /// <summary>The game's own way of swimming.</summary>
    internal SwimLoops Loops { get; } = new(parts);
    private readonly WadeSteps steps = new(() => Data.GameData.Repositories["ffxiv"].Version);
    internal sealed class Swimmer {
        internal long Pool { get; set; }
        internal bool In { get; set; } internal bool Seen { get; set; } internal bool Bodiless { get; set; }   // (the last: being drawn anew)
        internal float W { get; set; }                                      // (how much of them is ours)
        internal SwimWay Way { get; set; }
        internal float Phase { get; set; } internal float Speed { get; set; } internal Vector3 Going { get; set; } internal Vector3 Was { get; set; }
        internal float Wet { get; set; }                                    // (seconds they still drip)
        // on their way over the side: since when, how, from where, whether they've hit the water
        internal double HopAt { get; set; } = -9; internal SwimDoes Hop { get; set; } internal Vector3 From { get; set; } internal bool Hit { get; set; }
        internal int Count { get; set; } = -1; internal double ThrewAt { get; set; } = -9; internal bool Throws { get; set; } internal bool Settles { get; set; }   // (water in their hands still; into the way they swim, by the game's own getting in)
        internal SwimPose Shown { get; set; } internal float Since { get; set; } = 9;   // (what they were posed as last, for how long now)
        internal bool Arms { get; set; } internal bool Legs { get; set; }   // (SwimSaid)
        internal bool Tall { get; set; }                                    // (they can stand in it)
        internal float Hops(double now) => (float)(now - HopAt) / Long(Hop);
    }
    internal enum SwimPose { None, Swim, Tread, Float, Edge, Hop }
    internal static float Long(SwimDoes how) => how switch { SwimDoes.Bomb => 1.10f, SwimDoes.Dive => 1.0f, _ => .95f };
    internal Dictionary<nint, Swimmer> All { get; } = ByAddress.Map<Swimmer>();
    internal bool Any => All.Count > 0;

    private SwimWay mine; private int did; private SwimDoes last; private double lastAt = -99;
    private string wish = string.Empty; private SwimDoes wishHow; private Vector3 wishTo; private double wishTill; private bool wishOut, wishEdge;

    /// <summary>You're in one.</summary>
    internal Swimmer? You => SelfActor() is { } me && All.TryGetValue(me.Address, out var s) && s.In ? s : null;
    internal SwimWay Mine { get => mine; set => mine = value; }

    /// <summary>Into it: over to its side first, then in, like that.</summary>
    internal void GetIn(RpItem item, SwimDoes how, bool edge = false) {
        if(SelfActor() is not { } me || pools.Of(item.P.Id) is not { } pool) return;
        if(Games.Around.HasYou) { rpSaid = "Get up first."; return; }
        var own = pool.In(me.Position); var at = new Vector2(own.X, own.Y); if(at.LengthSquared() < .01f) at = Vector2.UnitY;
        // (a cannonball goes further in than somebody who climbs)
        var side = pool.Shape.Side(at); var to = side.At + side.In * ((how == SwimDoes.Climb ? edge ? .40f : .85f : 1.35f) / pool.Size); if(how != SwimDoes.Climb) Does(how);
        (wish, wishHow, wishOut, wishEdge, wishTill) = (PoolKey(item), how, false, edge, RpClock + 7); wishTo = pool.Out(new(to, 0)); mine = SwimWay.Swim;
    }
    internal void GetOut() {
        if(SelfActor() is not { } me || pools.At(me.Position) is not { } pool) return; var own = pool.In(me.Position); var side = pool.Shape.Side(new(own.X, own.Y));
        (wish, wishOut, wishTill, mine) = (PoolKey(pool.Item), true, RpClock + 7, SwimWay.Swim); wishTo = pool.Out(new(side.At - side.In * (.75f / pool.Size), 0));
    }
    /// <summary>Water thrown at whoever's in front of you.</summary>
    internal void Splash() => Does(SwimDoes.Splash);
    private void Does(SwimDoes what) => (did, last, lastAt) = (did % 900 + 1, what, RpClock);

    /// <summary>On your way in, or out.</summary>
    internal bool Leaves => wish.Length > 0;
    /// <summary>Where you're to walk.</summary>
    internal Vector3? Walks() => wish.Length > 0 ? wishTo : null;
    /// <summary>How high the water is they're in (the world's). Null: they aren't.</summary>
    internal float? Water(nint who) => All.Count > 0 && All.TryGetValue(who, out var s) && s.In && s.Way != SwimWay.Edge && pools.Of(s.Pool) is { } pool ? pool.Water : null;

    private bool Can(nint who) => ObjectAlive(who) && !its.Scene.InCarryPose(who) && !Mounted(who) && !Games.Around.Seats.Sitting.ContainsKey(who) && !SeatedByGame(who);

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        if(SelfActor() is not { } me) { Off(); return; }
        var now = RpClock;
        if(wish.Length > 0 && (now > wishTill || Flat(wishTo - me.Position) < .30f)) { if(wishEdge && !wishOut && now <= wishTill) mine = SwimWay.Edge; (wish, wishEdge) = (string.Empty, false); }
        foreach(var s in All.Values) s.Seen = false;
        if(config.Enabled && pools.Any) { One(me.Address, new(mine, did, last, Side.Arms, Side.Legs)); foreach(var pair in pairs.All) if(pair.Owner is not 0 and var owner) One(owner, pair.Games.Around.Swim ?? default); }
        List<nint>? gone = null;
        foreach(var (who, s) in All) {
            if(s.Seen && s.Bodiless) continue;
            if(!s.Seen) { s.In = false; if(!ObjectAlive(who) || !pools.Any) s.W = 0; }
            var hops = s.Hops(now) < 1; s.W = Math.Clamp(s.W + (hops ? 2 : s.In ? 1 : -1) * dt / .30f, 0, 1); s.Since += dt;
            if(!s.In) Dries(who, s, dt); Wades(who, s); Side.Step(who, s is { Seen: true, In: true, Way: SwimWay.Edge } && !hops && !PassedOut.Is(who), s.Arms, s.Legs);
            if(s.W <= 0 && !s.In && s.Wet <= 0) (gone ??= []).Add(who);
        }
        if(gone != null) foreach(var who in gone) { Side.Step(who, false, false, false); steps.Out(who); All.Remove(who); } Side.Done();
        if(You == null && mine != SwimWay.Swim && wish.Length == 0) mine = SwimWay.Swim;
        its.Walker.Wades(You is { } mineNow && mineNow.Hops(now) >= 1);

        void One(nint who, SwimSaid said) {
            if(!Can(who)) return;
            // (redrawn right now, no body to them: still in it, doing what they did)
            if(!Root(who, out var at, out _, out var scale)) { if(All.TryGetValue(who, out var same)) (same.Seen, same.Bodiless) = (true, true); return; } var size = MathF.Max(scale.Y, .05f);
            All.TryGetValue(who, out var s); var pool = pools.At(at, s is { In: true } ? .10f : -.06f);
            // (they're over the side a moment before the game walks them through it, by how fast they go; once off the ground it's settled for a bit)
            var known = dry.TryGetValue(who, out var walked) && now - walked.Now < .5; var goes = s != null ? (at - s.Was) with { Y = 0 } / MathF.Max(dt, 1e-3f) : known ? (at - walked.At) with { Y = 0 } / MathF.Max((float)(now - walked.Now), 1e-3f) : Vector3.Zero; if(!(goes.Length() < 25)) goes = Vector3.Zero;
            if(s != null && now - s.HopAt < .45) pool = s.In ? pools.Of(s.Pool) : null; else if(s is { In: true }) { if(goes.Length() > .5f && pools.At(at + goes * .20f, .10f) == null) pool = null; } else if(goes.Length() > .5f) pool ??= pools.At(at + goes * .16f, -.06f);
            if(pool == null) dry[who] = (now, at); if(s == null) { if(pool == null) return; All[who] = s = new() { Was = at, Count = said.Count, From = at }; }
            var went = Goes(s, at, dt); (s.Seen, s.Bodiless) = (true, false); s.Way = said.Way; (s.Arms, s.Legs) = (said.Arms, said.Legs);
            if(s.Count < 0) s.Count = said.Count; var does = said.Count != s.Count; s.Count = said.Count;
            if(does && said.Does == SwimDoes.Splash && s.In) Throws(who, s, at, size);
            if((pool != null) != s.In || pool is { } other && other.Item.P.Id != s.Pool && s.In) {
                // over the side: from where they were just now, a little further out than it, so they don't come through it
                var into = pool != null; if(into) s.Pool = pool!.Value.Item.P.Id; s.In = into;
                // (somebody it's put up around, or who's first seen in it, is just in it)
                if(pools.Of(s.Pool) is { } side && (!into || known)) {
                    var own = side.In(at); var edge = side.Shape.Side(new(own.X, own.Y)); var out_ = side.Out(new(edge.At + edge.In * ((into ? -.62f : .55f) / side.Size), 0));
                    var how = into && now - lastDid(who) < 6 ? said.Does : SwimDoes.Climb; if(how == SwimDoes.Splash) how = SwimDoes.Climb; (s.HopAt, s.Hop, s.From, s.Hit) = (now, how, out_ with { Y = at.Y }, false);
                }
            }
            if(pool is not { } p) return; var water = p.Water;
            s.Tall = WholeBody.RestOf(who) is { } rest && WholeBody.StanceOf(who, rest) is { Good: true } b && at.Y + (b.HipsHigh + b.Shoulders * .96f) * size > water; s.Wet = 14;
            var hop = s.Hops(now); if(!s.Hit && hop >= s.Hop switch { SwimDoes.Bomb => .90f, SwimDoes.Dive => .74f, _ => .80f }) { s.Hit = s.Settles = true; Lands(who, s, p, at, went, size); }
            if(s.Settles && s.Shown is SwimPose.Swim or SwimPose.Tread) { s.Settles = false; if(s.Shown == SwimPose.Tread) Loops.Once(who, SwimLoops.GetsIn); }
            if(s.Throws && now - s.ThrewAt > .85) { s.Throws = false; Splashes(who, s, at, size); }
            // (a stroke's as long as they are; a kick now and then breaks the top of it)
            if(s.Shown == SwimPose.Swim) { var had = s.Phase; s.Phase += dt * Math.Clamp(s.Speed / (2.1f * size), .42f, 1.05f); if(MathF.Floor(had + .15f) != MathF.Floor(s.Phase + .15f)) Strokes(who, s, p, at, went, size); }
        }
        double lastDid(nint who) => who == me.Address ? lastAt : did_.TryGetValue(who, out var heard) ? heard : -99;
    }
    // (when each pair's count last went up: a jump's told a little before they're over the side)
    private readonly Dictionary<nint, double> did_ = ByAddress.Map<double>(); private readonly Dictionary<nint, (double Now, Vector3 At)> dry = ByAddress.Map<(double, Vector3)>(); private readonly Dictionary<nint, int> counts = ByAddress.Map<int>();
    /// <summary>(Every frame, before the rest) who's said something new.</summary>
    internal void Hears() { foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Games.Around.Swim is { } said) { if(counts.TryGetValue(pair.Owner, out var had) && had != said.Count) did_[pair.Owner] = RpClock; counts[pair.Owner] = said.Count; } else if(pair.Owner != 0) counts.TryAdd(pair.Owner, 0); }

    // (how fast they're going, metres a second along the ground)
    private static Vector3 Goes(Swimmer s, Vector3 at, float dt) { var by = dt > 1e-4f ? (at - s.Was) with { Y = 0 } / dt : Vector3.Zero; s.Was = at; if(!(by.Length() < 25)) return Vector3.Zero; s.Speed += (by.Length() - s.Speed) * (1 - MathF.Exp(-dt * 7)); s.Going += (by - s.Going) * (1 - MathF.Exp(-dt * 7)); return by; }
    private void Lands(nint who, Swimmer s, Pools.Pool pool, Vector3 at, Vector3 went, float size) {
        var hard = s.Hop switch { SwimDoes.Bomb => 1f, SwimDoes.Dive => .55f, _ => .28f } * MathF.Min(1.2f, size); var on = at with { Y = pool.Water }; fx.Splash(on, went * .4f, hard, size); pools.Stir(s.Pool, .25f + .75f * hard);
        PlaySound(s.Hop == SwimDoes.Climb ? "rp_tub_in" : "rp_splash", on, .26f + .24f * hard, 11 + 7 * hard, who); if(hard > .5f) Games.Around.View.Drops(on, hard);
    }
    private void Strokes(nint who, Swimmer s, Pools.Pool pool, Vector3 at, Vector3 went, float size) { if(!fx.Theirs.Works) fx.Stirs(at with { Y = pool.Water } - went * (.35f * size), went * .2f, .5f); else fx.Rings(at with { Y = pool.Water }, MathF.Atan2(went.X, went.Z), size); pools.Stir(s.Pool, .05f); PlaySound("rp_swim", at, .16f, 11, who); }
    // (the game's Splash, stood or swimming: it has its own water, a second in. Without it: thrown at once, as we have it)
    private void Throws(nint who, Swimmer s, Vector3 at, float size) {
        s.ThrewAt = RpClock; if(Loops.Once(who, s.Shown == SwimPose.None ? SwimLoops.Splash : SwimLoops.SplashSwimming)) s.Throws = true; else Splashes(who, s, at, size);
    }
    private void Splashes(nint who, Swimmer s, Vector3 at, float size) {
        if(!Root(who, out _, out var turn, out _) || pools.Of(s.Pool) is not { } pool) return; var ahead = Vector3.Transform(Vector3.UnitZ, turn); var from = at with { Y = pool.Water + .05f } + ahead * (.45f * size);
        if(RpClock - s.ThrewAt < .1) fx.Thrown(from, ahead, size); pools.Stir(s.Pool, .12f); PlaySound("rp_splash", from, .22f, 14, who); Games.Around.View.Drops(from + ahead * 1.3f, .35f);
        foreach(var (other, o) in All) if(other != who && Root(other, out var there, out _, out _) && Vector3.Distance(there with { Y = 0 }, (from + ahead) with { Y = 0 }) < 1.3f) o.Wet = 14;
    }
    /// <summary>Out of it: they drip for a while, less and less. A towel's quicker.</summary>
    private void Dries(nint who, Swimmer s, float dt) {
        if(s.Wet <= 0) return; s.Wet -= dt * (props.Held(who, 0) is { P.Rig.Kind: "towel" } || props.Held(who, 1) is { P.Rig.Kind: "towel" } ? 7 : 1); if(s.Hops(RpClock) < 1 || !ObjectAlive(who) || !Root(who, out var at, out _, out var scale)) return;
        if(rpAir.NextSingle() < dt * (2 + 16 * MathF.Pow(s.Wet / 14, 2))) { var (sin, cos) = MathF.SinCos(Air(0, MathF.Tau)); fx.Drips(at + new Vector3(sin * .15f, Air(.35f, 1.35f), cos * .15f) * scale.Y, scale.Y); }
    }
    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    // ---- pairs
    internal string Say() => You != null || RpClock - lastAt < 6 ? string.Create(CultureInfo.InvariantCulture, $",\"swim\":[{(int)mine},{did},{(int)last}{(mine != SwimWay.Edge ? "" : Side.Legs ? Side.Arms ? ",1,1" : ",0,1" : Side.Arms ? ",1" : "")}]") : string.Empty;
    internal static SwimSaid? Hear(JsonElement d) {
        return d.Says("swim", out var one) && one.ValueKind == JsonValueKind.Array && one.GetArrayLength() >= 3 && one[0].NumInt32(out var way) && way is >= 0 and <= (int)SwimWay.Edge && one[1].NumInt32(out var count) && count is >= 0 and < 1000 && one[2].NumInt32(out var does) && does is >= 0 and <= (int)SwimDoes.Splash
            ? new((SwimWay)way, count, (SwimDoes)does, Is(3), Is(4)) : null;
        bool Is(int i) => one.GetArrayLength() > i && one[i].NumInt32(out var v) && v == 1;
    }
    /// <summary>(The UI, and the bone update once the game's moved them) under water it's water they step in.</summary>
    internal void Wades(nint who, Swimmer s) { if(s.In && Water(who) is { } water) steps.In(who, water); else steps.Out(who); }
    internal void Off() { Side.Off(); steps.Off(); if(All.Count > 0) its.Walker.Wades(false); All.Clear(); wish = string.Empty; mine = SwimWay.Swim; }
}
