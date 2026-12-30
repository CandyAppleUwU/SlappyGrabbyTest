using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.Interop;
using FFXIVClientStructs.STD;

namespace GrabbySlappy;

/// <summary>The doors, shards, people and lines around you that lead elsewhere, and where you are.</summary>
internal sealed class TripDoors(TripSheets sheets) : TripKnown {
    private const float DoorWithin = 7.5f, ShardWithin = 11, LineWithin = 14, SameDoor = 3.5f;

    internal static unsafe TripPlace Here() {
        var zone = Client.TerritoryType;
        var housing = HousingManager.Instance();
        if(housing == null) return new(zone, 0, -1, 0, false, TripEnd.Unknown);
        var (outside, room) = (housing->IsOutside(), Math.Max(0, (int)housing->GetCurrentRoom()));
        return new(zone, housing->GetCurrentHouseId().Id, housing->GetCurrentWard(), room, outside, TripRules.KindOf(zone, housing->IsInside(), outside, housing->IsInWorkshop(), room));
    }

    // ---- what's near

    /// <summary>All there is around you, the nearest of each kind (of each area a line leads to).</summary>
    internal unsafe void Around(Vector3 me, List<TripNear> found) {
        found.Clear();
        Span<float> nearest = stackalloc float[(int)TripDoor.WarpNpc + 1];
        nearest.Fill(float.PositiveInfinity);
        foreach(var obj in Objects) {
            if(What(obj, out var within) is not { } near) continue;
            var off = Vector3.Distance(me, obj.Position);
            if(off > within || off >= nearest[(int)near.Door]) continue;
            nearest[(int)near.Door] = off;
            found.RemoveAll(f => f.Door == near.Door);
            found.Add(near);
        }
        // (the line that asks which ward isn't there to be looked for: its window is)
        var gate = AgentHousingPortal.Instance();
        if(gate != null && gate->IsAgentActive()) found.Add(new(TripDoor.WardGate, TripRules.GateId, me));
        Lines(me, found);
    }

    private TripNear? What(IGameObject obj, out float within) {
        within = DoorWithin;
        var id = obj.BaseId;
        switch(obj.ObjectKind) {
            case ObjectKind.EventObj:
                if(TripRules.IsHouseDoor(id)) return new(TripDoor.House, id, obj.Position);
                if(sheets.WardShard(id) is var shard and not 0) return new(TripDoor.WardShard, id, obj.Position, Shard: shard);
                return sheets.Door(id) is { } way ? new(TripDoor.Warp, id, obj.Position, way.To) : null;
            case ObjectKind.Aetheryte:
                within = MathF.Max(ShardWithin, obj.HitboxRadius + 6.5f);
                return sheets.CityOf(id) is var city and not 0 ? new(TripDoor.CityShard, id, obj.Position, City: city) : null;
            case ObjectKind.EventNpc:
                if(TripRules.IsWardNpc(id)) return new(TripDoor.WardNpc, id, obj.Position);
                return sheets.Person(id).Length > 0 ? new(TripDoor.WarpNpc, id, obj.Position) : null;
            default: return null;
        }
    }

    private static unsafe StdMap<ulong, Pointer<ILayoutInstance>>* AllLines() {
        var world = LayoutWorld.Instance();
        if(world == null || world->ActiveLayout == null) return null;
        var kind = InstanceType.ExitRange;
        return world->ActiveLayout->InstancesByType.TryGetValuePointer(in kind, out var lines) && lines != null ? lines->Value : null;
    }

    private static float Reach(in Vector3 scale) => MathF.Max(MathF.Abs(scale.X), MathF.Abs(scale.Z));

    private static unsafe void Lines(Vector3 me, List<TripNear> found) {
        var all = AllLines();
        var here = Client.TerritoryType;
        if(all == null || TripRules.IsWard(here)) return;   // (a ward's: the gate)
        foreach(var one in *all) {
            var line = (ExitRangeLayoutInstance*)one.Item2.Value;
            if(line == null || line->TerritoryType == 0 || line->TerritoryType == here || line->Id.InstanceKey == 0 || TripRules.IsWard(line->TerritoryType)) continue;
            if(Vector3.Distance(me, line->Transform.Translation) > MathF.Max(LineWithin, Reach(line->Transform.Scale) + 8)) continue;
            uint to = line->TerritoryType, id = line->Id.InstanceKey;
            // (where you are on it, not its middle: it may be as wide as the road)
            if(!found.Exists(f => f.Door == TripDoor.ZoneLine && f.Leads == to)) found.Add(new(TripDoor.ZoneLine, id, me, to));
        }
    }

    /// <summary>The middle of the line a pair went over. Null: there's none like it here.</summary>
    internal static unsafe Vector3? LineOf(Trip trip) {
        var all = AllLines();
        if(all == null) return null;
        foreach(var one in *all) {
            var line = (ExitRangeLayoutInstance*)one.Item2.Value;
            if(line == null || line->Id.InstanceKey != trip.DoorId || line->TerritoryType != trip.To.Zone) continue;
            var at = (Vector3)line->Transform.Translation;
            if(Vector3.Distance(at, trip.At) <= MathF.Max(22, Reach(line->Transform.Scale) + 14)) return at;
        }
        return null;
    }

    /// <summary>What a pair went through is here too, by your own game, and costs nothing.</summary>
    internal bool Knows(Trip trip) => trip.Door switch {
        TripDoor.House => TripRules.IsHouseDoor(trip.DoorId),
        TripDoor.WardShard => sheets.WardShard(trip.DoorId) != 0,
        TripDoor.CityShard => sheets.CityOf(trip.DoorId) != 0,
        TripDoor.WardNpc => TripRules.IsWardNpc(trip.DoorId),
        TripDoor.WardGate => trip.DoorId == TripRules.GateId,
        TripDoor.ZoneLine => LineOf(trip) != null,
        TripDoor.Warp => sheets.Door(trip.DoorId) is { } way && way.To == trip.To.Zone,
        TripDoor.WarpNpc => sheets.Takes(trip.DoorId, trip.To.Zone),
        _ => false,
    };

    /// <summary>The very one to click. Null: it's none that's clicked, or it isn't there.</summary>
    internal IGameObject? ObjectOf(Trip trip) {
        if(TripRules.WalkedThrough(trip.Door) || !Knows(trip)) return null;
        var kind = trip.Door switch { TripDoor.CityShard => ObjectKind.Aetheryte, TripDoor.WardNpc or TripDoor.WarpNpc => ObjectKind.EventNpc, _ => ObjectKind.EventObj };
        IGameObject? best = null;
        var nearest = SameDoor;
        foreach(var obj in Objects) {
            if(obj.ObjectKind != kind || obj.BaseId != trip.DoorId || Vector3.Distance(obj.Position, trip.At) is var off && off > nearest) continue;
            (best, nearest) = (obj, off);
        }
        return best;
    }

    /// <summary>As if you'd clicked it.</summary>
    internal static unsafe bool Click(IGameObject door) {
        var targets = FFXIVClientStructs.FFXIV.Client.Game.Control.TargetSystem.Instance();
        var there = ObjectAt(door.Address);
        if(targets == null || there == null) return false;
        targets->InteractWithObject(there, false);
        return true;
    }
    internal override bool Takes(uint person, uint zone) => sheets.Takes(person, zone);

    // ---- shards

    /// <summary>The nearest of a ward's shards that's there to be seen, and which one.</summary>
    internal (IGameObject? Obj, uint Shard) WardShardNear(Vector3 at, float within) {
        (IGameObject?, uint) best = (null, 0);
        foreach(var obj in Objects)
            if(obj.ObjectKind == ObjectKind.EventObj && sheets.WardShard(obj.BaseId) is var shard and not 0 && Vector3.Distance(at, obj.Position) is var off && off <= within) (best, within) = ((obj, shard), off);
        return best;
    }

    internal override uint WardShardBy(Vector3 at) => WardShardNear(at, 18).Shard;

    private uint CityShardNear(Vector3 at, float within) {
        uint best = 0;
        foreach(var obj in Objects)
            if(obj.ObjectKind == ObjectKind.Aetheryte && sheets.CityOf(obj.BaseId) != 0 && Vector3.Distance(at, obj.Position) is var off && off <= within) (best, within) = (obj.BaseId, off);
        return best;
    }

    /// <summary>...and where none's to be seen yet, just come in: by where they stand, as the game's tables have it.</summary>
    internal override uint WardShardAt(uint zone, Vector3 at) {
        if(WardShardNear(at, 45).Shard is var seen and not 0) return seen;
        uint best = 0;
        var nearest = float.PositiveInfinity;
        foreach(var row in TripSheets.WardShards)
            if(row.TerritoryType.RowId == zone && TripSheets.PlaceOf(row.Level.RowId) is { } place && Vector3.DistanceSquared(at, place) is var off && off < nearest) (best, nearest) = (row.RowId, off);
        return best;
    }

    /// <summary>The city's shard you came out at, not the one you went in by.</summary>
    internal override uint CityShardAt(byte city, uint from, uint zone, Vector3 at) {
        if(CityShardNear(at, 22) is var seen and not 0 && seen != from && sheets.CityOf(seen) == city) return seen;
        // (some come out where there's none to be seen: at a gate, on the landing)
        uint best = 0;
        var nearest = float.PositiveInfinity;
        foreach(var row in TripSheets.Aetherytes) {
            if(row.AethernetGroup != city || row.RowId == from || row.Territory.RowId != zone) continue;
            var off = row.Level.Count > 0 && TripSheets.PlaceOf(row.Level[0].RowId) is { } place ? Vector3.DistanceSquared(at, place) : float.MaxValue;
            if(best == 0 || off < nearest) (best, nearest) = (row.RowId, off);
        }
        return best;
    }

    internal override bool CityHas(byte city, uint zone) {
        if(city != 0) foreach(var row in TripSheets.Aetherytes) if(row.AethernetGroup == city && row.Territory.RowId == zone) return true;
        return false;
    }

    /// <summary>You're where they went.</summary>
    /// <param name="loaded">There was a loading screen on the way.</param>
    internal bool There(in TripPlace here, Trip trip, Vector3 me, bool loaded) {
        if(!TripRules.Same(here, trip.To)) return false;
        var away = loaded && Vector3.Distance(me, trip.At) > 10;
        return trip.To.Kind switch {
            TripEnd.Ward when trip.Shard != 0 => WardShardAt(here.Zone, me) == trip.Shard,
            TripEnd.WardShard => WardShardBy(me) == trip.Shard || away,
            TripEnd.CityShard when trip.From.Zone == trip.To.Zone => CityShardNear(me, 20) == trip.Shard || away,
            _ => true,
        };
    }
}
