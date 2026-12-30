using System;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Keys;

namespace GrabbySlappy;

// Off to begin with. Only after whoever led you a moment ago, only through what your own game has there, and only for nothing. Any step of yours, Escape,
// letting go of everything, a fight, a duty: over. What the menus are answered: TripMenus.cs.
/// <summary>Whoever leads you has gone through a door: you walk to it, go through it too, and up to them.</summary>
internal sealed class TripFollow(Settings config, Pairs pairs, PairRoster roster, Walker walker, Following following, TripDoors doors, TripMenus menus, TripTies ties, TripAgain again, OnceAlong once) {
    /// <summary>Who led you last, and how you were joined.</summary>
    private sealed record Led(string Uid, string Ident, TripTies.Tied Tied, bool Direct, double At);
    private sealed class Way(Led by, Trip trip, double now) {
        public readonly Led By = by;
        public Trip Trip = trip;
        public readonly DateTime Since = DateTime.UtcNow;
        public Vector3 Goal = trip.At;
        public Vector3? Then;                                  // (a line on the ground: its middle, once at where they crossed it)
        public double From = now, Reached = -1, Asked = -1, Loads = -1, Did = -1;   // (when: set out, at the door, the menu came up, the loading began, something was last done)
        public bool Clicked, Loaded, Walks;
    }

    private const double LedLately = 35, Looks = .25, WalkMost = 15, ClickMost = 5, MenuMost = 14, LoadMost = 25, ClickEvery = .7, MenuEvery = .25;   // (s)
    private const float StartWithin = 16, StartWider = 22, At = 3.2f, Step1 = 3.5f, Hop = 65;

    private Led? led;
    private double ledAt;
    private Way? way;

    internal bool Going => way != null;

    /// <summary>Where you walk to by yourself just now. Null: nowhere.</summary>
    internal Vector3? Goal() => !config.FollowThroughDoors || Unsafe() || BetweenAreas ? null : way is { } w ? w.Walks ? w.Goal : null : again.Goal(walker.MovedAt);

    internal void Stop() => End("let go");
    internal void Forget() { End("over"); led = null; again.Clear(); }

    private static bool Unsafe() => NoFollowHere || PassedOut.Me || Client.IsGPosing || SelfRiding() || InCutscene || Conditions[ConditionFlag.InCombat] || Conditions[ConditionFlag.Crafting] ||
        Conditions[ConditionFlag.PreparingToCraft] || Conditions[ConditionFlag.ExecutingCraftingAction] || Conditions[ConditionFlag.Gathering] || Conditions[ConditionFlag.ExecutingGatheringAction];

    // ---- told
    /// <summary>(From a pair, who may be gone from here already.)</summary>
    internal void Hears(string uid, string text) {
        if(!TripWords.Is(text) || !config.Enabled || !config.FollowThroughDoors || !config.WalkWithPair || !walker.IsOn) return;
        var now = clock.Elapsed.TotalSeconds;
        if(TripWords.Hear(text) is not { } trip || led is not { } by || by.Uid != uid || now - by.At > LedLately || Objects.LocalPlayer is not { } self) return;
        var here = TripDoors.Here();
        // (a menu of yours open, or you've just gone somewhere yourself: your own business)
        if(Unsafe() || BetweenAreas || TripMenus.AnyOpen() || (DateTime.UtcNow - walker.MovedAt).TotalSeconds < 1) { Said("you were busy"); return; }
        if(here.Zone != trip.From.Zone || here.Room != trip.From.Room || trip.From.Ward >= 0 && here.Ward != trip.From.Ward || doors.There(here, trip, self.Position, false)) { Said("not where they went from"); return; }
        if(Vector3.Distance(self.Position, trip.At) > (trip.Door is TripDoor.CityShard or TripDoor.ZoneLine ? StartWider : StartWithin) || !doors.Knows(trip)) { Said("no such door near you"); return; }
        var next = new Way(by, trip, now);
        // (over a line, not only up to it)
        var there = Horizontal(trip.At - self.Position);
        if(trip.Door == TripDoor.WardGate) next.Goal += SafeNormal(there, Vector3.Zero) * 1.2f;
        else if(trip.Door == TripDoor.ZoneLine && TripDoors.LineOf(trip) is { } middle) (next.Then, next.Goal) = (middle, trip.At + SafeNormal(Horizontal(middle - trip.At), SafeNormal(there, Vector3.Zero)) * 1.5f);
        // (in that ward already, its other half is where they are: by a shard of it)
        if(trip.To.Kind == TripEnd.Ward && TripRules.Same(here, trip.To) && !HopOver(next, here, self.Position)) { Said("no shard near you"); return; }
        way = next;
        menus.Begin();
        once.After(uid, by.Tied.Tie, trip.To.Zone);
        again.Wait(uid, by.Ident, by.Tied, trip.To, true);
        Log.Information($"[trip] after them: door {(int)way.Trip.Door} to {(int)trip.To.Kind}");
    }

    private static void Said(string why) => Log.Information($"[trip] not after them: {new OurText(why)}");

    /// <summary>The ward's list lets everybody out in the one half: over to the other by the nearest shard.</summary>
    private bool HopOver(Way w, in TripPlace here, Vector3 me) {
        if(w.Trip.Shard == 0 || doors.WardShardNear(me, Hop).Obj is not { } shard) return false;
        w.Trip = w.Trip with { Door = TripDoor.WardShard, DoorId = shard.BaseId, At = shard.Position, From = here, To = here with { Kind = TripEnd.WardShard } };
        (w.Goal, w.Then, w.Clicked, w.Loaded, w.From) = (shard.Position, null, false, false, clock.Elapsed.TotalSeconds);
        w.Reached = w.Asked = w.Loads = w.Did = -1;
        menus.Begin();
        return true;
    }

    // ---- every frame
    internal void Step() {
        var now = clock.Elapsed.TotalSeconds;
        Remember(now);
        if(way is not { } w) return;
        w.Walks = false;
        if(!config.Enabled || !config.FollowThroughDoors || !config.WalkWithPair || !walker.IsOn) { End("turned off"); return; }
        if(Unsafe()) { End("something else came up"); return; }
        if(walker.MovedAt > w.Since.AddSeconds(.15)) { End("you moved yourself"); return; }
        if(GameInFront() && (GetAsyncKeyState((int)VirtualKey.ESCAPE) & 0x8000) != 0) { End("Escape"); return; }
        if(Refused(w.By)) { End("not your pair any more"); return; }
        if(BetweenAreas) { Load(w, now); return; }
        if(Objects.LocalPlayer is not { } self) return;
        var here = TripDoors.Here();
        if(doors.There(here, w.Trip, self.Position, w.Loaded)) { There(); return; }
        if(w.Loaded) { Elsewhere(w, here, self.Position, now); return; }
        if(here.Zone != w.Trip.From.Zone) { End("somewhere else"); return; }
        if(Asked(w, now)) return;
        Walk(w, self.Position, now);
    }

    /// <summary>A pair you've added, and have taken off or paused since. (An auto pair's gone by itself as soon as they're elsewhere: that says nothing.)</summary>
    private bool Refused(Led by) => !config.SyncEnabled || by.Direct && !config.SyncPairs.Exists(p => p.Uid == by.Uid && !p.Paused);

    private void Remember(double now) {
        if(!config.FollowThroughDoors || now - ledAt is >= 0 and < Looks) return;
        ledAt = now;
        if(following.Owner is var who and not 0 && Objects.LocalPlayer is { } self && pairs.For(who) is { Ident.Length: > 0 } pair && ties.With(pair, self.Address) is { } tied) {
            led = new(pair.Uid, pair.Ident, tied, roster.AccessOf(pair.Uid) == PairAccess.Direct, now);
            once.Led(pair.Uid, tied.Tie);
        }
    }

    private void Load(Way w, double now) {
        // (a line's crossed without a click. Anything else: you went somewhere by yourself)
        if(!w.Clicked && w.Trip.Door != TripDoor.ZoneLine) { End("somewhere else"); return; }
        w.Clicked = w.Loaded = true;
        if(w.Loads < 0) w.Loads = now;
        else if(now - w.Loads > LoadMost) End("it took too long");
    }

    private void Elsewhere(Way w, in TripPlace here, Vector3 me, double now) {
        if(w.Trip.To.Kind == TripEnd.Ward && TripRules.Same(here, w.Trip.To) && (HopOver(w, here, me) || now - w.Loads < LoadMost)) return;
        // (which room it is comes a moment after you do)
        if(here.Zone == w.Trip.To.Zone && now - w.Loads < LoadMost && here.Kind == TripEnd.Unknown) return;
        End("not where they are");
    }

    private bool Asked(Way w, double now) {
        // (the line that asks which ward does so by itself. Any other menu that's open before you've clicked is none of this)
        var ours = w.Clicked || w.Trip.Door == TripDoor.WardGate;
        var open = ours && (TripMenus.AnyOpen() || w.Clicked && TripMenus.TalkOpen());
        if(!open) {
            if(w.Asked < 0) return false;
            if(now - w.Asked > MenuMost) End("the menu went nowhere");
            return true;   // (between one menu and the next)
        }
        w.Clicked = true;
        if(w.Asked < 0) w.Asked = now;
        if(now - w.Asked > MenuMost) { End("the menu took too long"); return true; }
        if(now - w.Did < MenuEvery) return true;
        switch(menus.Step(w.Trip)) {
            case TripMenus.Went.Answered: w.Did = now; break;
            case TripMenus.Went.There: There(); break;
            case TripMenus.Went.Not: End("not in the menu", menus.Why); break;
        }
        return true;
    }

    private void Walk(Way w, Vector3 me, double now) {
        if(now - w.From > WalkMost + (w.Reached >= 0 ? ClickMost : 0)) { End("it took too long to get there"); return; }
        if(TripRules.WalkedThrough(w.Trip.Door)) {
            if(w.Then is { } middle && FlatDistance(me, w.Goal) < 1) (w.Goal, w.Then) = (middle, null);
            w.Walks = true;
            return;
        }
        var door = doors.ObjectOf(w.Trip);
        var near = MathF.Max(At, (door?.HitboxRadius ?? 0) + 2.5f);
        if(FlatDistance(me, w.Trip.At) > near || MathF.Abs(me.Y - w.Trip.At.Y) > Step1) { w.Walks = true; return; }
        if(w.Reached < 0) w.Reached = now;
        if(now - w.Reached > ClickMost) { End("the door didn't open"); return; }
        if(door == null || now - w.Did < ClickEvery) return;
        w.Did = now;
        w.Clicked = TripDoors.Click(door);
    }

    private void There() {
        Log.Information($"[trip] there");
        if(way is { } w) again.Wait(w.By.Uid, w.By.Ident, w.By.Tied, w.Trip.To, true);
        way = null;
    }

    private void End(string why, string said = "") {
        if(way is not { } w) return;
        way = null;
        if(w.Clicked && !w.Loaded) TripMenus.Shut();
        again.Over(w.By.Uid);
        Said(why);
        if(said.Length > 0) Say($"[Slappy & Grabby] Couldn't follow: {said}");
    }
}
