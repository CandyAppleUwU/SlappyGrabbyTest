using System;
using System.Globalization;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace GrabbySlappy;

/// <summary>The game's own menus on the way after somebody: the line, the ward, the shard or the room they took is picked, and nothing else is ever answered.
/// Only asked once a door's been clicked for it: a menu you've opened yourself is yours.</summary>
internal sealed unsafe class TripMenus(TripSheets sheets) {
    internal enum Went { Waits, Answered, There, Not }

    private const int TalkMost = 6;        // (so many pages somebody says before their menu)
    private static readonly (string Name, int No)[] Menus = [("SelectYesno", 1), ("SelectString", -1), ("MansionSelectRoom", -1), ("HousingSelectBlock", -2), ("TelepotTown", -1)];

    private TripTexts? texts;
    private bool roomAsked, wardAsked;
    private ushort asker;                  // (the list whose question comes next)
    private int talked;

    /// <summary>Why it's not to be, in words for the chat. Empty: nothing to say.</summary>
    internal string Why { get; private set; } = string.Empty;

    internal void Begin() => (roomAsked, wardAsked, asker, talked, Why) = (false, false, 0, 0, string.Empty);

    internal static bool AnyOpen() {
        foreach(var (name, _) in Menus) if(Open<AtkUnitBase>(name) != null) return true;
        return false;
    }
    internal static bool TalkOpen() => Open<AddonTalk>("Talk") != null;

    /// <summary>All of them shut, as with their own "no".</summary>
    internal static void Shut() {
        foreach(var (name, no) in Menus) if(Open<AtkUnitBase>(name) is var menu && menu != null) Answer(menu, true, no);
    }

    /// <summary>One step on: whatever's open is answered, once.</summary>
    internal Went Step(Trip trip) {
        texts ??= new TripTexts();
        // (the question first: it stands over the list it's from. Somebody talking last: that often stays behind the menu)
        if(Open<AddonSelectYesno>("SelectYesno") is var question && question != null) return Question(question, trip);
        if(Open<AddonSelectString>("SelectString") is var list && list != null) return Lines(list, trip);
        if(Open<AtkUnitBase>("HousingSelectBlock") is var wards && wards != null) return Wards(wards, trip);
        if(Open<AtkUnitBase>("TelepotTown") is var shards && shards != null) return Shards(shards, trip);
        if(Open<AtkUnitBase>("MansionSelectRoom") is var rooms && rooms != null) return Rooms(rooms, trip);
        if(!TripRules.WalkedThrough(trip.Door) && Open<AddonTalk>("Talk") is var talk && talk != null && !talk->ShouldIgnoreInputs()) {
            if(++talked > TalkMost) return Not(string.Empty);
            Click(talk);
            return Went.Answered;
        }
        return Went.Waits;
    }

    private Went Not(string why) { Why = why; return Went.Not; }
    /// <summary>...and that menu's shut.</summary>
    private Went Not(AtkUnitBase* menu, string why, int no = -1) { Answer(menu, true, no); return Not(why); }

    private Went Question(AddonSelectYesno* menu, Trip trip) {
        var unit = &menu->AtkUnitBase;
        var said = TripRules.Plain(Text(unit, 0));
        if(said.Length == 0 || !Expected(unit, said, trip)) return Went.Waits;   // (not ours: it stays as it is)
        Answer(unit, true, 0);
        roomAsked = wardAsked = false;
        return Went.Answered;
    }

    private bool Expected(AtkUnitBase* unit, string said, Trip trip) {
        var fromList = unit->ParentId != 0 && unit->ParentId == asker;
        if(roomAsked) return fromList || texts!.AsksRoom(said);
        if(wardAsked) return fromList || texts!.AsksWard(said);
        return texts!.Asks(said, trip.To.Kind) || trip.To.Kind is TripEnd.Ward or TripEnd.WardExit or TripEnd.Warp && Way(trip, said, true);
    }

    /// <summary>That's what one of the free ways there asks, or is called.</summary>
    private bool Way(Trip trip, string said, bool asks) {
        bool Is(in TripSheets.Way way) => way.To == trip.To.Zone && (asks ? way.Asks : way.Name) is { Length: > 0 } text && text == said;
        if(trip.Door == TripDoor.Warp) return sheets.Door(trip.DoorId) is { } door && Is(door);
        if(trip.Door is TripDoor.WarpNpc || asks && trip.Door is TripDoor.WardNpc) foreach(var way in sheets.Person(trip.DoorId)) if(Is(way)) return true;
        return false;
    }

    private Went Lines(AddonSelectString* menu, Trip trip) {
        var unit = &menu->AtkUnitBase;
        var place = trip.To.Kind == TripEnd.WardShard ? TripSheets.WardShardName(trip.Shard) : string.Empty;
        for(var i = 0; i < Math.Clamp(menu->PopupMenu.EntryCount, 0, 32); i++) {
            var name = menu->PopupMenu.EntryNames[i].Value;
            if(name == null) continue;
            var line = MemoryHelper.ReadSeStringNullTerminated((nint)name).TextValue;
            var ours = trip.To.Kind switch {
                TripEnd.WardShard => TripRules.IsPlaceLine(line, place),
                TripEnd.Warp => Way(trip, TripRules.Plain(line), false),
                _ => texts!.Leads(line, trip.To.Kind),
            };
            if(!ours) continue;
            Answer(unit, true, i);
            return Went.Answered;
        }
        return Not(unit, trip.To.Kind switch {
            TripEnd.Workshop => "you can't go into that company's workshop.",
            TripEnd.Ward => "you can't go into that residential district yet.",
            _ => "the way they went isn't in your menu.",
        });
    }

    private Went Wards(AtkUnitBase* menu, Trip trip) {
        const int no = -2;
        if(trip.To.Kind != TripEnd.Ward || trip.To.Ward is < 0 or >= TripRules.WardsMost) return Not(menu, string.Empty, no);
        var portal = AgentHousingPortal.Instance();
        if(portal == null) return Went.Waits;
        if(portal->SelectedWardIndex != trip.To.Ward) { Answer(menu, false, 1, trip.To.Ward); return Went.Answered; }
        (wardAsked, asker) = (true, menu->Id);
        Answer(menu, false, 0);
        return Went.Answered;
    }

    private Went Shards(AtkUnitBase* menu, Trip trip) {
        if(trip.To.Kind is not (TripEnd.CityShard or TripEnd.WardShard)) return Not(menu, string.Empty);
        var agent = AgentTelepotTown.Instance();
        if(agent == null || agent->Data == null || agent->Data->AetheryteCount == 0) return Went.Waits;
        var all = agent->Data->Entries;
        var place = trip.To.Kind == TripEnd.WardShard ? TripSheets.WardShardPlace(trip.Shard) : 0;
        for(var i = 0; i < Math.Min(agent->Data->AetheryteCount, all.Length); i++) {
            if(trip.To.Kind == TripEnd.CityShard ? all[i].AetheryteId != trip.Shard : place == 0 || all[i].PlaceNameId != place) continue;
            // (which one you're at: by this, the mark on the line itself is from the last time it was open)
            if(i == agent->Data->CurrentAetheryte) { Answer(menu, true, -1); return Went.There; }
            if(trip.To.Kind == TripEnd.CityShard && (all[i].IsLocked || all[i].IsUnusable)) return Not(menu, "you haven't been to that Aethernet shard yet.");
            agent->TeleportToAetheryte((byte)i);
            return Went.Answered;
        }
        return Not(menu, "that Aethernet shard isn't in your list.");
    }

    // (what's in the rooms' window: 1 the tab, 5 how many tabs, 41 how many rooms on it, then twelve for each room - whether it's let and open, ..., its number, whose it is)
    private Went Rooms(AtkUnitBase* menu, Trip trip) {
        const int tabNow = 1, tabs = 5, count = 41, first = 42, each = 12, number = 3, owner = 4;
        const uint vacant = 1, open = 2;
        var tab = TripRules.TabOf(trip.To.Room);
        if(trip.To.Kind != TripEnd.Room || tab < 0) return Not(menu, string.Empty);
        if(menu->AtkValues == null || menu->AtkValuesCount < first + each * TripRules.RoomsATab || menu->AtkValues[0].UInt != 4) return Went.Waits;   // (not filled in yet)
        if((uint)tab >= menu->AtkValues[tabs].UInt) return Not(menu, "that room isn't in the list.");
        if(menu->AtkValues[tabNow].Int != tab) { Answer(menu, false, 1, tab); return Went.Answered; }
        for(var slot = 0; slot < Math.Min((int)menu->AtkValues[count].UInt, TripRules.RoomsATab); slot++) {
            var at = first + slot * each;
            if(!int.TryParse(Text(menu, at + number).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var room) || room != trip.To.Room) continue;
            var state = menu->AtkValues[at].UInt;
            if(state == vacant || (state & open) == 0 && Text(menu, at + owner) != Objects.LocalPlayer?.Name.TextValue) return Not(menu, "that room is locked.");
            (roomAsked, asker) = (true, menu->Id);
            Answer(menu, false, 0, slot);
            return Went.Answered;
        }
        return Not(menu, "that room isn't in the list.");
    }

    // ---- the game's windows
    private static T* Open<T>(string name) where T : unmanaged {
        var menu = GameGui.GetAddonByName<T>(name);
        return menu != null && ((AtkUnitBase*)menu)->IsVisible && ((AtkUnitBase*)menu)->IsReady ? menu : null;
    }

    private static string Text(AtkUnitBase* menu, int index) {
        if(menu->AtkValues == null || index < 0 || index >= menu->AtkValuesCount) return string.Empty;
        var value = menu->AtkValues[index];
        var kind = (AtkValueType)((int)value.Type & (int)AtkValueType.TypeMask);
        return kind is AtkValueType.String or AtkValueType.ConstString && value.String.Value != null ? MemoryHelper.ReadSeStringNullTerminated((nint)value.String.Value).TextValue : string.Empty;
    }

    private static void Answer(AtkUnitBase* menu, bool shuts, int with, int? and = null) {
        var values = stackalloc AtkValue[2];
        (values[0].Type, values[0].Int, values[1].Type, values[1].Int) = (AtkValueType.Int, with, AtkValueType.Int, and ?? 0);
        menu->FireCallback(and == null ? 1u : 2u, values, shuts);
    }

    /// <summary>On to the next page, as a click would.</summary>
    private static void Click(AddonTalk* talk) {
        var stage = AtkStage.Instance();
        if(stage == null) return;
        var click = new AtkEvent { Listener = (AtkEventListener*)talk, Target = &stage->AtkEventTarget, State = new AtkEventState { StateFlags = (AtkEventStateFlags)132 } };
        var data = new AtkEventData();
        talk->ReceiveEvent(AtkEventType.MouseDown, 0, &click, &data);
        talk->ReceiveEvent(AtkEventType.MouseClick, 0, &click, &data);
        talk->ReceiveEvent(AtkEventType.MouseUp, 0, &click, &data);
    }
}
