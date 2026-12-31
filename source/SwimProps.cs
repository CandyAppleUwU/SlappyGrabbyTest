using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What the props ask of a swimming pool.</summary>
internal sealed class SwimProps(GameParts its, GameHub Games) : TableGame {
    private Swimmers Swimmers => Games.Around.Swimmers;
    private const int Bones = 12, FirstWave = 2;               // (what its water hangs on)
    private static readonly Part Away = new(new(0, 0, -.7f), Quaternion.Identity, new(.001f));

    internal override bool Has(string kind) => kind == "swim";
    internal override float Ahead => 4.4f * TableSizing.Fair(its.Config.RpPoolSize);
    internal override void PutUp(RpItem item) => item.P.Size = TableSizing.Fair(its.Config.RpPoolSize);
    internal override string PutUpSays(string type) => "Click it to get in. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => GardenDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => true;
    /// <summary>You're in it, or on something that floats in it: what's to be done is at the top of the screen, and the mouse leaves it alone.</summary>
    internal override bool MineIs(RpItem item) => Swimmers.You is { } you && you.Pool == item.P.Id || Games.Around.Seats.Yours is { P.Rig.Kind: "float" } on && Games.Around.Pools.At(on.P.PutAt, .3f) is { } around && around.Item == item;
    internal override bool Played(RpItem item) { foreach(var s in Swimmers.All.Values) if(s.In && s.Pool == item.P.Id) return true; return false; }
    internal override (string Name, Action Does)? First(RpItem item, int free) => MineIs(item) ? null : ("Get in", () => Swimmers.GetIn(item, SwimDoes.Climb));
    internal override void Menu(RpItem item, nint me) {
        if(!GameList.NotYours(item)) { TableSizing.Menu(its, item, PropNames.RpName(item.P.Type), ref its.Config.RpPoolSize); PoolLook.Menu(its, item, me); ImGui.Separator(); }
        if(MineIs(item)) { if(ImGui.Selectable("Get out")) Swimmers.GetOut(); return; }
        if(ImGui.Selectable("Get in")) Swimmers.GetIn(item, SwimDoes.Climb);
        if(ImGui.Selectable("Cannonball")) Swimmers.GetIn(item, SwimDoes.Bomb);
        if(ImGui.Selectable("Dive in")) Swimmers.GetIn(item, SwimDoes.Dive);
        if(ImGui.Selectable("Sit on the side")) Swimmers.GetIn(item, SwimDoes.Climb, true);
    }
    /// <summary>Its water, each piece of it up and down and tipped as the waves go through; its lights.</summary>
    internal override Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        if(item.P.Rig.Garden is not { } g) return parts; var t = Pools.Tide; var stir = Games.Around.Pools.Stirred(item.P.Id); const float d = .30f;
        for(var i = 0; i < Bones && i < g.Waves.Length; i++) {
            var at = new Vector2(g.Waves[i][0], g.Waves[i][1]); float Up(Vector2 on) => BasinShape.Swell(on, t, stir); var up = Up(at); var tip = Quaternion.Normalize(new Quaternion((Up(at + new Vector2(0, d)) - up) / d / 2, -(Up(at + new Vector2(d, 0)) - up) / d / 2, 0, 1)); var pin = new Vector3(at, item.P.Rig.Wet);
            // (near its sides hardly at all: it stays under the mosaic's edge)
            parts[FirstWave + i] = Part.Map(pin, pin + new Vector3(0, 0, up), tip, Vector3.One);
        }
        if(g.Glows > 0 && !item.P.Lit) parts[g.Glows] = Away;
        return parts;
    }
}

/// <summary>...and of what floats in one.</summary>
internal sealed class FloatProps(GameParts its, GameHub Games) : TableGame {
    private Seats Seats => Games.Around.Seats;
    internal override bool Has(string kind) => kind == "float";
    internal override bool Several => true;
    internal override float Ahead => 1.6f;
    /// <summary>Stood in a pool, or before one: on its water at once.</summary>
    internal override Vector3 Beside(Vector3 spot, Quaternion turn) {
        foreach(var pool in Games.Around.Pools.All) { var own = pool.In(spot); if(pool.Shape.Off(new(own.X, own.Y)) * pool.Size < 2.5f) { var at = pool.Shape.Within(new(own.X, own.Y), .8f); return Games.Around.Beside(pool.Out(new(at, 0)), turn, "float", 1.2f); } }
        return Games.Around.Beside(spot, turn, "float", 1.5f);
    }
    internal override void PutUp(RpItem item) => item.P.Size = TableSizing.Of(its.Config, item.P.Type);
    internal override void MenuOfYours(RpItem item, nint me) => TableSizing.Menu(its, item);
    internal override string PutUpSays(string type) => type == "rp_float_tray" ? "Glasses go on it. Shift + drag moves it." : "Click it to get on. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => GardenDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => Games.Around.Pools.At(item.P.PutAt, .3f) != null;
    internal override bool MineIs(RpItem item) => Seats.Mine.Length > 0 && Seats.Mine == Game.PoolKey(item);
    internal override bool Played(RpItem item) => item.P.Rig.Sits.Length > 0 && Seats.Free(item) < item.P.Rig.Sits.Length;
    internal override (string Name, Action Does)? First(RpItem item, int free) => item.P.Rig.Sits.Length == 0 ? null : Seats.Mine == Game.PoolKey(item) ? ("Get off", Seats.GetUp) : SeatShare.Full(Seats, item) ? null : ("Get on", () => Seats.Click(item));
    internal override void Menu(RpItem item, nint me) {
        if(item.P.Rig.Sits.Length == 0) return;
        if(Seats.Mine != Game.PoolKey(item)) { if(!SeatShare.Full(Seats, item) && ImGui.Selectable("Get on")) Seats.Click(item); return; }
        if(ImGui.Selectable("Get off")) Seats.GetUp(); if(ImGui.Selectable("Lie another way")) Games.Around.Poses.Next();
    }
}
