using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How a dining table's set (Prop.Pose): for how many, whether it's laid. Where that puts its ends, its leaves, its chairs.</summary>
internal sealed class DinnerLaid {
    private static readonly DinnerLaid[] all = new DinnerLaid[4];
    private static readonly float[][] Along = [[0], [-.33f, .33f], [-.62f, 0, .62f], [-.93f, -.31f, .31f, .93f]];
    private const float Out = .15f, High = .476f, Plate = .175f;   // (how far off its edge a chair's middle is; how high it's sat on; how far in from it a plate is)

    /// <summary>Each place: where whoever sits there has their hips, which way they look.</summary>
    internal float[][] Places { get; }
    /// <summary>...and its plate, for what's put on it.</summary>
    internal float[][] Plates { get; }
    /// <summary>Where each pair of places is along it; how much longer it's drawn out for them, how many leaves that takes.</summary>
    internal float[] At { get; }
    internal float Drawn { get; }
    internal int Leaves { get; }
    internal float Half { get; }

    private DinnerLaid(int size, float[] top) {
        At = Along[size]; Leaves = Math.Max(0, size - 1); Drawn = Leaves * top[3] / 2; Half = Drawn + top[2] * (size == 0 ? .78f : 1);
        Places = new float[At.Length * 2][]; Plates = new float[At.Length * 2][];
        for(var i = 0; i < At.Length; i++) for(var s = 0; s < 2; s++) { var way = s == 0 ? 1f : -1; Places[2 * i + s] = [At[i], way * (top[1] / 2 + Out + .02f), High, -way * MathF.PI / 2]; Plates[2 * i + s] = [At[i], way * (top[1] / 2 - Plate), top[0] + .030f, .070f]; }
    }
    internal static DinnerLaid Of(Prop p) => all[Size(p.Pose)] ??= new(Size(p.Pose), p.Rig.Garden!.Top);
    /// <summary>0 to 3: for two, four, six, eight. As it's put up: for four.</summary>
    internal static int Size(int pose) => ((pose & 3) + 1) % 4;
    internal static bool Laid(int pose) => (pose & 4) == 0;
    internal static int Pose(int size, bool laid) => (size + 3) % 4 | (laid ? 0 : 4);
}

/// <summary>What the props ask of a dining table.</summary>
internal sealed class DinnerProps(GameParts its, GameHub Games) : TableGame {
    private Seats Seats => Games.Around.Seats;
    private const int Chairs = 5, Settings = 13;            // (its bones: the two ends, two leaves, eight chairs, what's laid for two across from each other)
    private static readonly Part Away = new(new(0, 0, .4f), Quaternion.Identity, new(.0001f));
    private static readonly string[] Sizes = ["2", "4", "6", "8"];

    internal override bool Has(string kind) => kind == "dining";
    internal override float Ahead => 2.6f;
    internal override void PutUp(RpItem item) => item.P.Size = TableSizing.Of(its.Config, item.P.Type);
    internal override void MenuOfYours(RpItem item, nint me) => TableSizing.Menu(its, item);
    internal override string PutUpSays(string type) => "Click it to sit down. Right-click for how many it seats.";
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => GardenDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override bool Stirs(RpItem item) { foreach(var s in Seats.Sitting.Values) if(s.Item == item.P.Id && s.W is > 0 and < 1) return true; return false; }
    internal override bool MineIs(RpItem item) => Seats.Mine.Length > 0 && Seats.Mine == Game.PoolKey(item);
    internal override bool Played(RpItem item) => Seats.Free(item) < Seats.Places(item.P).Length;
    internal override (string Name, Action Does)? First(RpItem item, int free) => Seats.Mine == Game.PoolKey(item) ? ("Get up", Seats.GetUp) : SeatShare.Full(Seats, item) ? null : ("Sit down", () => Seats.Click(item));
    internal override void Menu(RpItem item, nint me) {
        if(!GameList.NotYours(item)) {
            var pose = item.P.Pose; var size = DinnerLaid.Size(pose); var laid = DinnerLaid.Laid(pose); var set = pose;
            ImGui.BeginDisabled(Played(item)); for(var i = 0; i < Sizes.Length; i++) { if(i > 0) ImGui.SameLine(); if(ImGui.RadioButton(Sizes[i], size == i)) set = DinnerLaid.Pose(i, laid); } ImGui.SameLine(); ImGui.TextUnformatted("seats"); ImGui.EndDisabled();
            if(ImGui.Checkbox("Lay the table", ref laid)) set = DinnerLaid.Pose(size, laid); if(set != pose) TubLook.Set(its, item, me, set); ImGui.Separator();
        }
        if(Seats.Mine != Game.PoolKey(item)) { if(!SeatShare.Full(Seats, item) && ImGui.Selectable("Sit down")) Seats.Click(item); return; }
        if(ImGui.Selectable("Get up")) Seats.GetUp(); Games.Around.Poses.Menu();
    }
    internal override Part[] Parts(RpItem item) {
        var parts = item.DrinkParts?.Length == 17 ? item.DrinkParts : item.DrinkParts = new Part[17]; var laid = DinnerLaid.Of(item.P); var g = item.P.Rig.Garden!; var n = laid.At.Length; var narrow = DinnerLaid.Size(item.P.Pose) == 0 ? .78f : 1; for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        (parts[1], parts[2]) = (new(new(-laid.Drawn, 0, 0), Quaternion.Identity, new(narrow, 1, 1)), new(new(laid.Drawn, 0, 0), Quaternion.Identity, new(narrow, 1, 1)));
        parts[3] = laid.Leaves == 0 ? Away : Part.Move(new(laid.Leaves == 1 ? 0 : -g.Top[3] / 2, 0, 0)); parts[4] = laid.Leaves < 2 ? Away : Part.Move(new(g.Top[3] / 2, 0, 0));
        // the chairs: out from the table while somebody sits down or gets up, in again once they have
        Span<float> back = stackalloc float[8]; foreach(var s in Seats.Sitting.Values) if(s.Item == item.P.Id && s.Seat < 8) back[s.Seat] = MathF.Sin(MathF.PI * SmoothStep(s.W));
        for(var i = 0; i < 8; i++) { var way = i % 2 == 0 ? 1f : -1; parts[Chairs + i] = i >= 2 * n ? Away : new(new(laid.At[i / 2], way * (g.Top[1] / 2 + .15f + .26f * back[i]), 0), way > 0 ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI), Vector3.One); }
        for(var i = 0; i < 4; i++) parts[Settings + i] = i >= n || !DinnerLaid.Laid(item.P.Pose) ? Away : Part.Move(new(laid.At[i], 0, 0));
        return parts;
    }
    /// <summary>(The UI, every frame) its top, for whatever's put down on it.</summary>
    internal static void Tops(Props props) {
        Span<TableTops.Board> all = stackalloc TableTops.Board[8]; var n = 0;
        foreach(var item in props.All) if(n < all.Length && !item.Going && item.P.Placed && item.P.Rig.Garden is { Top.Length: 4 } g) { var p = item.P; all[n++] = new(p.Grip.At + Vector3.Transform(Vector3.UnitZ * (g.Top[0] + .003f) * p.Size, p.Grip.Turn), p.Grip.Turn, DinnerLaid.Of(p).Half * p.Size, g.Top[1] / 2 * p.Size); }
        TableTops.Boards(all[..n]);
    }
}
