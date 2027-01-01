using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What the props ask of a chair, a hot tub.</summary>
internal sealed class SeatProps(GameParts its, GameHub Games) : TableGame {
    private Seats Seats => Games.Around.Seats;
    private Props props => its.Props;
    // (its bones: a cushion for each place, the table after them - the square one's a few further on. How high a cushion is as it's made, how far in from the side)
    private const int FirstCushion = 4;
    private const float CushionHigh = .200f, CushionIn = .235f;
    private static readonly Part Away = new(new(0, 0, -.7f), Quaternion.Identity, new(.001f));

    internal override bool Has(string kind) => kind == "seat";
    internal override bool Several => true;
    internal override float Ahead => 1.7f + 1.1f * (TableSizing.Fair(its.Config.RpTubSize) - 1);
    internal override void MenuOfYours(RpItem item, nint me) { if(!(item.P.Rig.Wet > 0)) TableSizing.Menu(its, item); }
    internal override void PutUp(RpItem item) => item.P.Size = item.P.Rig.Wet > 0 ? TableSizing.Fair(its.Config.RpTubSize) : TableSizing.Of(its.Config, item.P.Type);
    internal override Vector3 Beside(Vector3 spot, Quaternion turn) => Games.Around.Beside(spot, turn, "seat", 2.4f * TableSizing.Fair(its.Config.RpTubSize));
    internal override string PutUpSays(string type) => "Click it to sit down. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => (PartyDyes.Words(type) ?? GardenDyes.Words(type)) is { } w ? ([], [], w.Parts, w.Sets) : null;
    /// <summary>Its water's never still.</summary>
    internal override bool Stirs(RpItem item) => item.P.Rig.Wet > 0;
    /// <summary>You're in it: whatever's to be done is at the top of the screen, and it doesn't light up under the mouse.</summary>
    internal override bool MineIs(RpItem item) => Seats.Mine.Length > 0 && Seats.Mine == Game.PoolKey(item);
    internal override bool Played(RpItem item) => Seats.Free(item) < GrabbySlappy.Seats.Places(item.P).Length;
    internal override (string Name, Action Does)? First(RpItem item, int free) => Seats.Mine == Game.PoolKey(item) ? ("Get up", Seats.GetUp) : SeatShare.Full(Seats, item) ? null : (item.P.Rig.Wet > 0 ? "Get in" : "Sit down", () => Seats.Click(item));
    internal override void Menu(RpItem item, nint me) {
        var wet = item.P.Rig.Wet > 0;
        // (as big as they like, who's in it goes along)
        if(wet && !GameList.NotYours(item)) {
            TableSizing.Menu(its, item, PropNames.RpName(item.P.Type), ref its.Config.RpTubSize);
            TubLook.Menu(its, item, me);
            if(item.P.Rig.Garden is { Glows: > 0 }) PoolLook.Menu(its, item, me);
            if(TubFloats.Is(item.P)) Games.Around.TubFloats.Menu(item);
            ImGui.Separator();
        }
        Seats.Laps.Menu(item);
        if(Seats.Mine != Game.PoolKey(item)) { if(!SeatShare.Full(Seats, item) && ImGui.Selectable(wet ? "Get in" : "Sit down")) Seats.Click(item); return; }
        if(ImGui.Selectable(wet ? "Get out" : "Get up")) Seats.GetUp();
        Games.Around.Poses.Menu();
    }
    internal override Part[]? Parts(RpItem item) {
        if(!(item.P.Rig.Wet > 0)) return null;
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; var t = (float)(RpClock % 3600);
        for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        // two sheets that turn slowly against each other and heave a little: less than they're apart, or one comes through the other in patches
        // (a square one's can't turn, its corners would come out through the sides: they slide to and fro)
        var square = TubShape.Of(item.P.Rig).Square > 0; Vector3 Slid(float a, float b, float up) => square ? new(.018f * MathF.Sin(t * .23f + a), .018f * MathF.Sin(t * .19f + b), up) : new(0, 0, up);
        parts[2] = new(Slid(0, 2, .0008f * MathF.Sin(t * 1.10f) - .0010f), square ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, t * .035f), Vector3.One);
        parts[3] = new(Slid(3, 5, .0008f * MathF.Sin(t * 1.63f + 1) + .0010f), square ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -t * .052f), Vector3.One);
        // a cushion under whoever's too small to look out of it, as high as they need it; the table, if it's wanted
        var rig = item.P.Rig; var tub = TubShape.Of(rig); var seats = rig.Garden is { Foam.Length: 0 } ? 0 : rig.Sits.Length; var tablePart = rig.Garden is { Tub.Length: 5 } ? 14 : FirstCushion + seats;   // (right after the cushions; the square one's a few further on)
        var look = TubLook.Of(item.P.Pose);
        for(var i = 0; i < seats; i++) parts[FirstCushion + i] = Away;
        foreach(var (_, s) in Seats.Sitting) if(s.Item == item.P.Id && s.Seat < seats && s.Way != SeatWay.Lap && s.Place is { Boost: > .004f } on) {
            var high = on.Boost * SmoothStep(s.W) / CushionHigh; var seat = rig.Sits[s.Seat]; var broad = Math.Clamp(on.Big * 1.1f, .3f, 1); var out_ = MathF.Sqrt(on.Spot.X * on.Spot.X + on.Spot.Y * on.Spot.Y) - .025f - (tub.Edge * tub.Far(seat[3]) - CushionIn) * broad; var (sin, cos) = MathF.SinCos(seat[3]);
            parts[FirstCushion + s.Seat] = new(new(out_ * cos, out_ * sin, seat[2] * (1 - high)), Quaternion.Identity, new(broad, broad, high));
        }
        if(seats > 0 && (!look.Table || Games.Around.TubFloats.In(item) != null)) parts[tablePart] = Away;
        if(rig.Garden is { Glows: > 0 and var glows } && !item.P.Lit) parts[glows] = Away;
        // (it was made with foam on it: none of that's shown)
        if(rig.Garden is { Foam.Length: 2 } g) { parts[g.Foam[0]] = Away; parts[g.Foam[1]] = Away; }
        return parts;
    }
}
