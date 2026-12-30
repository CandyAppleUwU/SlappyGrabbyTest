using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What the props ask of a chair, a hot tub.</summary>
internal sealed class SeatProps(GameParts its, GameHub Games) : TableGame {
    private Seats Seats => Games.Around.Seats;

    internal override bool Has(string kind) => kind == "seat";
    internal override bool Several => true;
    internal override float Ahead => 1.7f;
    internal override Vector3 Beside(Vector3 spot, Quaternion turn) => Games.Around.Beside(spot, turn, "seat", .75f);
    internal override string PutUpSays(string type) => "Click it to sit down. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => PartyDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    /// <summary>Its water's never still.</summary>
    internal override bool Stirs(RpItem item) => item.P.Rig.Wet > 0;
    internal override bool Played(RpItem item) => Seats.Free(item) < item.P.Rig.Sits.Length;
    internal override (string Name, Action Does)? First(RpItem item, int free) => Seats.Mine == Game.PoolKey(item) ? ("Get up", Seats.GetUp) : Seats.Free(item) == 0 ? null : (item.P.Rig.Wet > 0 ? "Get in" : "Sit down", () => Seats.Click(item));
    internal override void Menu(RpItem item, nint me) {
        if(Seats.Mine != Game.PoolKey(item)) { if(Seats.Free(item) > 0 && ImGui.Selectable(item.P.Rig.Wet > 0 ? "Get in" : "Sit down")) Seats.Click(item); return; }
        if(ImGui.Selectable(item.P.Rig.Wet > 0 ? "Get out" : "Get up")) Seats.GetUp();
        Games.Around.Poses.Menu();
        var arms = Seats.Arms; if(ImGui.Checkbox(item.P.Rig.Wet > 0 ? "Arms along the rim" : "Arms on its arms", ref arms)) Seats.Arms = arms;
        if(item.P.Rig.Sits.Length > 1 && ImGui.Selectable("Move over")) Seats.MoveOver();
    }
    internal override Part[]? Parts(RpItem item) {
        if(!(item.P.Rig.Wet > 0)) return null;
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; var t = (float)(RpClock % 3600); var wet = item.P.Rig.Wet;
        for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        // two sheets that turn slowly against each other and heave a little; the froth over each jet comes and goes, never two alike
        parts[2] = new(new(0, 0, .0030f * MathF.Sin(t * 1.10f)), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, t * .035f), Vector3.One);
        parts[3] = new(new(0, 0, .0024f * MathF.Sin(t * 1.63f + 1)), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -t * .052f), Vector3.One);
        for(var i = 0; i < 6; i++) {
            var a = MathF.Tau * i / 6 + MathF.PI / 12; var c = new Vector3(.60f * MathF.Cos(a), .60f * MathF.Sin(a), wet); var k = .84f + .13f * MathF.Sin(t * (2.1f + .23f * i) + i * 1.9f) + .07f * MathF.Sin(t * (4.3f - .31f * i) + i);
            parts[4 + i] = Part.Map(c, c + new Vector3(.018f * MathF.Sin(t * .9f + i * 2.2f), .018f * MathF.Cos(t * .77f + i), .002f * MathF.Sin(t * 3.1f + i)), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .55f * MathF.Sin(t * .31f + i) + t * .06f), new(k, k, .7f + .5f * k));
        }
        return parts;
    }
}
