using System;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What the props ask of a bicycle, a skateboard, a scooter.</summary>
internal sealed class RideProps(GameParts its, GameHub Games) : TableGame {
    private Rides Rides => Games.Around.Rides;

    internal override bool Has(string kind) => kind == "ride";
    internal override float Ahead => 1.3f;
    internal override string PutUpSays(string type) => "Click it to get on. Shift + drag moves it.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => PartyDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) => Rides.RiddenBy(item) != 0;
    internal override bool MineIs(RpItem item) => Rides.Mine.Length > 0 && Rides.Mine == Game.PoolKey(item);
    internal override bool Played(RpItem item) => Rides.RiddenBy(item) != 0;
    internal override Part[]? Parts(RpItem item) => Rides.Bodies.Parts(item);
    internal override (string Name, Action Does)? First(RpItem item, int free) => Rides.Mine == Game.PoolKey(item) ? ("Get off", Rides.GetOff) : Rides.RiddenBy(item) != 0 ? null : ("Ride it", () => Rides.Click(item));
    internal override void Menu(RpItem item, nint me) { if(Rides.Mine == Game.PoolKey(item)) { if(Dalamud.Bindings.ImGui.ImGui.Selectable("Get off")) Rides.GetOff(); } else if(Rides.RiddenBy(item) == 0 && Dalamud.Bindings.ImGui.ImGui.Selectable("Ride it")) Rides.Click(item); }
}
