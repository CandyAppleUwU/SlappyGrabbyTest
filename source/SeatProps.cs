using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What the props ask of a chair, a hot tub.</summary>
internal sealed class SeatProps(GameParts its, GameHub Games) : TableGame {
    private Seats Seats => Games.Around.Seats;
    private Props props => its.Props;
    // (its bones: six cushions, the table. How high a cushion is as it's made, how far out)
    private const int FirstCushion = 4, Cushions = 6, TablePart = 10;
    private const float CushionHigh = .200f, CushionAt = .665f;
    /// <summary>(Prop.Pose) with a table in it.</summary>
    internal static int Tabled => 1;
    private static readonly Part Away = new(new(0, 0, -.7f), Quaternion.Identity, new(.001f));

    internal override bool Has(string kind) => kind == "seat";
    internal override bool Several => true;
    internal override float Ahead => 1.7f + 1.1f * (TableSizing.Fair(its.Config.RpTubSize) - 1);
    internal override void PutUp(RpItem item) { if(item.P.Rig.Wet > 0) item.P.Size = TableSizing.Fair(its.Config.RpTubSize); }
    internal override Vector3 Beside(Vector3 spot, Quaternion turn) => Games.Around.Beside(spot, turn, "seat", 2.4f * TableSizing.Fair(its.Config.RpTubSize));
    internal override string PutUpSays(string type) => "Click it to sit down. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => PartyDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    /// <summary>Its water's never still.</summary>
    internal override bool Stirs(RpItem item) => item.P.Rig.Wet > 0;
    /// <summary>You're in it: whatever's to be done is at the top of the screen, and it doesn't light up under the mouse.</summary>
    internal override bool MineIs(RpItem item) => Seats.Mine.Length > 0 && Seats.Mine == Game.PoolKey(item);
    internal override bool Played(RpItem item) => Seats.Free(item) < item.P.Rig.Sits.Length;
    internal override (string Name, Action Does)? First(RpItem item, int free) => Seats.Mine == Game.PoolKey(item) ? ("Get up", Seats.GetUp) : Seats.Free(item) == 0 ? null : (item.P.Rig.Wet > 0 ? "Get in" : "Sit down", () => Seats.Click(item));
    internal override void Menu(RpItem item, nint me) {
        var wet = item.P.Rig.Wet > 0;
        // (as big as they like, who's in it goes along)
        if(wet && !GameList.NotYours(item)) {
            TableSizing.Menu(its, item, "Hot tub", ref its.Config.RpTubSize);
            var table = item.P.Pose == Tabled; if(ImGui.Checkbox("Table in the middle", ref table) && its.Owners.RpAdopt(item)) { props.Scene?.SetPose(me, item.P.Id, table ? Tabled : 0); (its.Config.RpPoses ??= new())[item.P.Type] = table ? Tabled : 0; its.Save(); }
            ImGui.Separator();
        }
        if(wet) for(var i = 0; i < item.P.Rig.Sits.Length; i++) if(Seats.HasLap(item, i, out var whose) && ImGui.Selectable($"Sit on {Seats.NameOf(whose)}'s lap##{i}")) Seats.Click(item, i);
        if(Seats.Mine != Game.PoolKey(item)) { if(Seats.Free(item) > 0 && ImGui.Selectable(wet ? "Get in" : "Sit down")) Seats.Click(item); return; }
        if(ImGui.Selectable(wet ? "Get out" : "Get up")) Seats.GetUp();
        Games.Around.Poses.Menu();
    }
    internal override Part[]? Parts(RpItem item) {
        if(!(item.P.Rig.Wet > 0)) return null;
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; var t = (float)(RpClock % 3600);
        for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        // two sheets that turn slowly against each other and heave a little: less than they're apart, or one comes through the other in patches
        parts[2] = new(new(0, 0, .0008f * MathF.Sin(t * 1.10f) - .0010f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, t * .035f), Vector3.One);
        parts[3] = new(new(0, 0, .0008f * MathF.Sin(t * 1.63f + 1) + .0010f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -t * .052f), Vector3.One);
        // a cushion under whoever's too small to look out of it, as high as they need it; the table, if it's wanted
        for(var i = 0; i < Cushions; i++) parts[FirstCushion + i] = Away;
        foreach(var (_, s) in Seats.Sitting) if(s.Item == item.P.Id && s.Seat < Cushions && s.Way != SeatWay.Lap && s.Place is { Boost: > .004f } on) {
            var high = on.Boost * SmoothStep(s.W) / CushionHigh; var seat = item.P.Rig.Sits[s.Seat]; var broad = Math.Clamp(on.Big * 1.1f, .3f, 1); var out_ = MathF.Sqrt(on.Spot.X * on.Spot.X + on.Spot.Y * on.Spot.Y) - .025f - CushionAt * broad; var (sin, cos) = MathF.SinCos(seat[3]);
            parts[FirstCushion + s.Seat] = new(new(out_ * cos, out_ * sin, seat[2] * (1 - high)), Quaternion.Identity, new(broad, broad, high));
        }
        if(item.P.Pose != Tabled) parts[TablePart] = Away;
        return parts;
    }
}
