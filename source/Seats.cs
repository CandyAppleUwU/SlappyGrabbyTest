using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.Types;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What there is to sit on, a garden chair, a hot tub: who sits where on it, getting up, what pairs are told.</summary>
internal sealed class Seats(GameParts parts, GameHub games) : Game(parts, games) {
    internal sealed class Sitter(string key, int seat) {
        internal string Key { get; } = key;
        internal int Seat { get; set; } = seat;
        internal long Item { get; set; }
        internal bool Bodiless { get; set; }                              // (being drawn anew)
        internal bool Wants { get; set; } internal bool Known { get; set; } internal bool Shown { get; set; }
        internal float W { get; set; }
        internal ushort Anim { get; set; }
        internal bool Laid { get; set; } = true;                          // (their arms along its arms, its rim; else as the game has them)
        internal SeatWay Way { get; set; } internal SeatNudge By { get; set; }
        internal bool Ground { get; set; } internal float Grounds { get; set; }   // (they sit as on the ground, up on it: how far over to that they are)
        internal float Slumped { get; set; }                              // (out cold: how far bent over they are)
        /// <summary>Nothing of them's held: they've asked for that, or they're in an emote they're up on their feet for.</summary>
        internal bool Loose => Free || Stands;
        internal bool Stands => Run is { Does.As: EmoteAs.Stands } || Free && Run is { Does.As: EmoteAs.HipsUp };
        internal bool Lies { get; set; }                                  // (on a lounger, a float)
        internal EmoteSeat On => Lies ? EmoteSeat.Lying : Ground ? EmoteSeat.Ground : EmoteSeat.Chair;
        internal EmoteOver? Over { get; set; }                            // (one the game has for somebody who's sat: over the way they sit)
        internal bool Free { get; set; }                                  // (an emote has their legs too: up on their feet for it)
        internal Vector3? Looks { get; set; }                             // (whom they've picked: where that one's head is, the world's)
        internal bool Emotes { get; set; }                                // (the game has them do something else than sit)
        internal ref byte Going => ref going; private byte going;                                              // (the going-on emote the game had them in)
        internal EmoteRun? Run { get; set; } internal double EmoteEnd { get; set; } = -9;   // (the one that goes on, when the last one was over)
        internal SeatMotion Moves { get; } = new();
        /// <summary>Where they are on it now, on the way to where they go; how much of their arms lies on it.</summary>
        internal float? Made { get; set; }                                // (a ring: how big it was as they got in)
        internal SeatSlide Slide { get; } = new(); internal SeatPlace? Place => Slide.At; internal float ArmsOn { get; set; }
        internal (float On, SitHand Last, SeatArm Rim)[] Rests { get; } = new (float, SitHand, SeatArm)[2];   // (each arm: how far it's on what it lies on, where that was)
    }
    internal Dictionary<nint, Sitter> Sitting { get; } = ByAddress.Map<Sitter>();
    internal SeatBodies Bodies { get; } = new(parts, games);
    internal SeatEmotes Emotes { get; } = new(static () => RpClock);
    internal SeatGaze Gaze { get; } = new(static () => RpClock);

    /// <summary>What you sit on, by what it's called everywhere. Empty: nothing.</summary>
    internal string Mine { get; private set; } = string.Empty;
    internal bool Any => Mine.Length + wish.Length + Sitting.Count > 0;
    /// <summary>Sat down, and not on your way to another seat.</summary>
    internal bool Settled => Mine.Length > 0 && wish.Length == 0;
    private int mySeat; private bool myArms = true, myLegs; private SeatWay myWay, wishWay; private SeatNudge myNudge; private Vector3? shoes;
    private string wish = string.Empty; private int wishSeat; private double wishTill, satAt; private Vector3 satFrom;

    internal RpItem? Find(string key) { foreach(var item in props.All) if(!item.Going && Places(item.P).Length > 0 && PoolKey(item) == key) return item; return null; }
    /// <summary>What you sit on. Null: nothing.</summary>
    internal RpItem? Yours => Mine.Length > 0 ? Find(Mine) : null;
    /// <summary>Where there is to sit on it: a dining table has as many places as it's laid for.</summary>
    internal static float[][] Places(Prop p) => p.Rig.Garden is { Top.Length: 4 } ? DinnerLaid.Of(p).Places : p.Rig.Sits;
    internal static Vector3 SpotOf(Prop p, int seat) { var all = Places(p); var s = all[Math.Clamp(seat, 0, all.Length - 1)]; return p.Grip.At + Vector3.Transform(new Vector3(s[0], s[1], s[2]) * p.Size, p.Grip.Turn); }
    /// <summary>Which way whoever sits there looks (the world's).</summary>
    internal static Vector3 FacesAt(Prop p, int seat) {
        var all = Places(p); var s = all[Math.Clamp(seat, 0, all.Length - 1)]; var a = p.Rig.Wet > 0 && p.Rig.Garden?.Carries is not { Length: > 0 } ? s[3] + MathF.PI : SeatSpots.Looks(p.Rig, s);
        return Vector3.Transform(p.Rig.Garden == null && all.Length == 1 ? -Vector3.UnitY : new Vector3(MathF.Cos(a), MathF.Sin(a), 0), p.Grip.Turn);
    }
    /// <summary>Where they stand before they sit down and once they're up: in front of it, not in it.</summary>
    private static Vector3 StandsAt(Prop p, int seat, Vector3 from) {
        if(p.Rig.Garden is not { Lounges: true }) return (SpotOf(p, seat) + FacesAt(p, seat) * (p.Rig.Wet > 0 ? .52f : .42f) * p.Size) with { Y = p.Grip.At.Y };
        return (p.Grip.At + Vector3.Transform(new Vector3(LoungeSpots.Stand(p.Rig, seat, In(p, from), p.Size).At, 0) * p.Size, p.Grip.Turn)) with { Y = p.Grip.At.Y };
    }
    /// <summary>...and which way they look there: from it, whichever side of it they're to sit down on.</summary>
    private static Vector3 LooksFrom(Prop p, int seat, Vector3 from) => p.Rig.Garden is { Lounges: true } ? Vector3.Transform(new Vector3(LoungeSpots.Stand(p.Rig, seat, In(p, from), p.Size).Looks, 0), p.Grip.Turn) : FacesAt(p, seat);
    private static Vector3 In(Prop p, Vector3 world) => Vector3.Transform(world - p.Grip.At, Quaternion.Inverse(p.Grip.Turn)) / p.Size;
    /// <summary>Who's sat there. 0: nobody.</summary>
    internal nint At(string key, int seat) { foreach(var (who, s) in Sitting) if(s.Key == key && s.Seat == seat && s.Way != SeatWay.Lap && (s.Wants || s.W > .3f)) return who; return 0; }
    /// <summary>How high the water is they're sat in (the world's). Null: they aren't in any.</summary>
    internal float? Water(nint who) => Sitting.Count > 0 && Sitting.TryGetValue(who, out var s) && s.W > .3f && props.Find(s.Item, out var item) && item.P.Rig.Wet > 0 ? item.P.Grip.At.Y + item.P.Rig.Wet * item.P.Size : null;
    internal int Free(RpItem item) { var n = 0; for(var i = 0; i < Places(item.P).Length; i++) if(At(PoolKey(item), i) == 0) n++; return n; }

    /// <summary>A click on one: over to the nearest free place on it, and down.</summary>
    /// <param name="lap">On the lap of whoever sits there instead. Under 0: on a place of your own.</param>
    internal void Click(RpItem item, int lap = -1) {
        var key = PoolKey(item); if(Mine == key) { if(lap >= 0) OnLap(lap); else GetUp(); return; }
        if(SelfActor() is not { } me) return;
        if(!CanSit(me.Address) || Games.Around.Rides.Mine.Length > 0) { rpSaid = Games.Around.Rides.Mine.Length > 0 ? "Get off first." : "You can't sit down now."; return; }
        if(lap >= 0) { (wish, wishSeat, wishWay, wishTill) = (key, lap, SeatWay.Lap, RpClock + Walk(item.P)); return; }
        if(SeatShare.Full(this, item)) { rpSaid = "There's no room left."; return; }
        var best = Nearest(item, me.Position); if(best < 0) best = Nearest(item, me.Position, true);   // (beside whoever's there)
        (wish, wishSeat, wishWay, wishTill) = (key, best, SeatWay.In, RpClock + Walk(item.P));
    }
    // (seconds there are to get there: round a room to its door takes longer)
    private static double Walk(Prop p) => p.Rig.Garden is { Room.Length: 4 } ? 13 : 8;
    /// <summary>The free place on it that's nearest to there. Under 0: there's none.</summary>
    private int Nearest(RpItem item, Vector3 to, bool any = false) { var key = PoolKey(item); var best = -1; var near = float.MaxValue; for(var i = 0; i < Places(item.P).Length; i++) if((any || At(key, i) == 0) && Flat(SpotOf(item.P, i) - to) is var d && d < near) (best, near) = (i, d); return best; }
    /// <summary>Over to a place nearer to there, if one's free. False: you're as near as it gets.</summary>
    internal bool Nearer(RpItem item, Vector3 to) { if(Mine != PoolKey(item) || Nearest(item, to) is var at && (at < 0 || Flat(SpotOf(item.P, at) - to) > Flat(SpotOf(item.P, mySeat) - to) - .15f)) return false; (mySeat, myWay, satAt) = (at, SeatWay.In, RpClock); return true; }
    /// <summary>Your place on it is that near to there.</summary>
    internal bool By(RpItem item, Vector3 to, float near) => Mine == PoolKey(item) && Flat(SpotOf(item.P, mySeat) - to) < near * item.P.Size;
    /// <summary>You're where there's room for more.</summary>
    internal bool Shared => Find(Mine) is { } on && Places(on.P).Length > 1;
    /// <summary>Up, looking the way you sat.</summary>
    internal void GetUp() { if(SelfActor() is { } me && Find(Mine) is { } on) HeldLoop.Faces(me.Address, Yaw(LooksFrom(on.P, mySeat, me.Position))); Mine = wish = string.Empty; }
    /// <summary>In a tub: the next place round, if that's free.</summary>
    internal void MoveOver() { if(Find(Mine) is not { } item) return; var n = Places(item.P).Length; for(var i = 1; i <= n; i++) if(At(Mine, (mySeat + i) % n) == 0) { mySeat = (mySeat + i) % n; if(myWay == SeatWay.Lap) myWay = SeatWay.In; satAt = RpClock; return; } }
    /// <summary>In a tub: on its rim with your legs in the water, or down in it.</summary>
    internal bool OnRim => myWay == SeatWay.Rim;
    internal void Rim() { if(myWay == SeatWay.Lap && At(Mine, mySeat) != 0) MoveOver(); if(myWay != SeatWay.Lap) myWay = OnRim ? SeatWay.In : SeatWay.Rim; }
    internal void OnLap(int seat) => (mySeat, myWay, satAt) = (seat, SeatWay.Lap, RpClock);
    /// <summary>Whose lap there is to sit on.</summary>
    internal SeatLaps Laps => laps ??= new(this); private SeatLaps? laps;
    /// <summary>Which place of it is yours.</summary>
    internal int Place => mySeat;
    /// <summary>How far you've moved yourself on it.</summary>
    internal SeatNudge Nudge { get => myNudge; set => myNudge = value.Fair(); }
    /// <summary>...and how far down that goes: in the water as deep as it is.</summary>
    internal float Lowest => Yours is { P.Rig.Wet: > 0 } ? SeatNudge.Low : SeatNudge.Dry;
    internal string NameOf(nint who) => RpFirstName(who);
    internal bool Arms { get => myArms; set => myArms = value; }
    /// <summary>An emote moves all of you, not what's over your hips alone.</summary>
    internal bool Legs { get => myLegs; set => myLegs = value; }
    /// <summary>(Passed out: they stay on it, asleep) How that has them. In the water, at a table, with somebody on a lap only their head goes down.</summary>
    internal OutSeat Asleep(nint who) {
        if(Sitting.Count == 0 || !Sitting.TryGetValue(who, out var s) || s.W <= .5f || Find(s.Key) is not { } on) return OutSeat.None;
        if(on.P.Rig.Garden is { Lounges: true }) return OutSeat.Lies; if(on.P.Rig.Wet > 0 || on.P.Rig.Kind == "dining" || s.Way == SeatWay.Lap) return OutSeat.Nods;
        foreach(var (_, other) in Sitting) if(other.Way == SeatWay.Lap && other.Key == s.Key && other.Seat == s.Seat) return OutSeat.Nods;
        return OutSeat.Slumps;
    }
    internal bool Stays(nint who) => Asleep(who) != OutSeat.None;
    internal bool CanSit(nint who) => ObjectAlive(who) && (!PassedOut.Is(who) || Stays(who)) && !its.Scene.InCarryPose(who) && !Mounted(who) && !its.Leashes.LeashedBy(who) && !SeatedByGame(who) && !its.Fight.Down;
    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    internal Vector3? Walks() => wish.Length > 0 && Find(wish) is { } item && SelfActor() is { } me ? item.P.Rig.Garden is { Lounges: true } ? Round(item.P, me.Position) : Saunas.Way(item.P, me.Position, StandsAt(item.P, wishSeat, me.Position)) : null;
    private Vector3 Round(Prop p, Vector3 from) => (p.Grip.At + Vector3.Transform(new Vector3(LoungeSpots.Way(p.Rig, wishSeat, In(p, from), p.Size), 0) * p.Size, p.Grip.Turn)) with { Y = p.Grip.At.Y };
    /// <summary>The last step backwards: turned round before you sit down, as anybody does.</summary>
    internal float Faces() => wish.Length > 0 && SelfActor() is { } me && Find(wish) is { } item && Flat(StandsAt(item.P, wishSeat, me.Position) - me.Position) < .6f ? Yaw(LooksFrom(item.P, wishSeat, me.Position)) : float.NaN;
    private static float Yaw(Vector3 way) => MathF.Atan2(way.X, way.Z);
    /// <summary>Not turned round yet, and there's time for it.</summary>
    private bool Turns(RpItem on, IGameObject me) => wishTill - RpClock > 4.5 && MathF.Abs(MathF.IEEERemainder(Yaw(LooksFrom(on.P, wishSeat, me.Position)) - me.Rotation, MathF.Tau)) > .45f;

    /// <summary>(The UI, every frame) where something can be put down on a tub: its rim, the table in it.</summary>
    internal void Tops() {
        Span<TableTops.Round> all = stackalloc TableTops.Round[16]; var n = 0;
        foreach(var item in props.All) {
            if(n > all.Length - 2 || item.Going || !item.P.Placed || !(item.P.Rig.Wet > 0) || item.P.Rig.Rim.Length < 3 || item.P.Rig.Kind != "seat" || its.Placed.Sliding(item.P.Id) || its.Placed.Placing(item.P.Id)) continue;
            var p = item.P; Vector3 Up(float z) => p.Grip.At + Vector3.Transform(Vector3.UnitZ * (z * p.Size), p.Grip.Turn);
            var tub = TubShape.Of(p.Rig); all[n++] = new(Up(p.Rig.Rim[2] + .006f), (tub.Edge + .04f) * p.Size, (tub.Edge + .18f) * p.Size, tub.Square, p.Grip.Turn); if(TubLook.Of(p.Pose).Table) all[n++] = new(Up(p.Rig.Rim[2] - .004f), 0, .275f * p.Size);
        }
        TableTops.Rounds(all[..n]);
    }

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        if(SelfActor() is not { } me) { Sitting.Clear(); Mine = wish = string.Empty; return; }
        var now = RpClock;
        if(wish.Length > 0) {
            if(now > wishTill || Find(wish) is not { } want) wish = string.Empty;
            // (somebody was quicker: the next one)
            else if(wishWay != SeatWay.Lap && At(wish, wishSeat) is not 0 and var other && other != me.Address && Nearest(want, me.Position) is >= 0 and var free) wishSeat = free;
            // (as near as it lets you: a tub's side can be in the way)
            else if(Flat(StandsAt(want.P, wishSeat, me.Position) - me.Position) is var off && (off <= .36f && !Turns(want, me) || off < 1.5f && now > wishTill - 5)) { (Mine, mySeat, myWay, satAt, satFrom) = (wish, wishSeat, wishWay, now, me.Position); (myNudge, shoes, wish) = (wishWay == SeatWay.Lap ? default : SeatShare.Beside(this, Mine, mySeat, me.Address), null, string.Empty); }
        }
        // (up by the button alone: your keys don't take you off it, SeatStays. Somewhere else for all that: moved by something else, or on the way to another one)
        if(Mine.Length > 0 && now - satAt > .5 && Flat(me.Position - satFrom) > (walkHook && Settled ? 1.5f : .45f)) Mine = string.Empty;
        if(Mine.Length > 0 && (!config.Enabled || Find(Mine) == null || !CanSit(me.Address))) Mine = string.Empty;
        foreach(var s in Sitting.Values) s.Known = false;
        if(Mine.Length > 0) Sat(me.Address, new(Mine, mySeat, myArms, myWay, Moved(me.Address), myLegs));
        foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Games.Around.Seat is { } said) Sat(pair.Owner, said);
        List<nint>? gone = null;
        foreach(var (who, s) in Sitting) {
            var item = Find(s.Key); if(item != null) s.Item = item.P.Id;
            s.Wants = s.Known && item != null && CanSit(who); var had = s.W; s.W = Math.Clamp(s.W + (s.Wants ? 1 : -1.3f) * dt / (item?.P.Rig.Garden is { Lounges: true } ? Lies : .75f), 0, 1);
            if(had < .55f && s.W >= .55f && item is { P.Rig.Wet: > 0 }) PlaySound("rp_tub_in", SpotOf(item.P, s.Seat), .45f, 14, who);
            if(had >= .55f && s.W < .55f && item is { P.Rig.Wet: > 0 }) PlaySound("rp_tub_out", SpotOf(item.P, s.Seat), .40f, 14, who);
            s.Lies = item?.P.Rig.Garden is { Lounges: true }; if(!s.Bodiless || !s.Wants) Moves(who, s, !s.Wants || s.W <= 0 ? (ushort)0 : s.Lies ? LedAnimation.Idle : Sits(who, s)); if(s.W > 0 && ObjectAlive(who)) s.Looks = Picked(who, me.Address); if(!ObjectAlive(who) || s.W <= 0 && !s.Wants) (gone ??= new()).Add(who);
        }
        if(gone != null) foreach(var who in gone) { Sitting.Remove(who); Emotes.Forget(who); Gaze.Forget(who); }
        Emotes.Step(); Gaze.Step();

        void Sat(nint who, in SeatSaid said) {
            var (key, seat, arms, way, by, free) = said;
            if(!ObjectAlive(who) || Find(key) is not { } item || seat >= Places(item.P).Length) return;
            // (redrawn right now, no body to them: all of it stays as it is. They were got up for that moment, and out of whatever they were dancing)
            if(!Root(who, out var at, out _, out _)) { if(Sitting.TryGetValue(who, out var same) && same.Key == key) (same.Known, same.Bodiless) = (true, true); return; }
            if(Flat(SpotOf(item.P, seat) - at) > 2 + item.P.Size * 1.5f && !Games.Around.Pools.Carries(item, at)) return;
            var host = At(key, seat); if(way == SeatWay.Lap && (host == 0 || host == who || LalaOnly(host) || LalaOnly(who))) way = SeatWay.In;
            if(way == SeatWay.Lap ? !SeatLaps.On(item.P) : !(item.P.Rig.Wet > 0)) way = SeatWay.In;
            if(way != SeatWay.Lap && host != 0 && host != who && SeatShare.On(this, key, seat, who) >= SeatShare.Most) return;
            if(!Sitting.TryGetValue(who, out var s) || s.Key != key) { if(s != null) Still(who, s); Sitting[who] = s = new(key, seat) { Item = item.P.Id }; }
            (s.Known, s.Bodiless, s.Seat, s.Laid, s.Way, s.By, s.Free) = (true, false, seat, arms, way, by, free);
        }
    }
    /// <summary>The animation they sit by: on a lap as on a chair, whatever they've picked.</summary>
    private ushort Sits(nint who, Sitter s) { var (plays, ground) = Games.Around.Poses.On(who); s.Ground = ground && s.Way != SeatWay.Lap; return ground == s.Ground ? plays : Games.Around.Poses.For(who, false); }
    /// <summary>All you've moved yourself by: here, and with a heels plugin since you sat down. (What it had for the shoes is no more than that: nobody sits higher for it)</summary>
    private SeatNudge Moved(nint me) {
        var off = BodyState.Off(me); if(RpClock - satAt < 1.2) { shoes = off; return myNudge; }
        if((off - (shoes ??= off)) is var by && by.LengthSquared() < 1e-6f || Find(Mine) is not { } item) return myNudge;
        var ahead = FacesAt(item.P, mySeat); var left = Vector3.Cross(Vector3.UnitY, ahead);
        return new SeatNudge(myNudge.Left + Vector3.Dot(by, left), myNudge.Up + by.Y, myNudge.Ahead + Vector3.Dot(by, ahead), myNudge.Turn).Fair();
    }
    /// <summary>Whom somebody has picked: where that one's head is. Null: nobody, themselves, too far off to look at.</summary>
    internal static Vector3? Picked(nint who, nint me) {
        var on = who == me ? (Targets.Target ?? Targets.SoftTarget)?.Address ?? 0 : TargetedBy(who);
        return on != 0 && on != who && ObjectAlive(on) && Voices.HeadAt(on) is { } head && Root(who, out var at, out _, out _) && Vector3.DistanceSquared(head, at) < 900 ? head : null;
    }
    private static nint TargetedBy(nint who) { foreach(var one in Objects) if(one.Address == who) return one.TargetObject?.Address ?? 0; return 0; }
    /// <summary>They sit by the game's own animation, as at a card table: that one (0: up), or an emote for as long as it goes on.</summary>
    internal void Moves(nint who, Sitter s, ushort sits) {
        var now = RpClock; if((Emotes.Began(who) ?? (s.Wants ? Emotes.Went(who, s.Anim, ref s.Going) : null)) is { } begins) {
            var over = begins.Does.As == EmoteAs.Over; if(over && s.Run != null) s.EmoteEnd = now;
            (s.Run, s.Over, s.Anim) = (over ? null : new(begins.Does, now), over ? new(begins.Does, now) : null, begins.Loop);
        }
        if(s.Over is { } had && !had.GoesOn(now, HeldLoop.On(who, had.Does.Part))) s.Over = null;
        // (an emote, as long as it goes on: then they're back in the way they sit. The game goes from one to the other softly, so it's over a moment later)
        if(s.Run is { } run) {
            var (at, inLoop) = HeldLoop.Gets(who); if(s.Wants && run.GoesOn(now, at, inLoop) && HeldLoop.Keeps(who, run.Does.Plays)) { Emotes.Holds(who, s.Anim, sits, s.On); s.Emotes = true; return; }
            if(run.Does.GoesOn) s.Going = 0;   // (lost, but the game has them in it still: taken up again)
            (s.Run, s.EmoteEnd) = (null, now);
        }
        s.Anim = HeldLoop.Sits(who, s.Anim, sits); Emotes.Holds(who, s.Anim, sits, s.On); s.Emotes = now - s.EmoteEnd < .4 || s.Over is { Does.Nods: false } || s.Anim != 0 && HeldLoop.Plays(who).Upper != 0;
    }
    private static void Still(nint who, Sitter s) => s.Anim = HeldLoop.Up(who, s.Anim);

    internal string Say() => Mine.Length > 0 && Mine[0] != '#' && SelfActor() is { } me ? new SeatSaid(Mine, mySeat, myArms, myWay, Moved(me.Address), myLegs).Say() : string.Empty;
    private const float Lies = 1.9f;                       // (seconds: sat down on its edge, legs up, back)
    private const int MostPlaces = 12;                       // (on one seat, at most)
    internal static SeatSaid? Hear(JsonElement d) {
        if(!d.Says("seat", out var one) || one.ValueKind != JsonValueKind.Array || one.GetArrayLength() is var many && many < 3) return null;
        if(one[0].ValueKind != JsonValueKind.String || one[0].GetString() is not { Length: > 0 and < 24 } key || !one[1].NumInt32(out var seat) || seat is < 0 or >= MostPlaces) return null;
        if(!one[2].NumInt32(out var laid)) return null; var arms = laid == 1; var way = many > 3 && one[3].NumInt32(out var w) && w is >= 0 and <= (int)SeatWay.Lap ? (SeatWay)w : SeatWay.In;
        float At(int i, float per) => many > i && one[i].NumSingle(out var v) ? v / per : 0;
        return new(key, seat, arms, way, new SeatNudge(At(4, 100), At(5, 100), At(6, 100), At(7, 180 / MathF.PI)).Fair(), At(8, 1) == 1);
    }
    internal void Off() { foreach(var (who, s) in Sitting) { Still(who, s); Emotes.Forget(who); } Emotes.Step(); Sitting.Clear(); Mine = wish = string.Empty; }
}
