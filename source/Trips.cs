namespace GrabbySlappy;

/// <summary>Through a door together: the one ahead says where to, the other comes after, and you hold on to each other again.</summary>
internal sealed class Trips(TripLead lead, TripFollow follow, TripAgain again) {
    /// <summary>Before the connection's looked after: whoever's led is told first, then the server hears that you're somewhere else.</summary>
    internal void Ahead() => lead.Step();
    /// <summary>Before the walking.</summary>
    internal void After() { follow.Step(); again.Step(); }
    internal void Forget() { follow.Forget(); lead.Forget(); }
}
