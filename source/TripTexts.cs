using System;
using System.Collections.Generic;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace GrabbySlappy;

/// <summary>What the game's menus and questions on such ways say, in the language it's played in: only those are ever answered.</summary>
internal sealed class TripTexts {
    // (never "your apartment", "your private chambers", "the ward with your estate": yours aren't theirs)
    private static readonly (TripEnd To, string Sheet, uint Row)[] Lines = [
        (TripEnd.Room, "custom/003/HouFixMansionEntrance_00359", 2), (TripEnd.Room, "custom/003/HouFixMansionEntrance_00359", 5), (TripEnd.Room, "custom/003/HouFixMansionExit_00362", 6),
        (TripEnd.Room, "custom/001/CmnDefHousingPersonalRoomEntrance_00178", 2), (TripEnd.Room, "custom/001/CmnDefHousingPersonalRoomExit_00179", 2),
        (TripEnd.Workshop, "custom/001/CmnDefHousingPersonalRoomEntrance_00178", 11),
        (TripEnd.Lobby, "custom/003/HouFixMansionEntrance_00359", 1), (TripEnd.Lobby, "custom/003/HouFixMansionExit_00362", 4),
        (TripEnd.House, "custom/001/CmnDefHousingPersonalRoomExit_00179", 3), (TripEnd.Outside, "custom/003/HouFixMansionExit_00362", 3),
        (TripEnd.CityShard, "transport/Aetheryte", 1), (TripEnd.Ward, "transport/Aetheryte", 2),
    ];
    private static readonly (TripEnd To, string Sheet, uint Row)[] Questions = [(TripEnd.House, "custom/002/CmnDefHousingWorkshopExit_00225", 0), (TripEnd.Outside, "custom/003/HouFixMansionExit_00362", 0)];
    private static readonly (TripEnd To, uint Row)[] WarpQuestions = [(TripEnd.House, 131148), (TripEnd.Outside, 131149), (TripEnd.Ward, 131158), (TripEnd.Ward, 131160)];
    private const uint YourRoom = 6782, ChambersRoom = 6461, ApartmentRoom = 6784, ToWard = 6355, ByShard = 17015, WardsLine = 6349, LeaveLine = 6403;

    private readonly HashSet<(TripEnd To, string Text)> lines = new(), questions = new();
    private readonly string yourRoom;
    private readonly string[] chambers, apartment, ward;

    internal TripTexts() {
        foreach(var (to, sheet, row) in Lines) Add(lines, to, Raw(sheet, row));
        foreach(var (to, sheet, row) in Questions) Add(questions, to, Raw(sheet, row));
        foreach(var (to, row) in WarpQuestions) Add(questions, to, Data.GetExcelSheet<Warp>().GetRowOrDefault(row)?.Question.ExtractText());
        var addon = Data.GetExcelSheet<Addon>();
        string Text(uint row) => TripRules.Plain(addon.GetRowOrDefault(row)?.Text.ExtractText() ?? string.Empty);
        string[] Sentence(uint row) => addon.GetRowOrDefault(row) is { } has ? TripRules.Always(has.Text.ToMacroString()) : Array.Empty<string>();
        Add(questions, TripEnd.WardShard, Text(ByShard));
        Add(questions, TripEnd.CityShard, Text(ByShard));
        Add(lines, TripEnd.Ward, Text(WardsLine));
        Add(lines, TripEnd.WardExit, Text(LeaveLine));
        yourRoom = Text(YourRoom);
        (chambers, apartment, ward) = (Sentence(ChambersRoom), Sentence(ApartmentRoom), Sentence(ToWard));
    }

    private static void Add(HashSet<(TripEnd, string)> to, TripEnd end, string? text) { if(TripRules.Plain(text ?? string.Empty) is { Length: > 0 } plain) to.Add((end, plain)); }
    /// <summary>(One the game has no more, after an update: that line's never picked, the others are.)</summary>
    private static string? Raw(string sheet, uint row) {
        try { return Data.GetExcelSheet<RawRow>(name: sheet).GetRowOrDefault(row)?.ReadStringColumn(1).ExtractText(); }
        catch(Exception ex) { Log.Warning(ex, "[trip] a menu's text isn't where it was"); return null; }
    }

    /// <summary>A menu's line that leads there.</summary>
    internal bool Leads(string line, TripEnd to) => lines.Contains((to, TripRules.Plain(line)));
    /// <summary>The question that comes before going there.</summary>
    internal bool Asks(string question, TripEnd to) => questions.Contains((to, question)) || to == TripEnd.Ward && AsksWard(question);
    internal bool AsksRoom(string question) => yourRoom.Length > 0 && question == yourRoom || TripRules.Says(question, chambers) || TripRules.Says(question, apartment);
    internal bool AsksWard(string question) => TripRules.Says(question, ward);
}
