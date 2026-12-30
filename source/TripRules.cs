using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

// By 118 (thranos785), who tried the doors, rooms, wards and menus out in the game.
/// <summary>Which trips there are: what leads where, whether somebody's there, whether what a pair says can be one at all. No game in here.</summary>
internal static class TripRules {
    internal const int WardsMost = 30, RoomsMost = 512, RoomsATab = 15;
    internal const uint GateId = 1;
    private const uint WarpKind = 2, FirstDoor = 2_000_000, FirstNpc = 1_000_000, LastAetheryte = 100_000;
    private const float WorldMost = 100_000;

    // (a house's way in and out, the private chambers' and the workshop's, an apartment building's, its lobby's and its rooms')
    private static readonly HashSet<uint> HouseDoors = [2002737, 2002738, 2004353, 2004624, 2004625, 2004626, 2008126, 2011571, 2004361, 2005124, 2007402, 2007403, 2007404, 2007444];
    private static readonly HashSet<uint> WardNpcs = [1000868, 1001263, 1005655, 1005656, 1007994, 1007995, 1007999, 1008000, 1019006, 1031682, 1036049];
    private static readonly HashSet<uint> Lobbies = [573, 574, 575, 654, 985], Workshops = [423, 424, 425, 653, 984], Wards = [339, 340, 341, 641, 979];
    // (named one by one: the game calls everything indoors the same, and which room it is is only known a moment after coming in)
    private static readonly HashSet<uint> Rooms = [384, 385, 386, 652, 983, 608, 609, 610, 655, 999];

    internal static bool IsHouseDoor(uint id) => HouseDoors.Contains(id);
    internal static bool IsWardNpc(uint id) => WardNpcs.Contains(id);
    internal static bool IsWard(uint zone) => Wards.Contains(zone);
    /// <summary>One of the game's rows for somewhere to be taken.</summary>
    internal static bool IsWarpRow(uint row) => row >> 16 == WarpKind;
    /// <summary>It's walked through, nothing's clicked.</summary>
    internal static bool WalkedThrough(TripDoor door) => door is TripDoor.WardGate or TripDoor.ZoneLine;

    internal static TripEnd KindOf(uint zone, bool inside, bool outside, bool workshop, int room) {
        if(workshop || Workshops.Contains(zone)) return TripEnd.Workshop;
        if(Rooms.Contains(zone)) return room > 0 ? TripEnd.Room : TripEnd.Unknown;
        if(room > 0) return TripEnd.Room;
        if(inside) return Lobbies.Contains(zone) ? TripEnd.Lobby : TripEnd.House;
        return outside ? TripEnd.Outside : TripEnd.Unknown;
    }

    /// <summary>That's the place they went to. (Which shard they're at: TripDoors.)</summary>
    internal static bool Same(in TripPlace here, in TripPlace to) => here.Zone == to.Zone && to.Kind switch {
        TripEnd.Outside => here.Outside && here.Room == 0,
        TripEnd.Ward or TripEnd.WardShard => here.Outside && here.Room == 0 && (to.Ward < 0 || here.Ward == to.Ward),
        TripEnd.CityShard or TripEnd.WardExit or TripEnd.Zone or TripEnd.Warp => true,
        _ => here.House == to.House && here.Room == to.Room,
    };

    /// <summary>That residential district is gone into from there: from its city, or from another ward of it.</summary>
    internal static bool LeadsIn(uint from, uint ward) => ward switch {
        339 => from is 128 or 129 or 135 or 339,
        340 => from is 132 or 133 or 148 or 340,
        341 => from is 130 or 131 or 140 or 341,
        641 => from is 628 or 641,
        979 => from is 418 or 419 or 886 or 979,
        _ => false,
    };

    internal static bool LeadsOut(uint ward, uint to) => ward switch {
        339 => to is 129 or 135,
        340 => to is 133 or 148,
        341 => to is 131 or 140,
        641 => to is 628,
        979 => to is 418 or 886,
        _ => false,
    };

    /// <summary>Which tab of a building's list a room is on.</summary>
    internal static int TabOf(int room) => room is >= 1 and <= RoomsMost ? (room - 1) / RoomsATab : -1;

    /// <summary>What a pair says is a trip there can be: what doesn't go together is none.</summary>
    internal static bool Fits(Trip trip) {
        var (from, to) = (trip.From, trip.To);
        if(!Fits(trip.Door, trip.DoorId, to.Kind) || !(trip.At.Length() <= WorldMost) || trip.Tie is < TripTie.Hand or > TripTie.Tail) return false;
        if(from.Ward is < -1 or >= WardsMost || to.Ward is < -1 or >= WardsMost || from.Room is < 0 or > RoomsMost || to.Room is < 0 or > RoomsMost) return false;
        var moved = from.Zone != to.Zone || from.House != to.House || from.Ward != to.Ward || from.Room != to.Room;
        return to.Kind switch {
            TripEnd.Room => to.Room > 0 && moved,
            TripEnd.Ward => to.Ward >= 0 && IsWard(to.Zone) && LeadsIn(from.Zone, to.Zone) && (moved || trip.Shard != 0),
            TripEnd.WardExit => LeadsOut(from.Zone, to.Zone),
            TripEnd.WardShard or TripEnd.CityShard => trip.Shard != 0,
            TripEnd.Zone or TripEnd.Warp => from.Zone != 0 && to.Zone != 0 && from.Zone != to.Zone,
            _ => moved,
        };
    }

    private static bool Fits(TripDoor door, uint id, TripEnd to) => id != 0 && to switch {
        TripEnd.House or TripEnd.Outside or TripEnd.Lobby or TripEnd.Room or TripEnd.Workshop => door == TripDoor.House && IsHouseDoor(id),
        TripEnd.Ward => door == TripDoor.CityShard && id < LastAetheryte || IsWayOfWards(door, id),
        TripEnd.WardExit => IsWayOfWards(door, id),
        TripEnd.WardShard => door == TripDoor.WardShard && id >= FirstDoor,
        TripEnd.CityShard => door == TripDoor.CityShard && id < LastAetheryte,
        TripEnd.Zone => door == TripDoor.ZoneLine,
        TripEnd.Warp => door == TripDoor.Warp && id >= FirstDoor || door == TripDoor.WarpNpc && id is >= FirstNpc and < FirstDoor,
        _ => false,
    };
    private static bool IsWayOfWards(TripDoor door, uint id) => door == TripDoor.WardNpc && IsWardNpc(id) || door == TripDoor.WardGate && id == GateId;

    // ---- the game's menus, in whichever language it is
    internal static string Plain(string text) => text.Replace('\u00A0', ' ').Trim();

    /// <summary>A line of a ward's shard is that place: some have a mark before the name and a full stop after it.</summary>
    internal static bool IsPlaceLine(string line, string place) {
        static string Bare(string text) => Plain(text).TrimEnd('.', '\u3002').Trim();
        var (name, said) = (Bare(place), Plain(line));
        if(name.Length == 0) return false;
        if(said.StartsWith('[') && said.IndexOf(']') is > 0 and var end) said = said[(end + 1)..];
        return string.Equals(Bare(said), name, StringComparison.Ordinal);
    }

    /// <summary>What's always the same in a sentence the game fills in (a ward's number, a room's): the words between what's in &lt; &gt;.</summary>
    internal static string[] Always(string sentence) {
        var parts = new List<string>();
        int depth = 0, from = 0;
        void Add(int to) { if(depth == 0 && Plain(sentence[from..to]) is { Length: > 0 } part) parts.Add(part); }
        for(var i = 0; i < sentence.Length; i++) {
            if(sentence[i] == '<') { Add(i); depth++; }
            else if(sentence[i] == '>' && depth > 0 && --depth == 0) from = i + 1;
        }
        Add(sentence.Length);
        return parts.ToArray();
    }

    /// <summary>That's the sentence, filled in: all of its words are there, in their order.</summary>
    internal static bool Says(string text, string[] always) {
        if(always.Length == 0) return false;
        var (said, at) = (text.Replace('\u00A0', ' '), 0);
        foreach(var part in always) {
            var next = said.IndexOf(part, at, StringComparison.Ordinal);
            if(next < 0) return false;
            at = next + part.Length;
        }
        return true;
    }
}
