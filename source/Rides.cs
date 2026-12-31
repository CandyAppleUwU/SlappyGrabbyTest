using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;
using CharacterStruct = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace GrabbySlappy;

// A bicycle, a skateboard, a scooter. One stands somewhere like anything that's put up; whoever gets on it takes it along: it's under them for as long as they're on it, and stands where
// they get off. They go as fast as they'd go on foot, the game knows nothing of it. A pair is only told who's on which: where they are and how they move everybody sees anyway, and the rest
// follows from that (RideMotion).
/// <summary>Who rides what: getting on, getting off, what pairs are told of it.</summary>
internal sealed class Rides(GameParts parts, GameHub games) : Game(parts, games) {
    /// <summary>Somebody on a ride, or getting on or off it.</summary>
    internal sealed class Rider(string key, PropRig rig, uint seed) {
        internal string Key { get; } = key;
        internal RideShape Shape { get; } = RideShape.Of(rig);
        internal PropRig Rig { get; } = rig;
        internal RideMotion? Motion { get; set; }
        internal RidePose? Pose { get; set; }
        internal object? PosedFor { get; set; }                          // (whose skeleton that's for)
        internal uint Seed { get; } = seed;
        internal long Item { get; set; }
        internal bool Wants { get; set; } = true; internal bool Known { get; set; }
        internal float W { get; set; } internal float Rolls { get; set; } internal float Hums { get; set; }                      // (how far on it they are; how loud it rolls, its freewheel ticks)
        internal SlappyProps.Pose From { get; set; } internal SlappyProps.Pose At { get; set; }                 // (where it stood as they got on; where it is)
        internal int Said { get; set; } internal int Frame { get; set; }                           // (jumps, as it's told)
        internal ushort Anim { get; set; }
        internal double OffAt { get; set; }
        internal Vector3? Looks { get; set; }                             // (whom they've picked: where that one's head is)
        internal SeatMotion Head { get; } = new();
    }
    internal Dictionary<nint, Rider> Riders { get; } = ByAddress.Map<Rider>();
    internal RideBodies Bodies { get; } = new(parts, games);
    private RideSounds Heard { get; } = new(parts, games);

    /// <summary>What you're on, by what it's called everywhere. Empty: nothing.</summary>
    internal string Mine { get; private set; } = string.Empty;
    internal bool Any => Mine.Length + wish.Length + Riders.Count > 0;
    private string wish = string.Empty; private double wishTill;

    /// <summary>What you'd ride: a click on one. Not there yet: over to it first.</summary>
    internal void Click(RpItem item) {
        var key = PoolKey(item);
        if(Mine == key) { GetOff(); return; }
        if(Mine.Length > 0) { rpSaid = "Get off first."; return; }
        if(RiddenBy(item) != 0) { rpSaid = "Somebody's on it."; return; }
        if(WhyNot() is { Length: > 0 } why) { rpSaid = why; return; }
        (wish, wishTill) = (key, RpClock + 8);
    }
    private string WhyNot() {
        if(SelfActor() is not { } me) return "Not now.";
        if(PassedOut.Me) return "You're out cold.";
        if(!CanRide(me.Address)) return "You can't get on now.";
        return Games.Around.Seats.Mine.Length > 0 || Games.Cards.cardMine.Length > 0 || Games.Boards.boardMine.Length > 0 ? "Get up first." : string.Empty;
    }
    /// <summary>On their own two feet, nothing else going on with all of them.</summary>
    private bool CanRide(nint who) => ObjectAlive(who) && !PassedOut.Is(who) && !its.Scene.InCarryPose(who) && !Mounted(who) && !its.Leashes.LeashedBy(who) && !Seated(who) && !its.Fight.Down && !BodyState.Swims(who);

    /// <summary>Off it: it stands where you are.</summary>
    internal void GetOff() {
        // (looking the way it went: the game has them turned as they last walked)
        if(Mine.Length > 0 && SelfActor() is { } me && Riders.TryGetValue(me.Address, out var r) && r.Motion is { } went) HeldLoop.Faces(me.Address, went.Heading);
        Mine = wish = string.Empty; Save();
    }
    /// <summary>Whoever's on that. 0: nobody.</summary>
    internal nint RiddenBy(RpItem item) { var key = PoolKey(item); foreach(var (who, r) in Riders) if(r.Key == key && (r.Wants || r.W > 0)) return who; return 0; }
    internal bool Rides_(nint who) => Riders.TryGetValue(who, out var r) && r.W > .02f;

    /// <summary>Where you're to walk: up to the one you want to get on.</summary>
    internal Vector3? Walks() {
        if(wish.Length == 0 || SelfActor() is not { } me || Find(wish) is not { } item) return null;
        return Flat(item.P.Grip.At - me.Position) > 1.1f ? item.P.Grip.At : null;
    }
    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    private RpItem? Find(string key) { foreach(var item in props.All) if(!item.Going && item.P.Rig.Kind == "ride" && PoolKey(item) == key) return item; return null; }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        if(SelfActor() is not { } me) { Riders.Clear(); Mine = wish = string.Empty; return; }
        var now = RpClock;
        if(wish.Length > 0) {
            if(now > wishTill || Find(wish) is not { } want) wish = string.Empty;
            else if(Flat(want.P.Grip.At - me.Position) <= 1.2f && CanRide(me.Address)) { if(RpAdoptIfFree(want)) Mine = PoolKey(want); wish = string.Empty; }
        }
        if(Mine.Length > 0 && (!config.Enabled || Find(Mine) == null || !CanRide(me.Address))) Mine = string.Empty;
        foreach(var r in Riders.Values) r.Known = false;
        if(Mine.Length > 0) On(me.Address, Mine, -1);
        foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Games.Around.Ride is { } said) On(pair.Owner, said.Key, said.Jumps);
        List<nint>? gone = null;
        foreach(var (who, r) in Riders) {
            r.Wants = r.Known && CanRide(who);
            var there = Find(r.Key);
            if(!ObjectAlive(who) || there == null) { Still(who, r); (gone ??= new()).Add(who); continue; }
            r.Item = there.P.Id;
            r.W = Math.Clamp(r.W + (r.Wants ? 1 : -1.35f) * dt / .55f, 0, 1);
            Moves(who, r); r.Looks = Seats.Picked(who, me.Address);
            Heard.Step(who, r, dt);
            // (yours, further off than what a pair keeps of what you've put down: it's here now)
            if(there.From.Length == 0 && r.W >= 1 && Flat(there.P.PutAt - r.At.At) > 11) Stand(there, r, who, false);
            if(r.W <= 0 && !r.Wants) { Still(who, r); if(there.From.Length == 0) Stand(there, r, who, true); (gone ??= new()).Add(who); }
        }
        if(gone != null) foreach(var who in gone) Riders.Remove(who);

        void On(nint who, string key, int jumps) {
            if(!ObjectAlive(who) || Find(key) is not { } item) return;
            if(Riders.TryGetValue(who, out var r) && r.Key != key) { Riders.Remove(who); Still(who, r); r = null; }
            if(r == null) { foreach(var (other, one) in Riders) if(other != who && one.Key == key && one.Known) return; Riders[who] = r = new(key, item.P.Rig, (uint)key.GetHashCode() | 1) { Item = item.P.Id, From = item.P.Grip, At = item.P.Grip }; Heard.Gets(who, r); }
            r.Known = true; r.Frame = renderFrame; if(jumps >= 0) r.Said = jumps;
        }
    }
    private bool RpAdoptIfFree(RpItem item) => RiddenBy(item) == 0;
    /// <summary>It stands there from now on: beside them once they're off.</summary>
    private void Stand(RpItem item, Rider r, nint who, bool off) {
        if(props.Scene is not { } scene || !Root(who, out var at, out var turn, out _)) return;
        // (the way it went. What's put down has its front at -y, a ride at x: a quarter round)
        var ahead = Vector3.Transform(Vector3.UnitZ, turn); var yaw = (r.Motion?.Heading ?? MathF.Atan2(ahead.X, ahead.Z)) - MathF.PI / 2;
        var spot = off ? r.At.At : at;
        if(off) spot.Y = Walker.GroundAt(spot with { Y = at.Y }, at.Y) ?? at.Y;
        scene.Put(item.P.Id, spot, yaw);
    }
    // ---- their own running about would show in what isn't posed, and be heard: they stand as far as the game knows, moved along
    private static void Moves(nint who, Rider r) => r.Anim = HeldLoop.Stands(who, r.Anim, r.Wants && r.W > .5f);
    private static void Still(nint who, Rider r) => r.Anim = HeldLoop.Still(who, r.Anim);

    // ---- pairs
    /// <summary>What you're on, how many jumps that's been.</summary>
    internal string Say() => Mine.Length > 0 && Mine[0] != '#' && SelfActor() is { } me && Riders.TryGetValue(me.Address, out var r) ? $",\"ride\":[\"{Mine}\",{(r.Motion?.Jumps ?? 0) % 1000}]" : string.Empty;
    internal static (string Key, int Jumps)? Hear(System.Text.Json.JsonElement d) =>
        d.TryGetProperty("ride", out var one) && one.ValueKind == System.Text.Json.JsonValueKind.Array && one.GetArrayLength() >= 2 && one[0].ValueKind == System.Text.Json.JsonValueKind.String && one[0].GetString() is { Length: > 0 and < 24 } key && one[1].NumInt32(out var jumps) ? (key, Math.Clamp(jumps, 0, 999)) : null;

    /// <summary>(Turned off, the plugin's going) everybody on their feet.</summary>
    internal void Off() { foreach(var (who, r) in Riders) Still(who, r); Riders.Clear(); Mine = wish = string.Empty; }
}
