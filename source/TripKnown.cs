using System.Numerics;

namespace GrabbySlappy;

/// <summary>What there is to be known of shards and people to tell which way somebody went: from the game (TripDoors), or made up (tests/Trips).</summary>
internal abstract class TripKnown {
    /// <summary>The shard of a ward that place belongs to.</summary>
    internal abstract uint WardShardAt(uint zone, Vector3 at);
    /// <summary>The one close by there (0: none).</summary>
    internal abstract uint WardShardBy(Vector3 at);
    /// <summary>The city's shard you came out at, not the one you went in by (0: none).</summary>
    internal abstract uint CityShardAt(byte city, uint from, uint zone, Vector3 at);
    /// <summary>That city has shards in that area.</summary>
    internal abstract bool CityHas(byte city, uint zone);
    /// <summary>Somebody takes you there for nothing.</summary>
    internal abstract bool Takes(uint person, uint zone);
}
