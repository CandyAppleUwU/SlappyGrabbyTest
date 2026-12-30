using System.Numerics;

namespace GrabbySlappy;

/// <summary>What a trip begins at. Sent by number: a new one goes at the end.</summary>
internal enum TripDoor {
    House = 0,        // a house's, a room's, a workshop's, an apartment building's door
    WardShard = 1,    // a residential ward's Aethernet shard
    CityShard = 2,    // a city's aetheryte or shard
    WardNpc = 3,      // somebody who lets you into a residential district, or out
    WardGate = 4,     // the line on the ground that asks which ward
    ZoneLine = 5,     // the line on the ground to the next area
    Warp = 6,         // a door or a boat that takes you elsewhere for nothing
    WarpNpc = 7,      // somebody who does
}

/// <summary>What a trip ends at. Sent by number: a new one goes at the end.</summary>
internal enum TripEnd { Unknown = 0, House = 1, Outside = 2, Lobby = 3, Room = 4, Workshop = 5, Ward = 6, WardShard = 7, CityShard = 8, WardExit = 9, Zone = 10, Warp = 11 }

/// <summary>How two of you were joined as one went ahead. Sent by number: a new one goes at the end.</summary>
internal enum TripTie { None = 0, Hand = 1, Leash = 2, Balloon = 3, Carry = 4, Tail = 5 }

/// <summary>Where somebody is, as far as a door makes a difference.</summary>
/// <param name="Ward">From 0, -1: in none.</param>
/// <param name="Room">0: in none.</param>
internal readonly record struct TripPlace(uint Zone, ulong House, int Ward, int Room, bool Outside, TripEnd Kind);

/// <summary>The way somebody who leads you went: through which door, from where, to where.</summary>
/// <param name="DoorId">What the game calls that door, that somebody or that line.</param>
/// <param name="At">Where it is.</param>
/// <param name="Shard">Which shard they came out at (0: none).</param>
internal sealed record Trip(TripDoor Door, uint DoorId, Vector3 At, TripPlace From, TripPlace To, uint Shard, TripTie Tie);

/// <summary>A door, a shard, a line, somebody near you that leads elsewhere.</summary>
/// <param name="Leads">Where to, where there's only one place (0: more than one, or not known from here).</param>
/// <param name="Shard">Which of a ward's shards it is itself.</param>
/// <param name="City">Whose shards it's one of.</param>
internal readonly record struct TripNear(TripDoor Door, uint Id, Vector3 At, uint Leads = 0, uint Shard = 0, byte City = 0);
