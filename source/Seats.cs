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
        internal bool Wants { get; set; } internal bool Known { get; set; } internal bool Shown { get; set; }
        internal float W { get; set; }
        internal ushort Anim { get; set; }
        internal bool Laid { get; set; } = true;                          // (their arms along its arms, its rim; else as the game has them)
    }
    internal Dictionary<nint, Sitter> Sitting { get; } = ByAddress.Map<Sitter>();
    internal SeatBodies Bodies { get; } = new(parts, games);

    /// <summary>What you sit on, by what it's called everywhere. Empty: nothing.</summary>
    internal string Mine { get; private set; } = string.Empty;
    internal bool Any => Mine.Length + wish.Length + Sitting.Count > 0;
    private int mySeat; private bool myArms = true;
    private string wish = string.Empty; private int wishSeat; private double wishTill, satAt; private Vector3 satFrom;

    private RpItem? Find(string key) { foreach(var item in props.All) if(!item.Going && item.P.Rig.Sits.Length > 0 && PoolKey(item) == key) return item; return null; }
    internal static Vector3 SpotOf(Prop p, int seat) { var s = p.Rig.Sits[Math.Clamp(seat, 0, p.Rig.Sits.Length - 1)]; return p.Grip.At + Vector3.Transform(new Vector3(s[0], s[1], s[2]) * p.Size, p.Grip.Turn); }
    /// <summary>Which way whoever sits there looks (the world's).</summary>
    internal static Vector3 FacesAt(Prop p, int seat) { var s = p.Rig.Sits[Math.Clamp(seat, 0, p.Rig.Sits.Length - 1)]; var a = s[3]; return Vector3.Transform(p.Rig.Sits.Length > 1 ? new Vector3(-MathF.Cos(a), -MathF.Sin(a), 0) : -Vector3.UnitY, p.Grip.Turn); }
    /// <summary>Where they stand before they sit down and once they're up: in front of it, not in it.</summary>
    private static Vector3 StandsAt(Prop p, int seat) => (SpotOf(p, seat) + FacesAt(p, seat) * (p.Rig.Wet > 0 ? .52f : .42f) * p.Size) with { Y = p.Grip.At.Y };
    /// <summary>Who's sat there. 0: nobody.</summary>
    internal nint At(string key, int seat) { foreach(var (who, s) in Sitting) if(s.Key == key && s.Seat == seat && (s.Wants || s.W > .3f)) return who; return 0; }
    /// <summary>How high the water is they're sat in (the world's). Null: they aren't in any.</summary>
    internal float? Water(nint who) => Sitting.Count > 0 && Sitting.TryGetValue(who, out var s) && s.W > .3f && props.Find(s.Item, out var item) && item.P.Rig.Wet > 0 ? item.P.Grip.At.Y + item.P.Rig.Wet * item.P.Size : null;
    internal int Free(RpItem item) { var n = 0; for(var i = 0; i < item.P.Rig.Sits.Length; i++) if(At(PoolKey(item), i) == 0) n++; return n; }

    /// <summary>A click on one: over to the nearest free place on it, and down.</summary>
    internal void Click(RpItem item) {
        var key = PoolKey(item); if(Mine == key) { GetUp(); return; }
        if(SelfActor() is not { } me) return;
        if(!CanSit(me.Address) || Games.Around.Rides.Mine.Length > 0) { rpSaid = Games.Around.Rides.Mine.Length > 0 ? "Get off first." : "You can't sit down now."; return; }
        var best = -1; var near = float.MaxValue;
        for(var i = 0; i < item.P.Rig.Sits.Length; i++) if(At(key, i) == 0 && Flat(SpotOf(item.P, i) - me.Position) is var d && d < near) (best, near) = (i, d);
        if(best < 0) { rpSaid = "There's no room left."; return; }
        (wish, wishSeat, wishTill) = (key, best, RpClock + 8);
    }
    /// <summary>You're where there's room for more.</summary>
    internal bool Shared => Find(Mine) is { } on && on.P.Rig.Sits.Length > 1;
    internal void GetUp() { Mine = wish = string.Empty; }
    /// <summary>In a tub: the next place round, if that's free.</summary>
    internal void MoveOver() { if(Find(Mine) is not { } item) return; var n = item.P.Rig.Sits.Length; for(var i = 1; i < n; i++) if(At(Mine, (mySeat + i) % n) == 0) { mySeat = (mySeat + i) % n; satAt = RpClock; return; } }
    internal bool Arms { get => myArms; set => myArms = value; }
    private bool CanSit(nint who) => ObjectAlive(who) && !PassedOut.Is(who) && !its.Scene.InCarryPose(who) && !Mounted(who) && !its.Leashes.LeashedBy(who) && !SeatedByGame(who) && !its.Fight.Down;
    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    internal Vector3? Walks() => wish.Length > 0 && Find(wish) is { } item ? StandsAt(item.P, wishSeat) : null;
    /// <summary>The last step backwards: turned round before you sit down, as anybody does.</summary>
    internal float Faces() => wish.Length > 0 && SelfActor() is { } me && Find(wish) is { } item && Flat(StandsAt(item.P, wishSeat) - me.Position) < .6f ? Yaw(FacesAt(item.P, wishSeat)) : float.NaN;
    private static float Yaw(Vector3 way) => MathF.Atan2(way.X, way.Z);
    /// <summary>Not turned round yet, and there's time for it.</summary>
    private bool Turns(RpItem on, IGameObject me) => wishTill - RpClock > 4.5 && MathF.Abs(MathF.IEEERemainder(Yaw(FacesAt(on.P, wishSeat)) - me.Rotation, MathF.Tau)) > .45f;

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        if(SelfActor() is not { } me) { Sitting.Clear(); Mine = wish = string.Empty; return; }
        var now = RpClock;
        if(wish.Length > 0) {
            if(now > wishTill || Find(wish) is not { } want || At(wish, wishSeat) is not 0 and var other && other != me.Address) wish = string.Empty;
            // (as near as it lets you: a tub's side can be in the way)
            else if(Flat(StandsAt(want.P, wishSeat) - me.Position) is var off && (off <= .36f && !Turns(want, me) || off < 1.5f && now > wishTill - 5)) { (Mine, mySeat, satAt, satFrom) = (wish, wishSeat, now, me.Position); wish = string.Empty; }
        }
        // (walked off: up)
        if(Mine.Length > 0 && now - satAt > .5 && Flat(me.Position - satFrom) > .45f) GetUp();
        if(Mine.Length > 0 && (!config.Enabled || Find(Mine) == null || !CanSit(me.Address))) Mine = string.Empty;
        foreach(var s in Sitting.Values) s.Known = false;
        if(Mine.Length > 0) On(me.Address, Mine, mySeat, myArms);
        foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Games.Around.Seat is { } said) On(pair.Owner, said.Key, said.Seat, said.Arms);
        List<nint>? gone = null;
        foreach(var (who, s) in Sitting) {
            var item = Find(s.Key); if(item != null) s.Item = item.P.Id;
            s.Wants = s.Known && item != null && CanSit(who); var had = s.W; s.W = Math.Clamp(s.W + (s.Wants ? 1 : -1.3f) * dt / .75f, 0, 1);
            if(had < .55f && s.W >= .55f && item != null) PlaySound(item.P.Rig.Wet > 0 ? "rp_tub_in" : "rp_chair_sit", SpotOf(item.P, s.Seat), item.P.Rig.Wet > 0 ? .45f : .30f, 14, who);
            if(had >= .55f && s.W < .55f && item is { P.Rig.Wet: > 0 }) PlaySound("rp_tub_out", SpotOf(item.P, s.Seat), .40f, 14, who);
            Moves(who, s); if(!ObjectAlive(who) || s.W <= 0 && !s.Wants) (gone ??= new()).Add(who);
        }
        if(gone != null) foreach(var who in gone) Sitting.Remove(who);

        void On(nint who, string key, int seat, bool arms) {
            if(!ObjectAlive(who) || Find(key) is not { } item || seat >= item.P.Rig.Sits.Length || !Root(who, out var at, out _, out _) || Flat(SpotOf(item.P, seat) - at) > 3) return;
            if(At(key, seat) is not 0 and var there && there != who) return;
            if(!Sitting.TryGetValue(who, out var s) || s.Key != key) { if(s != null) Still(who, s); Sitting[who] = s = new(key, seat) { Item = item.P.Id }; }
            (s.Known, s.Seat, s.Laid) = (true, seat, arms);
        }
    }
    /// <summary>They sit by the game's own animation, as at a card table.</summary>
    private void Moves(nint who, Sitter s) => s.Anim = HeldLoop.Sits(who, s.Anim, s.Wants && s.W > 0 ? Games.Around.Poses.For(who, false) : (ushort)0);
    private static void Still(nint who, Sitter s) => s.Anim = HeldLoop.Up(who, s.Anim);

    internal string Say() => Mine.Length > 0 && Mine[0] != '#' ? $",\"seat\":[\"{Mine}\",{mySeat},{(myArms ? 1 : 0)}]" : string.Empty;
    internal static (string Key, int Seat, bool Arms)? Hear(JsonElement d) =>
        d.TryGetProperty("seat", out var one) && one.ValueKind == JsonValueKind.Array && one.GetArrayLength() >= 3 && one[0].ValueKind == JsonValueKind.String && one[0].GetString() is { Length: > 0 and < 24 } key && one[1].NumInt32(out var seat) && seat is >= 0 and < 12 && one[2].NumInt32(out var arms) ? (key, seat, arms == 1) : null;
    internal void Off() { foreach(var (who, s) in Sitting) Still(who, s); Sitting.Clear(); Mine = wish = string.Empty; }
}
