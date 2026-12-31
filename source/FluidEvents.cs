namespace GrabbySlappy;

/// <summary>Attaches changed liquid events to one accepted state packet, outside the persistent state comparison.</summary>
internal sealed class FluidEvents(Flood flood, Drips drips) {
    private (int Count, int Duration) previous = (0, -1), current;
    private int lastDrip, currentDrip;

    internal string Pending() {
        current = flood.Outgoing;
        currentDrip = drips.Outgoing;
        if(SelfLalafell) return string.Empty;
        var start = current.Count != previous.Count;
        var release = current == previous || (start && current.Duration == 0) ? string.Empty
            : flood.FloodSyncState(start, current.Count, current.Duration);
        return currentDrip == lastDrip ? release : release + drips.HoleDripState();
    }

    internal void Sent() => (previous, lastDrip) = (current, currentDrip);

    internal void Forget() => (previous, lastDrip) = (flood.Outgoing, drips.Outgoing);
}
