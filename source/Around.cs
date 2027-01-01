using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What stands about that isn't a game, but takes more of somebody than a hand: to ride, to sit on, to cook at. The hub of it, as GameHub is the games'.</summary>
internal sealed class Around(GameParts its, GameHub games) {
    internal Rides Rides { get; } = new(its, games);
    internal Seats Seats { get; } = new(its, games);
    internal SitPoses Poses { get; } = new(its, games);
    internal Trays Trays { get; } = new(its, games);
    internal Grills Grills { get; } = new(its, games);
    internal Laptops Laptops { get; } = new(its, games);
    internal PartyBalloons Balloons { get; } = new();
    internal Cuffs Cuffs { get; } = new(its, games);
    internal Flames Flames { get; } = new(its);
    internal AroundHud Hud { get; } = new(its, games);
    // ---- in the garden: pools and what floats in them, a sauna, a fire, a table to eat at (GardenRig.cs)
    internal WaterFx Water { get; } = new(its);
    internal Pools Pools { get; } = new(its, games);
    internal TubFloats TubFloats { get; } = new(its, games, one => games.Around.Seats.At(Game.PoolKey(one), 0) != 0);
    internal Swimmers Swimmers => swimmers ??= new(its, games, Pools, Water); private Swimmers? swimmers;
    internal SwimBodies SwimBodies => swimBodies ??= new(its, games, Pools, Swimmers); private SwimBodies? swimBodies;
    internal Saunas Saunas => saunas ??= new(its, games, Water); private Saunas? saunas;
    internal PropFloors Floors { get; } = new(its, games);
    /// <summary>You stay where you've sat down, and in the water.</summary>
    internal SeatStays Stays { get; } = new(its, games);
    /// <summary>Whoever sits at a card table or a board.</summary>
    internal TableSits Tables { get; } = new(its, games);
    internal Campfires Campfires => campfires ??= new(its, games, Water); private Campfires? campfires;
    internal StringLights Strings { get; } = new(its);
    internal WetSkin Skin { get; } = new(its, games);
    internal GardenActs Acts { get; } = new(its, games);
    internal RoomView View { get; } = new(its, games);
    internal bool AnyCuffs { get { foreach(var pair in its.Pairs.All) if(pair.Games.Around.Cuffs != null) return true; return Cuffs.Mine.Length > 0; } }

    /// <summary>All of them, to those who ask (GameList).</summary>
    internal TableGame[] Props => [new RideProps(its, games), new SeatProps(its, games), new GrillProps(games), new LaptopProps(games), new BalloonProps(games), new CuffProps(games), new WareProps(its, games),
        new SwimProps(its, games), new FloatProps(its, games), new SaunaProps(its, games), new CampfireProps(its, games), new DinnerProps(its, games), new StringProps(its, games)];

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        // (nobody on anything: not looked into)
        var (rides, sits, cuffed) = (Rides.Any, Seats.Any, Cuffs.Any); foreach(var pair in its.Pairs.All) { var said = pair.Games.Around; rides |= said.Ride != null; sits |= said.Seat != null; cuffed |= said.Cuffs != null; }
        Pools.Step(dt); TubFloats.Step(dt); if(Pools.Any || Swimmers.Any) { Swimmers.Hears(); Swimmers.Step(dt); }
        if(rides) Rides.Step(dt); if(sits) Seats.Step(dt); Seats.Tops(); DinnerProps.Tops(its.Props); Trays.Step(); Grills.Step(dt); Laptops.Step(dt); Balloons.Step(); if(cuffed) Cuffs.Step();
        if(Seats.Emotes.AnyChanges && SelfActor() is { } me && Seats.Emotes.Changes(me.Address)) SitsOtherwise();
        Acts.Step(); Saunas.Step(dt); Floors.Step(dt); Campfires.Step(dt); Skin.Step(dt); View.Step(dt);
    }
    /// <summary>(The game's frame)</summary>
    internal void Tick() { Floors.Back(); Water.Theirs.Step(); }
    /// <summary>(The bone update, before the hands)</summary>
    internal void Pose() { Rides.Bodies.Pose(); Seats.Bodies.Pose(); SwimBodies.Pose(); }
    /// <summary>They're on something of ours, their legs are its.</summary>
    internal bool Rests(nint who) => Seats.Sitting.TryGetValue(who, out var s) && s.W > 0 || Rides.Riders.ContainsKey(who);
    internal Vector3? Walks() => Rides.Walks() ?? Seats.Walks() ?? Swimmers.Walks();
    /// <summary>(/slappy cpose, or the game's own) the next way to sit or lie, on whatever you're on. False: you're on nothing.</summary>
    internal bool SitsOtherwise() {
        if(Seats.Mine.Length == 0 && Swimmers is not { You: not null, Mine: SwimWay.Edge } && !games.Cards.cardSat && !games.Boards.boardSat) return false;
        Poses.Next(); return true;
    }
    /// <summary>You're on one of them, all of you.</summary>
    internal bool HasYou => Rides.Mine.Length + Seats.Mine.Length > 0;
    /// <summary>Something of it goes on, whatever became of what it's at.</summary>
    internal bool On => Trays.Any || Laptops.Any || Rides.Riders.Count + Seats.Sitting.Count > 0 || Rides.Mine.Length + Seats.Mine.Length > 0 || Pools.Any || TubFloats.Any || Swimmers.Any || Saunas.Any || Floors.Any || Campfires.Any || Skin.Any || Strings.Any;
    internal void Off() { Rides.Off(); Seats.Off(); Trays.Off(); Grills.Off(); Laptops.Off(); Balloons.Clear(); Cuffs.Off(); SwimBodies.Off(); Swimmers.Off(); Water.Theirs.Off(); Pools.Off(); TubFloats.Off(); Saunas.Off(); Floors.Off(); Tables.Off(); Campfires.Off(); Skin.Off(); Acts.Off(); View.Off(); }
    /// <summary>(The bone update, once what's held is where it is) one that goes along with something: put where that has it. False: it stands by itself.</summary>
    internal bool Carried(RpItem item) => Trays.Carried(item) || Cuffs.Carried(item) || Pools.Floats(item) || TubFloats.Floats(item);

    internal string Say() {
        // (in two: seven at once leaves something behind every frame, even of nothing)
        var most = Rides.Say() + Seats.Say() + Trays.Say() + Grills.Say(); var rest = Laptops.Say() + Cuffs.Say() + Poses.Say(Seats.Mine.Length > 0 || Swimmers.Mine == SwimWay.Edge || games.Cards.cardMine.Length > 0 || games.Boards.boardMine.Length > 0);
        var garden = Swimmers.Say() + Campfires.Say() + Acts.Say() + Tables.Say(); return most + rest + garden;
    }
    internal static void Hear(RemotePlayer remote, JsonElement d) =>
        remote.Games.Around = new(GrabbySlappy.Rides.Hear(d), GrabbySlappy.Seats.Hear(d), SitPoses.Hear(d), GrabbySlappy.Trays.Hear(d), GrabbySlappy.Grills.Hear(d), GrabbySlappy.Laptops.Hear(d), GrabbySlappy.Cuffs.Hear(d),
            GrabbySlappy.Swimmers.Hear(d), GrabbySlappy.Campfires.Hear(d), GardenActs.Hear(d), TableSaid.Hear(d));

    /// <summary>Another of the same: beside those that are there already.</summary>
    internal Vector3 Beside(Vector3 spot, Quaternion turn, string kind, float apart) {
        var side = Vector3.Transform(Vector3.UnitX, turn);
        for(var i = 0; i < 9; i++) {
            var at = spot + side * (apart * ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1)); var free = true;
            foreach(var item in its.Props.All) if(!item.Going && item.P.Placed && item.P.Rig.Kind == kind && Vector3.Distance(item.P.Grip.At, at) < apart * .8f) { free = false; break; }
            if(free) return at;
        }
        return spot;
    }
}
