using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>What's remembered of presets: whom they're tied to, and a memory of them for each kind, DPS and holes.</summary>
internal sealed class PresetMemories {
    internal PresetKeys Keys { get; }
    internal PresetMemory Dps { get; }
    internal PresetMemory Holes { get; }

    internal PresetMemories(Settings config, ActorSettings actorSettings, IReadOnlyList<ActorOne> ownActors, DpsActors dpsActors) {
        Keys = new(actorSettings, ownActors, dpsActors);
        Dps = new(config, actorSettings, Keys, false);
        Holes = new(config, actorSettings, Keys, true);
    }
}
