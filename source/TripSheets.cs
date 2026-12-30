using System;
using System.Collections.Generic;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace GrabbySlappy;

/// <summary>What the game's own tables say about ways elsewhere: which doors and people take you somewhere for nothing, which shards there are.</summary>
internal sealed class TripSheets {
    /// <summary>One way elsewhere, free.</summary>
    /// <param name="Asks">What the game asks before it takes you.</param>
    /// <param name="Name">What it's called in a list.</param>
    internal readonly record struct Way(uint To, string Asks, string Name);

    // (looked up some five times a second while you lead somebody: once for each door and person there is about)
    private readonly Dictionary<uint, Way?> doors = new();
    private readonly Dictionary<uint, Way[]> people = new();
    private readonly Dictionary<uint, uint> wardShards = new();
    private readonly Dictionary<uint, byte> cityShards = new();

    /// <summary>Null: it takes nobody anywhere, or wants money for it.</summary>
    internal Way? Door(uint id) {
        if(doors.TryGetValue(id, out var known)) return known;
        var row = Data.GetExcelSheet<EObj>().GetRowOrDefault(id)?.Data.RowId ?? 0;
        return doors[id] = TripRules.IsHouseDoor(id) ? null : Read(row);
    }

    internal ReadOnlySpan<Way> Person(uint id) {
        if(people.TryGetValue(id, out var known)) return known;
        var ways = new List<Way>();
        if(Data.GetExcelSheet<ENpcBase>().GetRowOrDefault(id) is { } npc) foreach(var says in npc.ENpcData) if(Read(says.RowId) is { } way) ways.Add(way);
        return people[id] = ways.ToArray();
    }

    internal bool Takes(uint person, uint zone) {
        foreach(var way in Person(person)) if(way.To == zone) return true;
        return false;
    }

    private static Way? Read(uint row) {
        if(!TripRules.IsWarpRow(row) || Data.GetExcelSheet<Warp>().GetRowOrDefault(row) is not { } warp || warp.TerritoryType.RowId == 0) return null;
        // (never one that costs anything)
        if(warp.WarpCondition.RowId != 0 && (warp.WarpCondition.ValueNullable is not { } on || on.Gil > 0)) return null;
        var more = warp.WarpLogic.RowId != 0 ? warp.WarpLogic.ValueNullable : null;
        string First(string own, string? other) => TripRules.Plain(own) is { Length: > 0 } said ? said : TripRules.Plain(other ?? string.Empty);
        return new Way(warp.TerritoryType.RowId, First(warp.Question.ExtractText(), more?.Question.ExtractText()), First(warp.Name.ExtractText(), more?.WarpName.ExtractText()));
    }

    /// <summary>Which of a ward's shards an object is (0: none).</summary>
    internal uint WardShard(uint id) {
        if(wardShards.TryGetValue(id, out var known)) return known;
        var row = Data.GetExcelSheet<EObj>().GetRowOrDefault(id)?.Data.RowId ?? 0;
        return wardShards[id] = row != 0 && Data.GetExcelSheet<HousingAethernet>().GetRowOrDefault(row) is { TerritoryType.RowId: not 0 } ? row : 0;
    }

    /// <summary>Which city's shards an aetheryte is one of (0: it has none).</summary>
    internal byte CityOf(uint aetheryte) => cityShards.TryGetValue(aetheryte, out var known) ? known : cityShards[aetheryte] = Data.GetExcelSheet<Aetheryte>().GetRowOrDefault(aetheryte)?.AethernetGroup ?? 0;

    internal static string WardShardName(uint shard) => Data.GetExcelSheet<HousingAethernet>().GetRowOrDefault(shard)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
    internal static uint WardShardPlace(uint shard) => Data.GetExcelSheet<HousingAethernet>().GetRowOrDefault(shard)?.PlaceName.RowId ?? 0;
    internal static ExcelSheet<HousingAethernet> WardShards => Data.GetExcelSheet<HousingAethernet>();
    internal static ExcelSheet<Aetheryte> Aetherytes => Data.GetExcelSheet<Aetheryte>();
    internal static System.Numerics.Vector3? PlaceOf(uint level) => level != 0 && Data.GetExcelSheet<Level>().GetRowOrDefault(level) is { } at ? new(at.X, at.Y, at.Z) : null;

    /// <summary>A house, a room, a ward, or the like of it.</summary>
    internal static bool IsHousing(uint zone) => Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(zone)?.TerritoryIntendedUse.RowId is 13 or 14;
}
