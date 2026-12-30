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
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; var t = (float)(RpClock % 3600);
        for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        // two sheets that turn slowly against each other and heave a little: less than they're apart, or one comes through the other in patches
        parts[2] = new(new(0, 0, .0008f * MathF.Sin(t * 1.10f) - .0010f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, t * .035f), Vector3.One);
        parts[3] = new(new(0, 0, .0008f * MathF.Sin(t * 1.63f + 1) + .0010f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -t * .052f), Vector3.One);
        // (the froth over the jets: six bright patches that came and went on it. Out of sight, under the floor)
        for(var i = 4; i < 10; i++) parts[i] = new(new(0, 0, -.7f), Quaternion.Identity, new(.001f));
        return parts;
    }
}
